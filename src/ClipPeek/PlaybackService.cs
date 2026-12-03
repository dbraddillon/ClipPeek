using Android.Content;
using Android.Content.PM;

namespace ClipPeek;

/// <summary>Does no work itself: its presence keeps Android from freezing the app while audio plays.</summary>
[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeMediaPlayback)]
public class PlaybackService : Service
{
    private const string Channel = "playback";

    public override Android.OS.IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            var manager = (NotificationManager)GetSystemService(NotificationService)!;
            manager.CreateNotificationChannel(new NotificationChannel(Channel, "Playback", NotificationImportance.Low));

            var open = PendingIntent.GetActivity(this, 0, new Intent(this, typeof(MainActivity)),
                PendingIntentFlags.Immutable);
            StartForeground(1, new Notification.Builder(this, Channel)
                .SetContentTitle("Playing")
                .SetSmallIcon(Android.Resource.Drawable.IcMediaPlay)
                .SetContentIntent(open)
                .Build());
        }
        return StartCommandResult.NotSticky;
    }

    // Swiping the app away from recents ends playback.
    public override void OnTaskRemoved(Intent? rootIntent) => StopSelf();
}
