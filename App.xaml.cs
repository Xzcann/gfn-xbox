using System;
using System.Linq;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.Activation;
using Windows.Gaming.Input;
using Windows.Storage;
using Windows.UI.Core;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace GfnXbox
{
    sealed partial class App : Application
    {
        const string Gfn = "https://play.geforcenow.com/";
        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly bool cursor;
        private bool heldMode;
        private bool heldDiag;
        private bool diag;

        public App()
        {
            // Pide a WebView2 usar la GPU (debe ir antes de crearlo)
            Environment.SetEnvironmentVariable("WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS", "--ignore-gpu-blocklist --enable-gpu-rasterization --enable-zero-copy");
            InitializeComponent();
            cursor = !(ApplicationData.Current.LocalSettings.Values["juego"] is bool j && j);
            RequiresPointerMode = cursor ? ApplicationRequiresPointerMode.Auto : ApplicationRequiresPointerMode.WhenRequested;
            UnhandledException += (s, e) => { e.Handled = true; ShowError(e.Message + "\n" + e.Exception); };
        }

        private static void ShowError(string text)
        {
            var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 22, Margin = new Thickness(60) };
            Window.Current.Content = new ScrollViewer { Content = block };
            Window.Current.Activate();
        }

        private static bool Pressed(GamepadButtons now, GamepadButtons combo)
        {
            return (now & combo) == combo;
        }

        protected override async void OnLaunched(LaunchActivatedEventArgs args)
        {
            if (Window.Current.Content != null) { Window.Current.Activate(); return; }
            try
            {
                Resources.MergedDictionaries.Add(new XamlControlsResources());
                ApplicationViewScaling.TrySetDisableLayoutScaling(true);
                ApplicationView.GetForCurrentView().SetDesiredBoundsMode(ApplicationViewBoundsMode.UseCoreWindow);

                var web = new WebView2();
                Window.Current.Content = new Page { Content = web };
                Window.Current.Activate();
                SystemNavigationManager.GetForCurrentView().BackRequested += (s, e) => e.Handled = true;

                await web.EnsureCoreWebView2Async();
                if (web.CoreWebView2 == null) { ShowError("WebView2 no se creó."); return; }
                web.CoreWebView2.Settings.IsStatusBarEnabled = false;
                web.CoreWebView2.NewWindowRequested += (s, e) => { e.Handled = true; s.Navigate(e.Uri); };
                web.Source = new Uri(Gfn);
                web.Focus(FocusState.Programmatic);

                // View + Menu: cursor o juego (cierra la app). View + Y: diagnostico de GPU
                timer.Interval = TimeSpan.FromMilliseconds(200);
                timer.Tick += (s, e) =>
                {
                    var pad = Gamepad.Gamepads.FirstOrDefault();
                    if (pad == null) return;
                    var b = pad.GetCurrentReading().Buttons;
                    bool mode = Pressed(b, GamepadButtons.View | GamepadButtons.Menu);
                    bool check = Pressed(b, GamepadButtons.View | GamepadButtons.Y);
                    if (mode && !heldMode)
                    {
                        ApplicationData.Current.LocalSettings.Values["juego"] = cursor;
                        Exit();
                    }
                    if (check && !heldDiag)
                    {
                        diag = !diag;
                        web.CoreWebView2.Navigate(diag ? "edge://gpu" : Gfn);
                    }
                    heldMode = mode;
                    heldDiag = check;
                };
                timer.Start();
            }
            catch (Exception ex)
            {
                ShowError(ex.ToString());
            }
        }
    }
}
