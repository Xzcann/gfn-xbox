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
        const string Arrow = @"if(window===top)document.addEventListener('DOMContentLoaded',()=>{
const N='http://www.w3.org/2000/svg',v=document.createElementNS(N,'svg'),a=document.createElementNS(N,'path');
v.setAttribute('viewBox','0 0 24 32');
v.style.cssText='position:fixed;left:0;top:0;width:28px;height:37px;pointer-events:none;z-index:2147483647;display:none';
a.setAttribute('d','M2 2V26L8 20.5L12.5 30L17.5 27.7L13 18.5H21Z');a.setAttribute('fill','#8e3fd1');a.setAttribute('stroke','#fff');a.setAttribute('stroke-width','2');
v.appendChild(a);document.documentElement.appendChild(v);
const st=document.createElement('style');st.textContent='*{cursor:none!important}';document.documentElement.appendChild(st);
let x=innerWidth/2,y=innerHeight/2,on=sessionStorage.cur!=='0',old=[],t;
const show=()=>{v.style.display='block';v.style.transform='translate('+(x-2)+'px,'+(y-2)+'px)';clearTimeout(t);t=setTimeout(()=>v.style.display='none',3000)};
addEventListener('pointermove',e=>{x=e.clientX;y=e.clientY;show()},true);
const tick=()=>{const g=[...navigator.getGamepads()].find(p=>p);let wait=250;
if(g){const b=g.buttons.map(k=>k.pressed),hit=i=>b[i]&&!old[i];
if(b[8]&&hit(9)){on=!on;sessionStorage.cur=on?'1':'0';if(on)show();else v.style.display='none'}
if(b[8]&&hit(3))location.href='https://inicio.local/home.html';
if(on){wait=16;const d=n=>Math.abs(g.axes[n])>0.15?g.axes[n]:0;
if(d(0)||d(1)){x=Math.max(0,Math.min(innerWidth-1,x+d(0)*14));y=Math.max(0,Math.min(innerHeight-1,y+d(1)*14));show()}
if(d(3))scrollBy(0,d(3)*20);
if(hit(0)){const el=document.elementFromPoint(x,y);if(el){el.focus();el.click()}}
if(hit(1))history.back()}
old=b}
setTimeout(tick,wait)};tick()})";
        private WebView2 web;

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
            await core.AddScriptToExecuteOnDocumentCreatedAsync(Arrow);
            core.SetVirtualHostNameToFolderMapping("inicio.local", Package.Current.InstalledLocation.Path, CoreWebView2HostResourceAccessKind.Allow);
            web.Source = new Uri(Home);

            web.Focus(FocusState.Programmatic);
            }
            catch (Exception ex)
            {
                ShowError("Falló en: " + step + "\n\n" + ex);
            }
        }
    }
}
