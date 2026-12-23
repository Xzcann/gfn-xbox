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
        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly bool cursor;
        private bool held;

        public App()
        {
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
                web.Source = new Uri("https://play.geforcenow.com/");
                web.Focus(FocusState.Programmatic);

                // View + Menu: cambia entre cursor y juego, y cierra la app
                timer.Interval = TimeSpan.FromMilliseconds(200);
                timer.Tick += (s, e) =>
                {
                    var pad = Gamepad.Gamepads.FirstOrDefault();
                    if (pad == null) return;
                    var combo = GamepadButtons.View | GamepadButtons.Menu;
                    bool down = (pad.GetCurrentReading().Buttons & combo) == combo;
                    if (down && !held)
                    {
                        ApplicationData.Current.LocalSettings.Values["juego"] = cursor;
                        Exit();
                    }
                    held = down;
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
