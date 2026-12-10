using MKDemoApp.Helpers;
using MKDemoApp.Services;
using MKDemoApp.Views;

namespace MKDemoApp;

public partial class App
{
    private readonly IAudioPlayerService _audioPlayerService;
    private readonly IServiceProvider _services;

    public App(IAudioPlayerService audioPlayerService, IServiceProvider services)
    {
        _audioPlayerService = audioPlayerService;
        _services = services;

        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new NavigationPage(_services.GetRequiredService<MainPage>()));

        // Replaces Application.OnStart / OnSleep / OnResume from Xamarin.Forms
        window.Created += async (_, _) =>
        {
#if IOS
            // Decode the carousel images in the background while the start page is shown.
            _ = CachedFileImageSourceService.PreloadAsync(Constants.Images.Carousel);
#endif
            await StartMusicAsync();
        };
        window.Resumed += (_, _) =>
        {
            if (_audioPlayerService.IsInitialized)
            {
                _audioPlayerService.Play();
            }
        };
        window.Stopped += (_, _) =>
        {
            if (_audioPlayerService.IsInitialized)
            {
                _audioPlayerService.Pause();
            }
        };

        return window;
    }

    private async Task StartMusicAsync()
    {
        try
        {
            await using var stream = await FileSystem.OpenAppPackageFileAsync(Constants.Audio.MkBackground);

            _audioPlayerService.Init(stream);
            _audioPlayerService.Volume = 0.75f;
            _audioPlayerService.IsLooped = true;
            _audioPlayerService.Play();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[MKDemoApp] Background music failed: {exception}");
        }
    }
}
