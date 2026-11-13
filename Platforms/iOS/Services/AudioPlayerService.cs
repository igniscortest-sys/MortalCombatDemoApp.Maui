using AVFoundation;
using Foundation;
using MKDemoApp.Exceptions;

namespace MKDemoApp.Services;

/// <summary>
/// AVAudioPlayer based player, ported from MKDemoApp.iOS/Services/AudioPlayerService.cs.
/// </summary>
public sealed class AudioPlayerService : IAudioPlayerService
{
    private AVAudioPlayer? _player;
    private bool _isLooped;
    private bool _isDisposed;

    public event EventHandler? PlaybackEnded;

    public bool IsInitialized => _player is not null;

    public double AudioDuration => Player.Duration;

    public double CurrentSecond => Player.CurrentTime;

    public float Volume
    {
        get => Player.Volume;
        set
        {
            Player.Volume = Math.Clamp(value, 0f, 1f);
            Player.Pan = 0f;
        }
    }

    public bool IsPlaying => Player.Playing;

    public bool IsLooped
    {
        get => _isLooped;
        set
        {
            _isLooped = value;
            Player.NumberOfLoops = _isLooped ? -1 : 0;
        }
    }

    private AVAudioPlayer Player => _player ?? throw new AudioPlayerIsNotInitializedException();

    public void Init(Stream audioStream)
    {
        DeletePlayer();

        var data = NSData.FromStream(audioStream)
                   ?? throw new ArgumentException("Unable to read audio stream.", nameof(audioStream));

        _player = AVAudioPlayer.FromData(data)
                  ?? throw new InvalidOperationException("AVAudioPlayer could not decode the audio data.");

        _player.FinishedPlaying += OnPlaybackEnded;
        _player.PrepareToPlay();
    }

    public void Play()
    {
        if (Player.Playing)
        {
            Player.CurrentTime = 0d;
        }
        else
        {
            Player.Play();
        }
    }

    public void Pause() => Player.Pause();

    public void Stop()
    {
        Player.Stop();
        Seek();
    }

    public void Seek(double second = 0d) => Player.CurrentTime = second;

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        DeletePlayer();

        _isDisposed = true;
    }

    private void OnPlaybackEnded(object? sender, AVStatusEventArgs e) => PlaybackEnded?.Invoke(this, EventArgs.Empty);

    private void DeletePlayer()
    {
        if (_player is null)
        {
            return;
        }

        _player.Stop();
        _player.FinishedPlaying -= OnPlaybackEnded;
        _player.Dispose();
        _player = null;
    }
}
