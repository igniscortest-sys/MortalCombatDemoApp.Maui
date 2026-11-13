namespace MKDemoApp.Views;

public partial class CharactersCarouselCell
{
    private const uint FlipAnimationLength = 1000;

    private bool _isDetailsVisible;
    private bool _isBusy;

    public CharactersCarouselCell()
    {
        InitializeComponent();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        // Cells are recycled by the CarouselView: always show the front side for a new item.
        this.AbortAnimation(nameof(FlipViewAsync));

        _isBusy = false;
        _isDetailsVisible = false;

        FrontOfCard.RotationY = 0;
        BackOfCard.RotationY = -270;
    }

    private async void OnTapped(object? sender, TappedEventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;

        await FlipViewAsync();

        _isBusy = false;
    }

    private async Task FlipViewAsync()
    {
        VisualElement visibleElement, hiddenElement;

        if (!_isDetailsVisible)
        {
            visibleElement = FrontOfCard;
            hiddenElement = BackOfCard;
        }
        else
        {
            visibleElement = BackOfCard;
            hiddenElement = FrontOfCard;
        }

        visibleElement.RotationY = 0;
        hiddenElement.RotationY = -90;

        var animation = new Animation
        {
            { 0, 0.5, new Animation(rotation => visibleElement.RotationY = rotation, 0, -90, Easing.Linear) },
            { 0.5, 1, new Animation(rotation => hiddenElement.RotationY = rotation, -270, -360, Easing.Linear) }
        };

        var completion = new TaskCompletionSource();

        animation.Commit(this, nameof(FlipViewAsync), 16, FlipAnimationLength,
            finished: (_, _) => completion.TrySetResult());

        await completion.Task;

        visibleElement.RotationY %= 360;
        hiddenElement.RotationY %= 360;

        _isDetailsVisible = !_isDetailsVisible;
    }
}
