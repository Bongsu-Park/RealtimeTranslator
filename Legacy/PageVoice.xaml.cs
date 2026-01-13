using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.WebSockets;
using System.Threading;
using System.Web;
using Microsoft.Maui.Controls;
using Plugin.AudioRecorder;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Android.Media;
using Microsoft.Maui.Storage;

namespace MauiApp152
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class PageVoice : ContentPage
    {
        private Size size;
        private const int SAMPLE_RATE = 8000;
        private const int CHANNELS = 1;

        private RTZROpenAPIClient _client;
        private AndroidAudioRecorder _audioRecorder;
        private Stopwatch _stopwatch;
        private TimeSpan _pausedTime = TimeSpan.Zero;
        private bool _isRecording = false;

        public PageVoice(Size size = default)
        {
            this.size = size;
            InitializeComponent();
            _client = new RTZROpenAPIClient("pthcw_xmK2V3-hYKe8xE", "NuB70Un-YSI3TumObz6kBtAQ3ST_jdQd_e-laDn9");
            _stopwatch = new Stopwatch();
            _audioRecorder = new AndroidAudioRecorder();

            _audioRecorder.VolumeChanged += OnVolumeChanged;

            LanguagePicker.Items.Add("Korean to English");
            LanguagePicker.Items.Add("Korean to Japanese");
            LanguagePicker.Items.Add("Korean to Chinese");
        }
        private void OnVolumeChanged(float volume)
        {
            if (!MainThread.IsMainThread)
            {
                MainThread.BeginInvokeOnMainThread(() => OnVolumeChanged(volume));
                return;
            }

            try
            {
                // Normalize the volume to a reasonable range (0-1)
                const float minThreshold = 0.001f;
                const float volumeMultiplier = 8.0f;

                // Apply logarithmic scaling with explicit float casting
                float normalizedVolume = volume > minThreshold ?
                    (float)(Math.Log10((double)volume * volumeMultiplier + 1.0) / Math.Log10(volumeMultiplier + 1.0)) :
                    0f;

                // Ensure the value stays within 0-1 range
                normalizedVolume = Math.Max(0f, Math.Min(1f, normalizedVolume));

                // Smooth the transition
                float currentProgress = (float)VolumeProgressBar.Progress;
                float smoothedVolume = (currentProgress * 0.7f) + (normalizedVolume * 0.3f);

                VolumeProgressBar.Progress = smoothedVolume;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating volume: {ex.Message}");
                VolumeProgressBar.Progress = 0;
            }
        }

        private void ResetVolumeBar()
        {
            if (!MainThread.IsMainThread)
            {
                MainThread.BeginInvokeOnMainThread(ResetVolumeBar);
                return;
            }

            VolumeProgressBar.Progress = 0;
        }

        private async void StartStopButton_Clicked(object sender, EventArgs e)
        {
            if (_isRecording)
            {
                StopRecording();
            }
            else
            {
                await StartRecording();
            }
        }
        private async void ImageButton_Clicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }

        private async Task StartRecording()
        {
            try
            {
                _isRecording = true;
                _stopwatch.Start();
                await _audioRecorder.StartRecording();
                Device.StartTimer(TimeSpan.FromSeconds(1), UpdateRecordingTime);
                await _client.StreamingTranscribe(OriginalTextLabel, TranslationLabel, SAMPLE_RATE, CHANNELS, GetSelectedLanguage());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error starting recording: {ex.Message}");
                _isRecording = false;
                _stopwatch.Stop();
            }
        }

        private async void StopRecording()
        {
            try
            {
                _isRecording = false;
                _stopwatch.Stop();
                _pausedTime += _stopwatch.Elapsed;
                await _audioRecorder.StopRecording();
                _client.StopTranscription();
                ResetVolumeBar(); // Add this line
                UpdateRecordingTime();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error stopping recording: {ex.Message}");
            }
        }
        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            if (_audioRecorder != null)
            {
                _audioRecorder.VolumeChanged -= OnVolumeChanged;
            }
        }

        private bool UpdateRecordingTime()
        {
            if (_isRecording)
            {
                // 녹음 시작할때 시간 초기화
                _pausedTime = TimeSpan.Zero;
                var elapsedTime = _pausedTime + _stopwatch.Elapsed;
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    RecordingTimeLabel.Text = elapsedTime.ToString(@"hh\:mm\:ss");
                });
                return true;
            }
            else
            {
                var finalElapsedTime = _pausedTime;
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    RecordingTimeLabel.Text = finalElapsedTime.ToString(@"hh\:mm\:ss");
                });
                // 녹음 중단할때 stopwatch 초기화
                _stopwatch = new Stopwatch();
                return false;
            }
        }


        private void UpdateVolume(float volume)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                VolumeProgressBar.Progress = volume;
            });
            //VolumeProgressBar.Progress = volume;  
        }

        private string GetSelectedLanguage()
        {
            //return LanguagePicker.SelectedIndex switch
            //{
            //    0 => "en",
            //    1 => "ja",
            //    2 => "zh-CN",
            //    _ => "en"
            //};
            return "";
        }
    }
}

