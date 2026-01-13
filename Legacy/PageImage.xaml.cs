using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
//using Bumptech.Glide.Load.Data;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using Newtonsoft.Json.Linq;

namespace MauiApp152
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class Page_Image : ContentPage
    {
        private Size size;

        private string clientId = "p5txj2kf5e";
        private string clientSecret = "WUC6xB3n52ehl5pLf5qWofRM3FJZyKnq9Gh5YPfU";
        private string requestID = "";
        private string checkID = "";
        private Stream selectedFileStream;

        string downloadPath = "";
        string fileName = "";

        public Page_Image(Size size = default)
        {
            this.size = size;
            InitializeComponent();

            // 언어 목록 설정
            SourceLanguagePicker.ItemsSource = new List<string> { "Korean", "English", "Japanese", "Chinese" };
            TargetLanguagePicker.ItemsSource = new List<string> { "Korean", "English", "Japanese", "Chinese" };
#if WINDOWS
                if (size != default)
                {
                    this.WidthRequest = size.Width;
                    this.HeightRequest = size.Height;
                }
#endif
        }

        private string GetSelectedLanguage(Picker picker)
        {
            return picker.SelectedIndex switch
            {
                0 => "ko", // Korean
                1 => "en", // English
                2 => "ja", // Japanese
                3 => "zh-CN", // Chinese
                _ => null  // Default (none selected)
            };
        }

        private async void ImageButton_Clicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }

        // 파일 선택 이벤트
        private async void OnPickFileClicked(object sender, EventArgs e)
        {
            try
            {
                var fileResult = await FilePicker.PickAsync();
                if (fileResult != null)
                {
                    StatusLabel.Text = $"선택된 파일: {fileResult.FileName}";
                    selectedFileStream = await fileResult.OpenReadAsync();
                    UploadButton.IsEnabled = true; // 업로드 버튼 활성화 

                    downloadPath = fileResult.FullPath.Substring(0, fileResult.FullPath.Length - fileResult.FileName.Length);
                    fileName = fileResult.FileName.Substring(0, fileResult.FileName.Length - 4);
                }
                else
                {
                    StatusLabel.Text = "파일이 선택되지 않았습니다.";
                }
            }
            catch (Exception ex)
            {
                StatusLabel.Text = $"파일 선택 중 오류 발생: {ex.Message}";
            }
        }

        // 파일 업로드 이벤트
        private async void OnUploadClicked(object sender, EventArgs e)
        {
            if (selectedFileStream == null)
            {
                StatusLabel.Text = "업로드할 파일을 먼저 선택하세요.";
                return;
            }

            await RequestTranslationFile();
        }

        // 파일 상태 확인 이벤트
        private async void OnCheckClicked(object sender, EventArgs e)
        {
            await CheckTranslationFile();
        }

        // 파일 다운로드 이벤트
        private async void OnDownloadClicked(object sender, EventArgs e)
        {
            await DownloadTranslationFile();
        }

        // 번역 요청
        private async Task RequestTranslationFile()
        {
            using (var httpClient = new HttpClient())
            {
                using (var formData = new MultipartFormDataContent())
                {
                    string transurl = "https://naveropenapi.apigw.ntruss.com/doc-trans/v1/translate";

                    string sourceLanguage = GetSelectedLanguage(SourceLanguagePicker);
                    string targetLanguage = GetSelectedLanguage(TargetLanguagePicker);

                    if (sourceLanguage == null || targetLanguage == null)
                    {
                        StatusLabel.Text = "언어 선택을 하지 않았습니다.";
                        return;
                    }

                    formData.Add(new StringContent(sourceLanguage), "source");
                    formData.Add(new StringContent(targetLanguage), "target");

                    if (selectedFileStream != null)
                    {
                        formData.Add(new StreamContent(selectedFileStream), "file", "requestTest.pdf");
                    }

                    httpClient.DefaultRequestHeaders.Add("X-NCP-APIGW-API-KEY-ID", clientId);
                    httpClient.DefaultRequestHeaders.Add("X-NCP-APIGW-API-KEY", clientSecret);

                    try
                    {
                        HttpResponseMessage response = await httpClient.PostAsync(transurl, formData);
                        string responseBody = await response.Content.ReadAsStringAsync();

                        JObject jsonResponse = JObject.Parse(responseBody);
                        if (jsonResponse["data"] == null)
                        {
                            StatusLabel.Text = jsonResponse.ToString();
                            //StatusLabel.Text = "번역 요청에 실패했습니다.";
                            UploadButton.IsEnabled = false;
                        }
                        else if (jsonResponse["data"] != null)
                        {
                            requestID = jsonResponse["data"]["requestId"].ToString();
                            StatusLabel.Text = "번역 요청이 성공적으로 전송되었습니다.";
                            CheckButton.IsEnabled = true;
                        }
                    }
                    catch (HttpRequestException e)
                    {
                        StatusLabel.Text = $"번역 요청 중 오류 발생: {e.Message}";
                    }
                }
            }
        }

        // 번역 상태 확인
        private async Task CheckTranslationFile()
        {
            using (var httpClient = new HttpClient())
            {
                string checkurl = $"https://naveropenapi.apigw.ntruss.com/doc-trans/v1/status?requestId={requestID}";
                httpClient.DefaultRequestHeaders.Add("X-NCP-APIGW-API-KEY-ID", clientId);
                httpClient.DefaultRequestHeaders.Add("X-NCP-APIGW-API-KEY", clientSecret);

                try
                {
                    HttpResponseMessage checkResponse = await httpClient.GetAsync(checkurl);
                    checkResponse.EnsureSuccessStatusCode();
                    string checkresponseBody = await checkResponse.Content.ReadAsStringAsync();
                    JObject jsonResponse = JObject.Parse(checkresponseBody);
                    if (jsonResponse["data"]["status"].ToString() == "COMPLETE")
                    {
                        StatusLabel.Text = "번역 완료했습니다.";
                        DownloadButton.IsEnabled = true; // 버튼 활성화(다운로드)
                    }
                    else if (jsonResponse["data"]["status"].ToString() == "PROGRESS")
                    {
                        string percent = jsonResponse["data"]["progressPercent"].ToString();
                        string labelText = String.Format("번역이 {0}% 진행 중 입니다.", percent);
                        StatusLabel.Text = labelText;
                    }
                    else if (jsonResponse["data"]["status"].ToString() == "FAILED")
                    {
                        StatusLabel.Text = "번역 상태 확인 호출에 실패했습니다.";
                    }
                }
                catch (HttpRequestException e)
                {
                    StatusLabel.Text = $"번역 상태 확인 중 오류 발생: {e.Message}";
                }
            }
        }

        // 번역 파일 다운로드
        private async Task DownloadTranslationFile()
        {
            using (var httpClient = new HttpClient())
            {
                string downurl = $"https://naveropenapi.apigw.ntruss.com/doc-trans/v1/download?requestId={requestID}";

                httpClient.DefaultRequestHeaders.Add("X-NCP-APIGW-API-KEY-ID", clientId);
                httpClient.DefaultRequestHeaders.Add("X-NCP-APIGW-API-KEY", clientSecret);

                try
                {
                    HttpResponseMessage downloadResponse = await httpClient.GetAsync(downurl);
                    downloadResponse.EnsureSuccessStatusCode();

                    //var filePath = Path.Combine(FileSystem.AppDataDirectory, "TranslatedFile.pdf");
                    fileName = String.Format("{0}_Translation", fileName);
                    var filePath = String.Format("{0}{1}.pdf", downloadPath, fileName);

                    using (var fileStream = File.Create(filePath))
                    {
                        await downloadResponse.Content.CopyToAsync(fileStream);
                    }

                    StatusLabel.Text = $"파일이 성공적으로 다운로드되었습니다: {filePath}";
                }
                catch (HttpRequestException e)
                {
                    StatusLabel.Text = $"파일 다운로드 중 오류 발생: {e.Message}";
                }
            }
        }
    }
}