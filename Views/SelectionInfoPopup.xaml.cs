namespace MKDemoApp.Views;

public partial class SelectionInfoPopup
{
    public string CharacterName { get; }

    public SelectionInfoPopup(string characterName)
    {
        CharacterName = characterName;

        InitializeComponent();

        BindingContext = this;
    }

    private async void OnOkButtonClicked(object? sender, EventArgs e) => await CloseAsync();
}
