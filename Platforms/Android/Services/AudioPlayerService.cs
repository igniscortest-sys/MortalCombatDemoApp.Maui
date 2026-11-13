using Android.Media;
using MKDemoApp.Exceptions;
using Stream = System.IO.Stream;

namespace MKDemoApp.Services;

/// <summary>
/// MediaPlayer based player, ported from MKDemoApp.Android/Services/AudioPlayerService.cs.
/// MediaPlayer cannot play from a managed Stream, so the audio is cached to a file first.
/// </summary>
public sealed class AudioPlayerService : IAudioPlayerService
{
    private MediaPlayer? _player;
    private string? _cachedFilePath;
    private float _volume = 1f;
    private bool _isDisposed;

    public event EventHandler? PlaybackEnded;

    public bool IsInitialized => _player is not null;

    public double AudioDuration => Player.Duration / 1000d;

    public double CurrentSecond => Player.CurrentPosition / 1000d;

    public float Volume
    {
        get => _volume;
        set
        {
            _volume = Math.Clamp(value, 0f, 1f);
            Player.SetVolume(_volume, _volume);
        }
    }

    public bool IsPlaying => Player.IsPlaying;

    public bool IsLooped
    {
        get => Player.Looping;
        set => Player.Looping = value;
    }

    private MediaPlayer Player => _player ?? throw new AudioPlayerIsNotInitializedException();

    public void Init(Stream audioStream)
    {
        DeletePlayer();

        _cachedFilePath = Path.Combine(FileSystem.CacheDirectory, $"audio_{DateTime.Now.Ticks}.mp3");

        using (var fileStream = File.Create(_cachedFilePath))
        {
            audioStream.CopyTo(fileStream);
        }

        _player = new MediaPlayer();
        _player.Completion += OnPlaybackEnded;
        _player.SetDataSource(_cachedFilePath);
        _player.Prepare();
    }

    public void Play()
    {
        if (Player.IsPlaying)
        {
            Player.SeekTo(0);
            return;
        }

        Player.Start();
    }

    public void Pause()
    {
        if (Player.IsPlaying)
        {
            Player.Pause();
        }
    }

    public void Stop()
    {
        Pause();
        Seek();
    }

    public void Seek(double second = 0d) => Player.SeekTo((int)(second * 1000));

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        DeletePlayer();

        _isDisposed = true;
    }

    private void OnPlaybackEnded(object? sender, EventArgs e) => PlaybackEnded?.Invoke(this, EventArgs.Empty);

    private void DeletePlayer()
    {
        if (_player is not null)
        {
            _player.Completion -= OnPlaybackEnded;
            _player.Release();
            _player.Dispose();
            _player = null;
        }

        if (!string.IsNullOrWhiteSpace(_cachedFilePath))
        {
            try
            {
                File.Delete(_cachedFilePath);
            }
            catch (IOException)
            {
                // Best effort cleanup
            }

            _cachedFilePath = null;
        }
    }
}
