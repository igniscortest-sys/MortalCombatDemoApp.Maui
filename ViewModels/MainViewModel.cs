using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MKDemoApp.Views;

namespace MKDemoApp.ViewModels;

public sealed partial class MainViewModel(IServiceProvider services) : ObservableObject
{
    // AsyncRelayCommand disallows concurrent executions by default (was allowsMultipleExecutions: false)
    [RelayCommand]
    private Task GoToCarouselAsync() =>
        Application.Current!.Windows[0].Page!.Navigation
            .PushAsync(services.GetRequiredService<CharactersCarouselPage>());
}
