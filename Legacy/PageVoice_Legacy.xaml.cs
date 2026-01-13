namespace MauiApp152
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class Page_Voice : ContentPage
    {
        public Page_Voice(Size size = default)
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

        private void OnScrollViewScrolled(object sender, ScrolledEventArgs e)
        {

        }

        private async void ImageButton_Clicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }

        private void ImageButton_Clicked_1(object sender, EventArgs e)
        {
            this.lblLangFrom.SwapLang(this.lblLangTo); 
        }
    }
}