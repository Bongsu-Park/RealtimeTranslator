using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace MauiApp152
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class PageHistory_2 : ContentPage
    {
        public PageHistory_2(Size size = default)
        {
            InitializeComponent();
#if WINDOWS
            if (size != default)
            {
                this.WidthRequest = size.Width;
                this.HeightRequest = size.Height;
            }
#endif 
        }

        private async void ImageButton_Clicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }



        private async void OnFileSelectClicked(object sender, EventArgs e)
        {
            try
            {
                var result = await FilePicker.PickAsync(new PickOptions
                {
                    FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                { DevicePlatform.iOS, new[] { "public.text" } },
                { DevicePlatform.Android, new[] { "text/plain" } },
                { DevicePlatform.WinUI, new[] { ".txt" } },
                { DevicePlatform.macOS, new[] { "txt" } }
            })
                });

                if (result != null)
                {
                    string fileContent = await ReadTextFile(result.FullPath);
                    DisplayFileContent(fileContent);
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("오류", $"파일 선택 중 오류가 발생했습니다: {ex.Message}", "확인");
            }
        }

        private async Task<string> ReadTextFile(string filePath)
        {
            using (StreamReader reader = new StreamReader(filePath))
            {
                return await reader.ReadToEndAsync();
            }
        }

        private void DisplayFileContent(string content)
        {
            var lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            var translationHistory = new List<TranslationItem>();

            foreach (var line in lines)
            {
                translationHistory.Add(new TranslationItem
                {
                    OriginalText = line,
                });
            }

            TranslationHistoryList.ItemTemplate = new DataTemplate(() =>
            {
                var label = new Label
                {
                    LineBreakMode = LineBreakMode.WordWrap,
                    MaxLines = -1
                };
                label.SetBinding(Label.TextProperty, "OriginalText");
                return new ViewCell { View = label };
            });

            TranslationHistoryList.ItemsSource = translationHistory;
        }

        public class TranslationItem
        {
            public string OriginalText { get; set; }
            public string TranslatedText { get; set; }
        }


    }
}