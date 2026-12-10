using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
#if IOS && DUO_DIAGNOSTICS
using Microsoft.Maui.LifecycleEvents;
#endif
using MKDemoApp.Helpers;
using MKDemoApp.Services;
using MKDemoApp.ViewModels;
using MKDemoApp.Views;

namespace MKDemoApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureMauiHandlers(handlers =>
            {
#if IOS
                // .NET 10 uses CarouselViewHandler2 on iOS by default. It scrolls an orthogonal
                // UICollectionView section, so ItemsView.Scrolled is never raised and the parallax
                // behavior gets no offsets. The legacy handler still reports scroll offsets.
                handlers.AddHandler<CarouselView, Microsoft.Maui.Controls.Handlers.Items.CarouselViewHandler>();
#endif
            })
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("mk_title.ttf", Constants.Fonts.MkTitle);
                fonts.AddFont("mk_4.ttf", Constants.Fonts.Mk4);
            })
            .ConfigureImageSources(sources =>
            {
#if IOS
                // The default iOS file image service decodes the file again on the main thread every time a
                // carousel card is rebound; this one serves preloaded, already decoded images.
                // Controls registers its services for the concrete FileImageSource type, which wins over the
                // IFileImageSource interface, so the override must use the same key.
                sources.AddService<FileImageSource>(services =>
                    new CachedFileImageSourceService(services.GetService<ILogger<FileImageSourceService>>()));
#endif
            });

#if IOS && DUO_DIAGNOSTICS
        // iPhone Duo diagnostics: interface vs device orientation on every scene geometry change.
        builder.ConfigureLifecycleEvents(events => events.AddiOS(ios => ios.WindowSceneDidUpdateCoordinateSpace(
            (windowScene, _, previousInterfaceOrientation, _) =>
                DuoDiagnostics.LogSceneGeometry(windowScene, previousInterfaceOrientation))));
#endif

        // Platform services (were Xamarin.Forms DependencyService)
        builder.Services.AddSingleton<IAudioPlayerService, AudioPlayerService>();

        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<CharactersCarouselViewModel>();
        builder.Services.AddTransient<CharactersCarouselPage>();

        return builder.Build();
    }
}
