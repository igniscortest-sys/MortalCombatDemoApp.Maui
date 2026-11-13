namespace MKDemoApp.Exceptions;

public sealed class AudioPlayerIsNotInitializedException(
    string message = "Player isn't initialized. Use IAudioPlayerService.Init(Stream audioStream)") : Exception(message);
