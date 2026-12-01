using Android.App;
using Android.OS;
using Android.Webkit;
using Android.Views;
using Android.Content.PM;

namespace JAHONGIR;

[Activity(Label = "JAHONGIR", MainLauncher = true, Exported = true,
    ScreenOrientation = ScreenOrientation.Portrait,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden)]
public sealed class MainActivity : Activity
{
    private WebView? _webView;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        Window?.SetFlags(WindowManagerFlags.Fullscreen, WindowManagerFlags.Fullscreen);
        _webView = new WebView(this);
        _webView.SetBackgroundColor(Android.Graphics.Color.Rgb(6, 21, 33));
        _webView.Settings.JavaScriptEnabled = true;
        _webView.Settings.DomStorageEnabled = true;
        _webView.Settings.AllowFileAccess = true;
        _webView.Settings.AllowContentAccess = true;
        _webView.Settings.BuiltInZoomControls = false;
        _webView.Settings.DisplayZoomControls = false;
        _webView.Settings.LoadWithOverviewMode = true;
        _webView.Settings.UseWideViewPort = true;
        _webView.SetWebViewClient(new WebViewClient());
        _webView.SetWebChromeClient(new WebChromeClient());
        SetContentView(_webView);
        _webView.LoadUrl("file:///android_asset/wwwroot/index.html");
    }

    public override void OnBackPressed()
    {
        if (_webView?.CanGoBack() == true) { _webView.GoBack(); return; }
        base.OnBackPressed();
    }

    protected override void OnPause() { _webView?.OnPause(); base.OnPause(); }
    protected override void OnResume() { base.OnResume(); _webView?.OnResume(); }
    protected override void OnDestroy() { _webView?.Destroy(); _webView = null; base.OnDestroy(); }
}