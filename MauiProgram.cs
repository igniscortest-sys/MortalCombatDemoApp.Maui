using CommunityToolkit.Maui;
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
            });

        // Platform services (were Xamarin.Forms DependencyService)
        builder.Services.AddSingleton<IAudioPlayerService, AudioPlayerService>();

        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<CharactersCarouselViewModel>();
        builder.Services.AddTransient<CharactersCarouselPage>();

        return builder.Build();
    }
}
