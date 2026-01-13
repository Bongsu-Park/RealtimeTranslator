using System.Text;
using System.Web;
using System;
using System.Net.Http;
using System.Text;
using System.Web;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MauiApp152
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class Page_Text : ContentPage
    {
        private Size size;
        public Page_Text(Size size = default)
        {
            this.size = size;
            InitializeComponent();
#if WINDOWS
            if (size != default)
            {
                this.WidthRequest = size.Width;
                this.HeightRequest = size.Height;
            }
#endif

            // 언어 목록 설정
            SourceLanguagePicker.ItemsSource = new List<string> { "Korean", "English", "Japanese", "Chinese" };
            TargetLanguagePicker.ItemsSource = new List<string> { "Korean", "English", "Japanese", "Chinese" };

            _translator = new Translator(); // Translator 클래스 인스턴스 생성
        }

        private void LangeChangeSingle(Label lbl, bool isLangFrom)
        {
            var tapGesture = new TapGestureRecognizer();
            tapGesture.Tapped += async (s, e) =>
            {
                await Navigation.PushModalAsync(new Page_History(this.size, isLangFrom));
            };

            lbl.GestureRecognizers.Add(tapGesture);
        }

        private async void ImageButton_Clicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }

        private void ImageButton_Clicked_1(object sender, EventArgs e)
        {
            //this.lblLangFrom.SwapLang(this.lblLangTo); 
        }

        private Translator _translator;

       

        private async void OnTranslateClicked(object sender, EventArgs e)
        {
            string inputText = InputText.Text;

            if (string.IsNullOrWhiteSpace(inputText))
            {
                await DisplayAlert("오류", "번역할 텍스트를 입력하세요.", "확인");
                return;
            }

            string sourceLanguage = GetSelectedLanguage(SourceLanguagePicker);
            string targetLanguage = GetSelectedLanguage(TargetLanguagePicker);
            
            if (string.IsNullOrEmpty(targetLanguage))
            {
                await DisplayAlert("오류", "번역할 언어를 선택하세요.", "확인");
                return;
            }

            TranslatedLabel.Text = "번역 중...";

            try
            {
                // 번역 호출
                string translatedText = await _translator.TranslateAsync(inputText, sourceLanguage, targetLanguage);

                if (!string.IsNullOrEmpty(translatedText))
                {
                    TranslatedLabel.Text = translatedText;
                }
                else
                {
                    TranslatedLabel.Text = "번역에 실패했습니다.";
                }
            }
            catch (Exception ex)
            {
                TranslatedLabel.Text = $"오류: {ex.Message}";
            }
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

    }

    public class Translator
    {
        private const string ClientId = "p5txj2kf5e"; // Naver API Client ID
        private const string ClientSecret = " WUC6xB3n52ehl5pLf5qWofRM3FJZyKnq9Gh5YPfU"; // Naver API Client Secret
        private const string ApiUrl = "https://naveropenapi.apigw.ntruss.com/nmt/v1/translation";

        public async Task<string> TranslateAsync(string sourceText, string sourceLanguage = "ko", string targetLanguage = "en")
        {
            try
            {
                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Add("X-NCP-APIGW-API-KEY-ID", ClientId);
                    client.DefaultRequestHeaders.Add("X-NCP-APIGW-API-KEY", ClientSecret);

                    var encodedText = HttpUtility.UrlEncode(sourceText);
                    var content = new StringContent($"source={sourceLanguage}&target={targetLanguage}&text={encodedText}",
                                                    Encoding.UTF8,
                                                    "application/x-www-form-urlencoded");

                    var response = await client.PostAsync(ApiUrl, content);
                    var responseCode = (int)response.StatusCode;

                    if (responseCode == 200)
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();
                        var resultJson = JObject.Parse(responseBody);
                        return resultJson["message"]["result"]["translatedText"].ToString();
                    }
                    else if (responseCode == 401)
                    {
                        ErrorMessage("Unauthorized", "API 키 또는 클라이언트 ID를 확인하세요.");
                        return null;
                    }
                    else if (responseCode == 403)
                    {
                        ErrorMessage("Forbidden", "서버에 접근할 권한이 없습니다.");
                        return null;
                    }
                    else
                    {
                        ErrorMessage("Error", $"API 응답 오류: {responseCode}");
                        return null;
                    }
                }
            }
            catch (HttpRequestException e)
            {
                ErrorMessage("HTTP 요청 오류", e.Message);
                return null;
            }
            catch (Exception e)
            {
                ErrorMessage("예기치 않은 오류", e.Message);
                return null;
            }
        }

        private void ErrorMessage(string title, string message)
        {
            Console.WriteLine($"{title}: {message}");
        }
    }
}