using CommunityToolkit.Maui.Layouts;

namespace MauiApp152
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class Page_History : ContentPage
    {
        private int rowHeight = 80;
        private double tblHeight = -1;
        private bool firstScroll = false;

        private bool isLangFrom = false;
        public Page_History(Size size = default, bool isLangFrom = true)
        {
            InitializeComponent();
#if WINDOWS
            if (size != default)
            {
                this.WidthRequest = size.Width;
                this.HeightRequest = size.Height;
            }
#endif   

            this.isLangFrom = isLangFrom;
            this.lblLangHint.Text = $"Translate {(isLangFrom ? "from" : "to")}";

            this.stackLang.Children.Clear();

            for (int i = 0; i < MainPage.langList.Count; i++)
            {
                var frame = new Frame
                {
                    Padding = new Thickness(0),
                    Margin = new Thickness(40, 0, 40, 0),
                    CornerRadius = 20,
                    //BackgroundColor = Color.LightGray, 
                    HasShadow = true,
                    //BackgroundColor = Color.FromArgb("#E7EEFE"),
                    BorderColor = Color.FromArgb("#E7EEFE"),
                    HeightRequest = this.rowHeight,
                };


                DockLayout doc = new()
                {
                    HeightRequest = this.rowHeight,
                    VerticalOptions = LayoutOptions.Center,
                    //Margin = new Thickness(20, 20, 20, 20),
                    //Padding = new Thickness(20, 20, 20, 20)
                };


                var label = new Label()
                {
                    Text = MainPage.langList[i],
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                    FontSize = 28,
                    FontFamily = "Poppins-Medium",
                    TextColor = Color.FromArgb("#4A4C58"),
                    //Margin = new Thickness(0, 20, 0, 20),
                    HeightRequest = this.rowHeight
                };

                var image = new Image
                {
                    Source = "icoin_play.png",
                    HeightRequest = 20,
                    WidthRequest = 20,
                    HorizontalOptions = LayoutOptions.End,
                    VerticalOptions = LayoutOptions.Center,
                    IsVisible = false,
                    Margin = new Thickness(0, -this.rowHeight, 20, 0),
                };

                doc.Children.Add(label);
                doc.Children.Add(image);

                frame.Content = doc;

                this.stackLang.Children.Add(frame);

            }

            this.stackLang.SizeChanged += (s, e) =>
            {
                if (!firstScroll)
                {
                    this.tblHeight = this.stackLang.Height;
                    this.firstScroll = true;
                    int langIndex = MainPage.langList.IndexOf(isLangFrom ? MainPage.langFrom : MainPage.langTo)
                        //+ ((MainPage.langListRepeatNum - 2) * MainPage.langListCount)
                        ;
                    ScrollToItem(langIndex);
                }
            };

            this.btnSelect.Clicked += (s, e) =>
            {

                this.ImageButton_Clicked(null, null);
            };
        }

        private async void ScrollToItem(int index)
        {
            if (index >= 0 && index < this.stackLang.Children.Count)
            {
                var target = this.stackLang.Children[index];
                var boundingBox = target.Measure(double.PositiveInfinity, double.PositiveInfinity);
                int totalRowInView = Convert.ToInt32(Math.Floor(((double)this.scrollView.Height / (double)boundingBox.Height / (double)2)));
                // Valid index
                index -= totalRowInView + 1;
                double targetY = this.stackLang.Children.Take(index).Sum(child => child.Height) + (boundingBox.Height / 2);
                await scrollView.ScrollToAsync(0, targetY, animated: true);
            }
        }

        private string langSelected = string.Empty;
        private void OnScrollViewScrolled(object sender, ScrolledEventArgs e)
        {
            double scrollY = e.ScrollY;

            for (int i = 0; i < this.stackLang.Children.Count; i++)
            {
                var frame = (Frame)this.stackLang.Children[i];
                var dockLayout = (DockLayout)frame.Content;
                //Label label = (Label)dockLayout.Children[0];

                double itemY = frame.Y;

                bool isSelect = scrollY + this.scrollView.Height / 2 >= itemY && scrollY + this.scrollView.Height / 2 < itemY + frame.Height;

                var lb = ((Label)dockLayout.Children[0]);
                lb.TextColor = isSelect ? Color.FromArgb("#A176D1") : Color.FromArgb("#4A4C58");
                lb.FontFamily = !isSelect ? "Poppins-Medium" : "Poppins-SemiBold";
                lb.FontSize = !isSelect ? 28 : 34;

                ((Image)dockLayout.Children[1]).IsVisible = isSelect;

                if (isSelect)
                {
                    langSelected = lb.Text;
                    this.lblLangFrom.Text = MainPage.langFrom;
                    this.lblLangTo.Text = MainPage.langTo;

                    dockLayout.Background = Color.FromArgb("#F0F0F3");
                    frame.CornerRadius = 20;
                }
                else
                {
                    //dockLayout.Background = Color.FromRgba(0, 0, 0, 0);
                    //frame.Background = Color.FromRgba(0, 0, 0, 0);
                    //frame.BorderColor = Color.FromRgba(0, 0, 0, 0);
                    //frame.BackgroundColor = Color.FromRgba(0, 0, 0, 0);

                    dockLayout.Background = Color.FromArgb("#E7EEFE");
                    frame.Background = Color.FromArgb("#E7EEFE");
                    frame.BorderColor = Color.FromArgb("#E7EEFE");
                    frame.BackgroundColor = Color.FromArgb("#E7EEFE");
                    frame.CornerRadius = 0;
                }
            }
        }

        private async void ImageButton_Clicked(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(langSelected))
            {
                if (isLangFrom) { MainPage.langFrom = langSelected; } else { MainPage.langTo = langSelected; }
            }

            if (Navigation.NavigationStack.Contains(this))
            {
                await Navigation.PopAsync();
            }
            else if (Navigation.ModalStack.Contains(this))
            {
                await Navigation.PopModalAsync();
            }
        }

        private void ImageButton_Clicked_1(object sender, EventArgs e)
        {
            this.lblLangFrom.SwapLang(this.lblLangTo);
        }
    }
}