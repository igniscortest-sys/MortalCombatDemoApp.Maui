using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MKDemoApp.Helpers;
using MKDemoApp.Models;
using MKDemoApp.Views;
using System.Collections.ObjectModel;

namespace MKDemoApp.ViewModels;

public sealed partial class CharactersCarouselViewModel : ObservableObject
{
    public ObservableCollection<Character> Characters { get; } =
    [
        new(Constants.Texts.Scorpion, Constants.Texts.ScorpionInfo, Constants.Images.Scorpion),
        new(Constants.Texts.SubZero, Constants.Texts.SubZeroInfo, Constants.Images.SubZero),
        new(Constants.Texts.JohnnyCage, Constants.Texts.JohnnyCageInfo, Constants.Images.JohnnyCage),
        new(Constants.Texts.ErronBlack, Constants.Texts.ErronBlackInfo, Constants.Images.ErronBlack),
        new(Constants.Texts.Raiden, Constants.Texts.RaidenInfo, Constants.Images.Raiden),
        new(Constants.Texts.QuanChi, Constants.Texts.QuanChiInfo, Constants.Images.QuanChi),
        new(Constants.Texts.LiuKang, Constants.Texts.LiuKangInfo, Constants.Images.LiuKang),
        new(Constants.Texts.KungLao, Constants.Texts.KungLaoInfo, Constants.Images.KungLao),
        new(Constants.Texts.Kitana, Constants.Texts.KitanaInfo, Constants.Images.Kitana),
        new(Constants.Texts.Kenshi, Constants.Texts.KenshiInfo, Constants.Images.Kenshi),
        new(Constants.Texts.Kano, Constants.Texts.KanoInfo, Constants.Images.Kano),
        new(Constants.Texts.Ermak, Constants.Texts.ErmakInfo, Constants.Images.Ermak)
    ];

    [ObservableProperty]
    public partial Character? CurrentCharacter { get; set; }

    private static INavigation Navigation => Application.Current!.Windows[0].Page!.Navigation;

    [RelayCommand]
    private Task GoBackAsync() => Navigation.PopAsync();

    [RelayCommand]
    private async Task SelectCharacterAsync()
    {
        if (CurrentCharacter is null)
        {
            return;
        }

        // Rg.Plugins.Popup -> CommunityToolkit.Maui Popup
        await Navigation.ShowPopupAsync(new SelectionInfoPopup(CurrentCharacter.Name), new PopupOptions
        {
            Shape = null,
            Shadow = null,
            PageOverlayColor = Colors.Black.WithAlpha(0.6f)
        });
    }
}
