using Windows.Media.Control;

namespace M2MaxRemap.Services;

public sealed class MediaMonitorService : IDisposable
{
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private readonly System.Threading.Timer _timer;
    private volatile bool _isMediaPlaying;
    private volatile IReadOnlyList<string> _playingMediaTitles = Array.Empty<string>();

    public bool IsMediaPlaying => _isMediaPlaying;
    public IReadOnlyList<string> PlayingMediaTitles => _playingMediaTitles;

    public MediaMonitorService()
    {
        _timer = new System.Threading.Timer(_ => _ = RefreshAsync(), null, 0, 450);
    }

    private async Task RefreshAsync()
    {
        try
        {
            _manager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            var sessions = _manager.GetSessions();
            bool playing = false;
            var titles = new List<string>();

            foreach (var session in sessions)
            {
                var info = session.GetPlaybackInfo();
                var status = info?.PlaybackStatus;
                if (status is GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing
                           or GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused)
                {
                    playing = true;
                    try
                    {
                        var props = await session.TryGetMediaPropertiesAsync();
                        if (!string.IsNullOrWhiteSpace(props?.Title))
                            titles.Add(props.Title.Trim());
                    }
                    catch
                    {
                        // Ignore per-session metadata failure
                    }
                }
            }

            _playingMediaTitles = titles;
            _isMediaPlaying = playing;
        }
        catch
        {
            // Ignore transient WinRT errors
        }
    }

    public void Dispose()
    {
        _timer.Dispose();
        GC.SuppressFinalize(this);
    }
}