public class AndroidAudioRecorder : IDisposable
{
    private MediaRecorder _mediaRecorder;
    private ConcurrentQueue<byte[]> _audioQueue = new ConcurrentQueue<byte[]>();
    private TaskCompletionSource<bool> _stopSignal = new TaskCompletionSource<bool>();
    private bool _isRecording;
    private bool _isDisposed;
    private string _currentRecordingPath;
    private Timer _volumeTimer;
    private const int VOLUME_UPDATE_INTERVAL = 50;
    private const double VOLUME_SMOOTHING_FACTOR = 0.3;
    private float _lastVolume = 0f;
    private AudioRecord _audioRecord;
    private Task _recordingTask;
    private CancellationTokenSource _recordingCancellation;

    private const int SAMPLE_RATE = 44100;
    private const ChannelIn CHANNEL_CONFIG = ChannelIn.Mono;
    private const Android.Media.Encoding AUDIO_FORMAT = Android.Media.Encoding.Pcm16bit;
    private const int BUFFER_SIZE = 8192;

    public event Action<float> VolumeChanged;

    public AndroidAudioRecorder()
    {
        InitializeMediaRecorder();
        InitializeAudioRecord();
    }

    private void InitializeMediaRecorder()
    {
        _mediaRecorder = new MediaRecorder();
        _currentRecordingPath = GetNewRecordingFilePath();

        try
        {
            _mediaRecorder.SetAudioSource(AudioSource.Mic);
            _mediaRecorder.SetOutputFormat(OutputFormat.Mpeg4);
            _mediaRecorder.SetAudioEncoder(AudioEncoder.Aac);
            _mediaRecorder.SetAudioEncodingBitRate(128000);
            _mediaRecorder.SetAudioSamplingRate(SAMPLE_RATE);
            _mediaRecorder.SetOutputFile(_currentRecordingPath);
            _mediaRecorder.Prepare();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error initializing MediaRecorder: {ex.Message}");
            throw;
        }
    }

    private void InitializeAudioRecord()
    {
        int minBufferSize = AudioRecord.GetMinBufferSize(SAMPLE_RATE, CHANNEL_CONFIG, AUDIO_FORMAT);
        _audioRecord = new AudioRecord(
            AudioSource.Mic,
            SAMPLE_RATE,
            CHANNEL_CONFIG,
            AUDIO_FORMAT,
            Math.Max(minBufferSize, BUFFER_SIZE));
    }

    private string GetNewRecordingFilePath()
    {
        string baseDirectory = FileSystem.AppDataDirectory;
        string recordingsFolder = Path.Combine(baseDirectory, "VoiceRecordings");

        if (!Directory.Exists(recordingsFolder))
        {
            Directory.CreateDirectory(recordingsFolder);
        }

        string fileName = $"Recording_{DateTime.Now:yyyyMMdd_HHmmss}.m4a";
        return Path.Combine(recordingsFolder, fileName);
    }

    public async Task StartRecording()
    {
        if (_isDisposed)
        {
            throw new ObjectDisposedException(nameof(AndroidAudioRecorder));
        }

        if (!_isRecording)
        {
            try
            {
                var status = await Permissions.RequestAsync<Permissions.Microphone>();
                if (status != PermissionStatus.Granted)
                {
                    throw new UnauthorizedAccessException("Microphone permission not granted");
                }

                _isRecording = true;
                _stopSignal = new TaskCompletionSource<bool>();
                _recordingCancellation = new CancellationTokenSource();

                // Start MediaRecorder for saving the file
                _mediaRecorder.Start();

                // Start AudioRecord for real-time processing
                _audioRecord.StartRecording();
                _recordingTask = Task.Run(ProcessAudioData, _recordingCancellation.Token);

                // Start volume monitoring
                _volumeTimer = new Timer(MonitorVolume, null, 0, VOLUME_UPDATE_INTERVAL);
            }
            catch (Exception ex)
            {
                _isRecording = false;
                _recordingCancellation?.Cancel();
                Console.WriteLine($"Error starting recording: {ex.Message}");
                throw;
            }
        }
    }

