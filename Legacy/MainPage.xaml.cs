
namespace MauiApp152
{
    public partial class MainPage : ContentPage
    {
        public static List<string>? langList = null;
        public static int langListRepeatNum = 3;
        public static int langListCount = -1;

        public static string langFrom = "English";
        public static string langTo = "Spanish";
        public MainPage()
        {
            InitializeComponent();
            langList =
            [
                "Afghanistan", "Albania", "Algeria", "Andorra", "Angola", "Anguilla", "Antigua & Barbuda", "Argentina", "Armenia", "Aruba", "Australia", "Austria", "Azerbaijan", "Bahamas", "Bahrain", "Bangladesh", "Barbados", "Belarus", "Belgium", "Belize", "Benin", "Bermuda", "Bhutan", "Bolivia", "Bosnia & Herzegovina", "Botswana", "Brazil", "British Virgin Islands", "Brunei", "Bulgaria", "Burkina Faso", "Burundi", "Cambodia", "Cameroon", "Cape Verde", "Cayman Islands", "Chad", "Chile", "China", "Colombia", "Congo", "Cook Islands", "Costa Rica", "Cote D Ivoire", "Croatia", "Cruise Ship", "Cuba", "Cyprus", "Czech Republic", "Denmark", "Djibouti", "Dominica", "Dominican Republic", "Ecuador", "Egypt", "El Salvador", "Equatorial Guinea", "Estonia", "Ethiopia", "Falkland Islands", "Faroe Islands", "Fiji", "Finland", "France", "French Polynesia", "French West Indies", "Gabon", "Gambia", "Georgia", "Germany", "Ghana", "Gibraltar", "Greece", "Greenland", "Grenada", "Guam", "Guatemala", "Guernsey", "Guinea", "Guinea Bissau", "Guyana", "Haiti", "Honduras", "Hong Kong", "Hungary", "Iceland", "India", "Indonesia", "Iran", "Iraq", "Ireland", "Isle of Man", "Israel", "Italy", "Jamaica", "Japan", "Jersey", "Jordan", "Kazakhstan", "Kenya", "Kuwait", "Kyrgyz Republic", "Laos", "Latvia", "Lebanon", "Lesotho", "Liberia", "Libya", "Liechtenstein", "Lithuania", "Luxembourg", "Macau", "Macedonia", "Madagascar", "Malawi", "Malaysia", "Maldives", "Mali", "Malta", "Mauritania", "Mauritius", "Mexico", "Moldova", "Monaco", "Mongolia", "Montenegro", "Montserrat", "Morocco", "Mozambique", "Namibia", "Nepal", "Netherlands", "Netherlands Antilles", "New Caledonia", "New Zealand", "Nicaragua", "Niger", "Nigeria", "Norway", "Oman", "Pakistan", "Palestine", "Panama", "Papua New Guinea", "Paraguay", "Peru", "Philippines", "Poland", "Portugal", "Puerto Rico", "Qatar", "Reunion", "Romania", "Russia", "Rwanda", "Saint Pierre & Miquelon", "Samoa", "San Marino", "Satellite", "Saudi Arabia", "Senegal", "Serbia", "Seychelles", "Sierra Leone", "Singapore", "Slovakia", "Slovenia", "South Africa", "South Korea", "Spain", "Sri Lanka", "St Kitts & Nevis", "St Lucia", "St Vincent", "St. Lucia", "Sudan", "Suriname", "Swaziland", "Sweden", "Switzerland", "Syria", "Taiwan", "Tajikistan", "Tanzania", "Thailand", "Timor L'Este", "Togo", "Tonga", "Trinidad & Tobago", "Tunisia", "Turkey", "Turkmenistan", "Turks & Caicos", "Uganda", "Ukraine", "United Arab Emirates", "United Kingdom", "Uruguay", "Uzbekistan", "Venezuela", "Vietnam", "Virgin Islands (US)", "Yemen", "Zambia", "Zimbabwe",
                langFrom,
                langTo,
            ];
            langList = langList.Distinct().ToList();
            langList.Sort();
            langListCount = langList.Count();
             
            //this.LangeChangeSingle(this.lblLangFrom, true);
            //this.LangeChangeSingle(this.lblLangTo, false);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            //this.lblLangFrom.Text = MainPage.langFrom;
            //this.lblLangTo.Text = MainPage.langTo;
        }

        private void LangeChangeSingle(Label lbl, bool isLangFrom)
        {
            var tapGesture = new TapGestureRecognizer();
            tapGesture.Tapped += async (s, e) =>
            {
                await Navigation.PushModalAsync(new Page_History(GetWinSize(), isLangFrom));
            };

            lbl.GestureRecognizers.Add(tapGesture);
        }

        private void imgBtnChangeLang_Clicked(object sender, EventArgs e)
        {
            //this.lblLangFrom.SwapLang(this.lblLangTo);
        }

        private Size GetWinSize()
        {
#if WINDOWS
                return new Size(this.Width, this.Height);
#endif
            return default;
        }

        private async void imgBtnModeVoice_Clicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new PageVoice(GetWinSize()));
        }

        private async void imgBtnModeImage_Clicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new Page_Image(GetWinSize()));
        }

        private async void imgBtnModeText_Clicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new Page_Text(GetWinSize()));
        }

        private async void imgBtnModeHistory_Clicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new PageHistory_2(GetWinSize()));

        }
    }

}
