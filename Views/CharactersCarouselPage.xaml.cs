using MKDemoApp.ViewModels;

namespace MKDemoApp.Views;

public partial class CharactersCarouselPage
{
    public CharactersCarouselPage(CharactersCarouselViewModel viewModel)
    {
        BindingContext = viewModel;

        InitializeComponent();
    }
}
