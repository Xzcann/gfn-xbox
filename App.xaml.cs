using System;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Gaming.Input;
using Windows.UI.Core;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace GfnXbox
{
    sealed partial class App : Application
    {
        const string Home = "https://inicio.local/home.html";
        const string Theme = "document.addEventListener('DOMContentLoaded',()=>{const s=document.createElement('style');s.textContent='::selection{background:#e0337f;color:#fff}::-webkit-scrollbar{width:10px;background:#140a1a}::-webkit-scrollbar-thumb{background:#b0307f}input,textarea{caret-color:#ff5fa8}:focus-visible{outline-color:#ff5fa8!important}';document.documentElement.appendChild(s)})";
        private WebView2 web;
        private bool pointer = true;
        private bool heldToggle;
        private bool heldHome;
        private readonly DispatcherTimer timer = new DispatcherTimer();

        public App()
        {
            InitializeComponent();
            UnhandledException += (s, e) => { e.Handled = true; ShowError(e.Message + "\n" + e.Exception); };
            RequiresPointerMode = ApplicationRequiresPointerMode.WhenRequested;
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
            var step = "inicio";
            try
            {
            step = "recursos";
            Resources.MergedDictionaries.Add(new XamlControlsResources());
            step = "ventana";

            ApplicationViewScaling.TrySetDisableLayoutScaling(true);
            ApplicationView.GetForCurrentView().SetDesiredBoundsMode(ApplicationViewBoundsMode.UseCoreWindow);

            step = "crear WebView2";
            web = new WebView2();
            Window.Current.Content = new Page { Content = web };
            Window.Current.Activate();

            SystemNavigationManager.GetForCurrentView().BackRequested += (s, e) =>
            {
                e.Handled = true;
                if (pointer && web.CanGoBack) web.GoBack();
            };

            step = "iniciar WebView2";
            var loaded = new System.Threading.Tasks.TaskCompletionSource<bool>();
            web.Loaded += (s, e) => loaded.TrySetResult(true);
            await System.Threading.Tasks.Task.WhenAny(loaded.Task, System.Threading.Tasks.Task.Delay(3000));
            Exception initError = null;
            web.CoreWebView2Initialized += (s, e) => initError = e.Exception;
            await web.EnsureCoreWebView2Async();
            if (web.CoreWebView2 == null)
            {
                string version;
                try { version = CoreWebView2Environment.GetAvailableBrowserVersionString(); }
                catch (Exception ex) { version = ex.Message; }
                ShowError("WebView2 no se creó.\nRuntime: " + version + "\nCausa: " + initError);
                return;
            }
            step = "configurar";
            var core = web.CoreWebView2;
            core.Settings.UserAgent = Regex.Replace(core.Settings.UserAgent, "; Xbox[^;)]*", "");
            core.Settings.IsStatusBarEnabled = false;
            core.NewWindowRequested += (s, e) => { e.Handled = true; s.Navigate(e.Uri); };
            await core.AddScriptToExecuteOnDocumentCreatedAsync(Theme);
            core.SetVirtualHostNameToFolderMapping("inicio.local", Package.Current.InstalledLocation.Path, CoreWebView2HostResourceAccessKind.Allow);
            web.Source = new Uri(Home);

            SetPointer(true);
            timer.Interval = TimeSpan.FromMilliseconds(100);
            timer.Tick += (s, e) =>
            {
                var pad = Gamepad.Gamepads.FirstOrDefault();
                if (pad == null) return;
                var b = pad.GetCurrentReading().Buttons;
                bool toggle = Pressed(b, GamepadButtons.View | GamepadButtons.Menu);
                bool home = Pressed(b, GamepadButtons.View | GamepadButtons.Y);
                if (toggle && !heldToggle) SetPointer(!pointer);
                if (home && !heldHome) { core.Navigate(Home); SetPointer(true); }
                heldToggle = toggle;
                heldHome = home;
            };
            timer.Start();
            }
            catch (Exception ex)
            {
                ShowError("Falló en: " + step + "\n\n" + ex);
            }
        }

        private static bool Pressed(GamepadButtons now, GamepadButtons combo)
        {
            return (now & combo) == combo;
        }

        private void SetPointer(bool on)
        {
            pointer = on;
            web.RequiresPointer = on ? RequiresPointer.WhenFocused : RequiresPointer.Never;
            web.Focus(FocusState.Programmatic);
        }
    }
}
