namespace MKDemoApp.Views;

public partial class CharactersCarouselCell
{
    private const uint FlipAnimationLength = 1000;

    /// <summary>
    /// Cards lower than this (folded Duo in landscape: ~282x174) get a smaller name: the name row is only ~50pt high
    /// there and sits next to the rounded corners of the card, which cut long names such as "ERRON BLACK".
    /// </summary>
    private const double CompactCardMaxHeight = 260;

    private const double RegularNameFontSize = 40;
    private const double CompactNameFontSize = 28;
    private const double RegularNameBannerHeight = 60;
    private const double CompactNameBannerHeight = 44;

    private bool _isDetailsVisible;
    private bool _isBusy;

    public CharactersCarouselCell()
    {
        InitializeComponent();
    }

#if DUO_DIAGNOSTICS
    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var size = base.MeasureOverride(widthConstraint, heightConstraint);
        Console.WriteLine($"[MKDemoApp] Cell measure {(BindingContext as Models.Character)?.Name} {stopwatch.Elapsed.TotalMilliseconds:F1}ms");
        return size;
    }

    protected override Size ArrangeOverride(Rect bounds)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var size = base.ArrangeOverride(bounds);
        Console.WriteLine($"[MKDemoApp] Cell arrange {(BindingContext as Models.Character)?.Name} {stopwatch.Elapsed.TotalMilliseconds:F1}ms");
        return size;
    }
#endif

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (height <= 0)
        {
            return;
        }

        var isCompact = height < CompactCardMaxHeight;
        var fontSize = isCompact ? CompactNameFontSize : RegularNameFontSize;
        var bannerHeight = isCompact ? CompactNameBannerHeight : RegularNameBannerHeight;

        // Only on a real change: both setters invalidate the layout.
        if (Math.Abs(NameLabel.FontSize - fontSize) > 0.1)
        {
            NameLabel.FontSize = fontSize;
        }

        if (Math.Abs(NameBanner.HeightRequest - bannerHeight) > 0.1)
        {
            NameBanner.HeightRequest = bannerHeight;
        }
    }

    protected override void OnBindingContextChanged()
    {
#if DUO_DIAGNOSTICS
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        base.OnBindingContextChanged();
        Console.WriteLine($"[MKDemoApp] Cell bind {(BindingContext as Models.Character)?.Name} {stopwatch.Elapsed.TotalMilliseconds:F1}ms");
#else
        base.OnBindingContextChanged();
#endif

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
