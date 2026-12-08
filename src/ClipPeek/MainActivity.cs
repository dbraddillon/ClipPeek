using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Provider;
using Android.Views;
using Android.Webkit;

namespace ClipPeek;

[Activity(Label = "@string/app_name", MainLauncher = true, Exported = true,
    Theme = "@android:style/Theme.DeviceDefault.NoActionBar",
    LaunchMode = LaunchMode.SingleTask, // one player at a time, so two clips never play over each other
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize)]
[IntentFilter([Intent.ActionView],
    Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable],
    DataSchemes = ["https", "http"],
    DataHosts = ["tiktok.com", "www.tiktok.com", "m.tiktok.com", "vm.tiktok.com", "vt.tiktok.com"])]
public class MainActivity : Activity
{
    private const string PageOrigin = "https://app.clippeek/";

    // TikTok shows a "Watch this video on TikTok" page when the player URL is opened directly,
    // so it is framed in a page of our own. The player autoplays muted: unmute once, when playback
    // first starts, using its message API; muting by hand afterwards sticks.
    private const string PlayerPage = """
        <!doctype html>
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <meta name="referrer" content="strict-origin-when-cross-origin">
        <style>html,body{margin:0;height:100%;background:#000}iframe{display:block;width:100%;height:100%;border:0}</style>
        <iframe id="player" allow="autoplay; encrypted-media"
          src="https://www.tiktok.com/player/v1/VIDEO_ID?autoplay=1&loop=1&rel=0&fullscreen_button=0"></iframe>
        <script>
          let unmuted = false;
          addEventListener('message', e => {
            const player = document.getElementById('player').contentWindow;
            if (unmuted || e.source !== player || e.data?.type !== 'onStateChange' || e.data.value !== 1) return;
            unmuted = true;
            player.postMessage({ type: 'unMute', 'x-tiktok-player': true }, 'https://www.tiktok.com');
          });
        </script>
        """;

    private WebView? _web;

    protected override async void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        if (Intent?.DataString is not { } link)
        {
            ShowSetup();
            return;
        }

        ShowMessage("Loading...");
        try
        {
            var uri = new Uri(link);
            // Off the UI thread: closing the response does socket I/O, which Android forbids there.
            var id = await Task.Run(() => TikTokLink.ResolveIdAsync(uri));
            if (IsDestroyed) return;
            if (id is null) ShowMessage("No video found at this link.");
            else Play(id);
        }
        catch (Exception ex)
        {
            Android.Util.Log.Warn("ClipPeek", ex.ToString());
            if (!IsDestroyed) ShowMessage("Couldn't load the link. Check the connection and try again.");
        }
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        // Reopening from the launcher or the notification keeps the current clip.
        if (intent?.DataString is null) return;
        Intent = intent;
        Recreate();
    }

    private void Play(string id)
    {
        _web = new BackgroundWebView(this);
        _web.SetBackgroundColor(Color.Black);
        _web.Settings.JavaScriptEnabled = true;
        _web.Settings.DomStorageEnabled = true;
        _web.Settings.MediaPlaybackRequiresUserGesture = false;
        _web.SetWebViewClient(new PlayerClient());
        // The player is a third-party frame inside our page; its cookies are wiped in OnDestroy.
        CookieManager.Instance?.SetAcceptThirdPartyCookies(_web, true);
        SetContent(_web);
        _web.LoadDataWithBaseURL(PageOrigin, PlayerPage.Replace("VIDEO_ID", id), "text/html", "utf-8", null);

        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return;
        try
        {
            StartForegroundService(new Intent(this, typeof(PlaybackService)));
        }
        catch (Java.Lang.IllegalStateException ex)
        {
            // Android refuses this if the app was left while still loading.
            Android.Util.Log.Warn("ClipPeek", ex.ToString());
        }
    }

    private void ShowMessage(string message)
    {
        var text = new TextView(this) { Text = message, TextSize = 18, Gravity = GravityFlags.Center };
        text.SetTextColor(Color.White);
        text.SetPadding(48, 48, 48, 48);
        SetContent(text);
    }

    private void ShowSetup()
    {
        var layout = new LinearLayout(this) { Orientation = Orientation.Vertical };
        layout.SetGravity(GravityFlags.Center);
        layout.SetPadding(48, 48, 48, 48);

        var text = new TextView(this)
        {
            Text = "One-time setup: tap the button, then Open by default > Add link, and tick every TikTok address.\n\n" +
                   "After that, TikTok links open here.",
            TextSize = 18
        };
        text.SetTextColor(Color.White);

        var button = new Button(this) { Text = "Open app settings" };
        button.Click += (_, _) => StartActivity(new Intent(Settings.ActionApplicationDetailsSettings,
            Android.Net.Uri.FromParts("package", PackageName, null)));

        layout.AddView(text);
        layout.AddView(button);
        SetContent(layout);
    }

    // Android 15+ draws edge to edge; FitsSystemWindows keeps content out from under the system bars.
    private void SetContent(View view)
    {
        var frame = new FrameLayout(this);
        frame.SetFitsSystemWindows(true);
        frame.SetBackgroundColor(Color.Black);
        frame.AddView(view);
        SetContentView(frame);
    }

    protected override void OnDestroy()
    {
        if (_web is not null)
        {
            StopService(new Intent(this, typeof(PlaybackService)));
            // Nothing carries over to the next video.
            CookieManager.Instance?.RemoveAllCookies(null);
            WebStorage.Instance?.DeleteAllData();
            _web.ClearCache(true);
            (_web.Parent as ViewGroup)?.RemoveView(_web);
            _web.Destroy();
            _web = null;
        }
        base.OnDestroy();
    }

    /// <summary>Tells the page it is still visible after the app is left, so playback continues.</summary>
    private sealed class BackgroundWebView(Context context) : WebView(context)
    {
        protected override void OnWindowVisibilityChanged(ViewStates visibility) =>
            base.OnWindowVisibilityChanged(ViewStates.Visible);
    }

    private sealed class PlayerClient : WebViewClient
    {
        // Blocks every navigation except the player frame itself: no feed, no "open in app".
        public override bool ShouldOverrideUrlLoading(WebView? view, IWebResourceRequest? request) =>
            request is null || request.IsForMainFrame ||
            request.Url?.ToString()?.StartsWith("https://www.tiktok.com/player/v1/") != true;
    }
}
