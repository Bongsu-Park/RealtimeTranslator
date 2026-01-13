using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MauiApp152
{
    public static class Utils
    { 
        public static (string str_1, string str_2) SwapTo(this string str_1, string str_2)
        {
            return (str_2, str_1);
        }

        public static void SwapLang(this Label lbl_1, Label lbl_2)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                var (str_1, str_2) = lbl_1.Text.SwapTo(lbl_2.Text);
                lbl_1.Text = str_1;
                lbl_2.Text = str_2;
                MainPage.langFrom = str_1;
                MainPage.langTo = str_2;
            });
        }
    }
}