    private async Task ProcessAudioData()
    {
        byte[] buffer = new byte[BUFFER_SIZE];
        const int maxQueueSize = 50; // Limit queue size to prevent memory issues

        while (!_recordingCancellation.Token.IsCancellationRequested)
        {
            try
            {
                int bytesRead = await Task.Run(() => _audioRecord.Read(buffer, 0, buffer.Length));
                if (bytesRead > 0)
                {
                    // Only enqueue if we haven't exceeded our maximum queue size
                    if (_audioQueue.Count < maxQueueSize)
                    {
                        byte[] audioData = new byte[bytesRead];
                        Array.Copy(buffer, audioData, bytesRead);

                        // Convert PCM data to match required sample rate if needed
                        if (SAMPLE_RATE != 8000) // Original requirement was 8000Hz
                        {
                            audioData = ResampleAudio(audioData, SAMPLE_RATE, 8000);
                        }

                        _audioQueue.Enqueue(audioData);
                    }
                    else
                    {
                        // If queue is full, remove oldest item before adding new one
                        byte[] discardedData;
                        _audioQueue.TryDequeue(out discardedData);

                        byte[] audioData = new byte[bytesRead];
                        Array.Copy(buffer, audioData, bytesRead);

                        if (SAMPLE_RATE != 8000)
                        {
                            audioData = ResampleAudio(audioData, SAMPLE_RATE, 8000);
                        }

                        _audioQueue.Enqueue(audioData);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing audio data: {ex.Message}");
            }
        }
    }

    private byte[] ResampleAudio(byte[] input, int sourceRate, int targetRate)
    {
        // Convert bytes to shorts (16-bit audio)
        short[] shorts = new short[input.Length / 2];
        Buffer.BlockCopy(input, 0, shorts, 0, input.Length);

        // Calculate resampling parameters
        double ratio = (double)targetRate / sourceRate;
        int targetLength = (int)(shorts.Length * ratio);
        short[] result = new short[targetLength];

        // Simple linear interpolation resampling
        for (int i = 0; i < targetLength; i++)
        {
            double sourceIndex = i / ratio;
            int sourceIndexInt = (int)sourceIndex;
            double fraction = sourceIndex - sourceIndexInt;

            if (sourceIndexInt >= shorts.Length - 1)
                result[i] = shorts[shorts.Length - 1];
            else
            {
                short sample1 = shorts[sourceIndexInt];
                short sample2 = shorts[sourceIndexInt + 1];
                result[i] = (short)(sample1 + fraction * (sample2 - sample1));
            }
        }

        // Convert back to bytes
        byte[] output = new byte[result.Length * 2];
        Buffer.BlockCopy(result, 0, output, 0, output.Length);
        return output;
    }

    private void MonitorVolume(object state)
    {
        if (_isRecording && _mediaRecorder != null)
        {
            try
            {
                int maxAmplitude = _mediaRecorder.MaxAmplitude;

                // Convert amplitude to decibels and normalize to 0-1 range
                double db = maxAmplitude > 0 ? 20 * Math.Log10(maxAmplitude / 32767.0) : -160;
                float normalizedDb = (float)Math.Max(0, Math.Min(1, (db + 160) / 160));

                // Apply smoothing using exponential moving average
                float smoothedVolume = (float)(_lastVolume * (1 - VOLUME_SMOOTHING_FACTOR) +
                                             normalizedDb * VOLUME_SMOOTHING_FACTOR);
                _lastVolume = smoothedVolume;

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    VolumeChanged?.Invoke(smoothedVolume);
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error monitoring volume: {ex.Message}");
            }
        }
    }

    public async Task StopRecording()
    {
        if (_isDisposed)
        {
            throw new ObjectDisposedException(nameof(AndroidAudioRecorder));
        }

        if (_isRecording)
        {
            _isRecording = false;
            try
            {
                _volumeTimer?.Dispose();
                _recordingCancellation?.Cancel();

                if (_recordingTask != null)
                {
                    await _recordingTask;
                }

                _audioRecord?.Stop();
                _mediaRecorder?.Stop();
                _mediaRecorder?.Reset();
                _stopSignal.TrySetResult(true);

                // Initialize new recorders for the next recording
                InitializeMediaRecorder();
                InitializeAudioRecord();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error stopping recording: {ex.Message}");
                throw;
            }
        }
    }

    public async Task<byte[]> ReadAsync()
    {
        if (_isDisposed)
        {
            throw new ObjectDisposedException(nameof(AndroidAudioRecorder));
        }

        while (_isRecording)
        {
            if (_audioQueue.TryDequeue(out byte[] buffer))
            {
                return buffer;
            }

            if (await Task.WhenAny(_stopSignal.Task, Task.Delay(10)) == _stopSignal.Task)
            {
                return null;
            }
        }
        return null;
    }

    public void Dispose()
    {
        if (!_isDisposed)
        {
            _volumeTimer?.Dispose();
            _recordingCancellation?.Cancel();

            if (_isRecording)
            {
                try
                {
                    _audioRecord?.Stop();
                    _mediaRecorder?.Stop();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error stopping recording during disposal: {ex.Message}");
                }
            }

            _audioRecord?.Release();
            _audioRecord?.Dispose();
            _mediaRecorder?.Release();
            _mediaRecorder?.Dispose();

            _audioRecord = null;
            _mediaRecorder = null;
            _recordingCancellation?.Dispose();
            _stopSignal.TrySetCanceled();
            VolumeChanged = null;
            _isDisposed = true;
        }
        GC.SuppressFinalize(this);
    }
}

public class RTZROpenAPIClient
{
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly HttpClient _httpClient;
    private TokenInfo _token;
    private const string API_BASE = "https://openapi.vito.ai";
    private ClientWebSocket _ws;
    private CancellationTokenSource _cts;
    private AndroidAudioRecorder _audioRecorder;

    public RTZROpenAPIClient(string clientId, string clientSecret)
    {
        _clientId = clientId;
        _clientSecret = clientSecret;
        _httpClient = new HttpClient();
    }

    private async Task<string> GetToken()
    {
        if (_token == null || _token.ExpireAt < DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        {
            var content = new FormUrlEncodedContent(new[] {
                    new KeyValuePair<string, string>("client_id", _clientId),
                    new KeyValuePair<string, string>("client_secret", _clientSecret)
                });

            var response = await _httpClient.PostAsync($"{API_BASE}/v1/authenticate", content);
            response.EnsureSuccessStatusCode();
            var responseString = await response.Content.ReadAsStringAsync();
            _token = JsonConvert.DeserializeObject<TokenInfo>(responseString);
        }

        return _token.AccessToken;
    }

    public async Task StreamingTranscribe(Label originalLabel, Label translationLabel, int sampleRate, int channels, string targetLanguage)
    {
        var config = new Dictionary<string, string>
            {
                {"sample_rate", sampleRate.ToString()},
                {"encoding", "LINEAR16"},
                {"channels", channels.ToString()}
            };

        string queryString = string.Join("&", config.Select(kv => $"{kv.Key}={kv.Value}"));
        string streamingEndpoint = $"wss://{new Uri(API_BASE).Host}/v1/transcribe:streaming?{queryString}";

        _ws = new ClientWebSocket();
        _cts = new CancellationTokenSource();
        _audioRecorder = new AndroidAudioRecorder();

        try
        {
            string token = await GetToken();
            _ws.Options.SetRequestHeader("Authorization", $"Bearer {token}");
            await _ws.ConnectAsync(new Uri(streamingEndpoint), _cts.Token);

            await _audioRecorder.StartRecording();

            await Task.WhenAll(
                StreamAudio(_ws, _audioRecorder),
                TranscribeAndTranslate(_ws, originalLabel, translationLabel, targetLanguage)
            ).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in StreamingTranscribe: {ex.Message}");
            await CleanupResources();
            throw;
        }

    }

    public async Task StopTranscription()
    {
        await CleanupResources();
    }

    private async Task CleanupResources()
    {
        try
        {
            // Cancel ongoing operations
            if (_cts?.IsCancellationRequested == false)
            {
                _cts.Cancel();
            }

            // Stop audio recording
            if (_audioRecorder != null)
            {
                await _audioRecorder.StopRecording();
                _audioRecorder.Dispose();
                _audioRecorder = null;
            }

            // Close WebSocket connection
            if (_ws != null && (_ws.State == WebSocketState.Open || _ws.State == WebSocketState.Connecting))
            {
                try
                {
                    await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client closed connection",
                        new CancellationTokenSource(TimeSpan.FromSeconds(5)).Token);
                }
                catch (OperationCanceledException)
                {
                    // Force close if graceful shutdown times out
                    _ws.Abort();
                }
                finally
                {
                    _ws.Dispose();
                    _ws = null;
                }
            }

            // Dispose of cancellation token source
            _cts?.Dispose();
            _cts = null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error during cleanup: {ex.Message}");
            // Ensure resources are disposed even if an error occurs
            _audioRecorder?.Dispose();
            _ws?.Dispose();
            _cts?.Dispose();

            _audioRecorder = null;
            _ws = null;
            _cts = null;
        }
    }

    private async Task StreamAudio(ClientWebSocket ws, AndroidAudioRecorder audioRecorder)
    {
        try
        {
            while (!_cts.Token.IsCancellationRequested)
            {
                var buffer = await audioRecorder.ReadAsync();
                if (buffer == null) break;

                if (ws.State == WebSocketState.Open)
                {
                    await ws.SendAsync(new ArraySegment<byte>(buffer), WebSocketMessageType.Binary, true, _cts.Token);
                }
                else
                {
                    break;
                }
            }

            if (ws.State == WebSocketState.Open)
            {
                await ws.SendAsync(new ArraySegment<byte>(System.Text.Encoding.UTF8.GetBytes("EOS")),
                    WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in StreamAudio: {ex.Message}");
            throw;
        }
    }

    private async Task TranscribeAndTranslate(ClientWebSocket ws, Label originalLabel, Label translationLabel, string targetLanguage)
    {
        var buffer = new byte[4096];
        try
        {
            while (ws.State == WebSocketState.Open && !_cts.Token.IsCancellationRequested)
            {
                var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), _cts.Token);
                if (result.MessageType == WebSocketMessageType.Text)
                {
                    string message = System.Text.Encoding.UTF8.GetString(buffer, 0, result.Count);
                    var msg = JsonConvert.DeserializeObject<dynamic>(message);

                    if (msg.final == true)
                    {
                        string finalResult = msg.alternatives[0].text;
                        MainThread.BeginInvokeOnMainThread(() => originalLabel.Text = finalResult);

                        string translatedResult = await TranslateText(finalResult, targetLanguage);
                        MainThread.BeginInvokeOnMainThread(() => translationLabel.Text = translatedResult);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal cancellation, no need to handle
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in TranscribeAndTranslate: {ex.Message}");
            throw;
        }
    }

    private async Task<string> TranslateText(string text, string targetLanguage)
    {
        const string ClientId = "p5txj2kf5e";
        const string ClientSecret = "WUC6xB3n52ehl5pLf5qWofRM3FJZyKnq9Gh5YPfU";
        const string ApiUrl = "https://naveropenapi.apigw.ntruss.com/nmt/v1/translation";
        const string sourceLanguage = "ko";

        try
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("X-NCP-APIGW-API-KEY-ID", ClientId);
                client.DefaultRequestHeaders.Add("X-NCP-APIGW-API-KEY", ClientSecret);

                var encodedText = HttpUtility.UrlEncode(text);
                var content = new StringContent(
                   $"source={sourceLanguage}&target={targetLanguage}&text={encodedText}",
                   System.Text.Encoding.UTF8,
                   "application/x-www-form-urlencoded");

                var response = await client.PostAsync(ApiUrl, content);
                var responseCode = (int)response.StatusCode;

                if (responseCode == 200)
                {
                    var responseBody = await response.Content.ReadAsStringAsync();
                    var resultJson = JObject.Parse(responseBody);
                    return resultJson["message"]["result"]["translatedText"].ToString();
                }
                else
                {
                    //return responseCode switch
                    //    {
                    //        401 => "Authentication error: Please check API credentials",
                    //        403 => "Access denied: Please check API permissions",
                    //        _ => $"API error: {responseCode}"
                    //    };
                }
            }
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"HTTP Request Error: {ex.Message}");
            return "Network error occurred";
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Translation Error: {ex.Message}");
            return "An unexpected error occurred";
        }
    }
}

public class TokenInfo
{
    [JsonProperty("access_token")]
    public string AccessToken { get; set; }

    [JsonProperty("expire_at")]
    public long ExpireAt { get; set; }
}


