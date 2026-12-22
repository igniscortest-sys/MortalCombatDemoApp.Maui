#if IOS
using Microsoft.Maui.Controls.Handlers.Items;
using UIKit;
#endif

namespace MKDemoApp.Behaviors;

/// <summary>
/// Keeps a CarouselView usable when its window is resized at runtime
/// (iPhone Duo fold/unfold, rotation of the inner display, iPad multitasking).
/// <list type="bullet">
/// <item>The legacy iOS CarouselViewHandler keeps the cell constraints it got when the cells were bound,
/// so after a resize several "phone-sized" cards are visible at once and the position can jump.
/// On every real size change the native layout is constrained again, the cells are rebound
/// and the last position the user settled on is restored.</item>
/// <item>In wide landscape layouts (open Duo) one full-width card looks stretched, so the item width is limited and
/// the neighbours peek in from both sides. This layout requires space for a readable card, its margins, and
/// the requested neighbour previews.</item>
/// <item>Narrower landscape layouts (folded Duo turned sideways) show one card, like in portrait: the side margins
/// of the card (the <see cref="CardMarginResourceKey"/> resource) grow so the card keeps its portrait width
/// (<see cref="CompactCardWidth"/>) instead of stretching across the screen.</item>
/// <item>The collection view does not add automatic content insets on top of the item size (a guard: MAUI already
/// lays the page out inside the safe area, and UICollectionViewFlowLayout rejects items taller than the visible area).</item>
/// </list>
/// </summary>
public class CarouselViewResizeBehavior : Behavior<CarouselView>
{
    /// <summary>Minimum fraction of each neighbouring card visible in the wide layout.</summary>
    public static readonly BindableProperty NeighbourVisibleFractionProperty = BindableProperty.Create(
        nameof(NeighbourVisibleFraction), typeof(double), typeof(CarouselViewResizeBehavior), 0.5d,
        validateValue: (_, value) => value is double fraction && fraction > 0 && fraction <= 1);

    /// <summary>Item width in the wide layout, relative to the carousel height (cards stay portrait-shaped).</summary>
    public static readonly BindableProperty WideItemWidthRatioProperty = BindableProperty.Create(
        nameof(WideItemWidthRatio), typeof(double), typeof(CarouselViewResizeBehavior), 0.72d);

    /// <summary>Minimum readable card width in the wide layout and target width in single-card landscape.</summary>
    public static readonly BindableProperty CompactCardWidthProperty = BindableProperty.Create(
        nameof(CompactCardWidth), typeof(double), typeof(CarouselViewResizeBehavior), 282d);

    /// <summary>Key of the <see cref="Thickness"/> resource (on the CarouselView) used as the card margin in the
    /// item template via DynamicResource. Its XAML value is the regular margin.</summary>
    public const string CardMarginResourceKey = "CarouselCardMargin";

    public double NeighbourVisibleFraction
    {
        get => (double)GetValue(NeighbourVisibleFractionProperty);
        set => SetValue(NeighbourVisibleFractionProperty, value);
    }

    public double WideItemWidthRatio
    {
        get => (double)GetValue(WideItemWidthRatioProperty);
        set => SetValue(WideItemWidthRatioProperty, value);
    }

    public double CompactCardWidth
    {
        get => (double)GetValue(CompactCardWidthProperty);
        set => SetValue(CompactCardWidthProperty, value);
    }

    private CarouselView? _carouselView;
    private Thickness? _regularCardMargin;
    private Size _lastSize;
    private int _stablePosition;
    private bool _isRestoring;

    protected override void OnAttachedTo(CarouselView bindable)
    {
        base.OnAttachedTo(bindable);

        _carouselView = bindable;
        _stablePosition = bindable.Position;

        bindable.SizeChanged += OnSizeChanged;
        bindable.PositionChanged += OnPositionChanged;
        bindable.HandlerChanged += OnHandlerChanged;
    }

    protected override void OnDetachingFrom(CarouselView bindable)
    {
        bindable.SizeChanged -= OnSizeChanged;
        bindable.PositionChanged -= OnPositionChanged;
        bindable.HandlerChanged -= OnHandlerChanged;

        _carouselView = null;

        base.OnDetachingFrom(bindable);
    }

    private static void OnHandlerChanged(object? sender, EventArgs e)
    {
#if IOS
        if (sender is CarouselView carouselView && GetCollectionView(carouselView) is { } collectionView)
        {
            // MAUI already lays the page out inside the safe area; extra automatic insets would make the
            // item taller than the visible area ("the item height must be less than the height of the
            // UICollectionView minus ... the content insets") and break the flow layout.
            collectionView.ContentInsetAdjustmentBehavior = UIScrollViewContentInsetAdjustmentBehavior.Never;
#if DUO_DIAGNOSTICS
            DuoDiagnostics.Attach(collectionView);
#endif
        }
#endif
    }

    private void OnPositionChanged(object? sender, PositionChangedEventArgs e)
    {
        if (!_isRestoring)
        {
            _stablePosition = e.CurrentPosition;
        }
    }

    private void OnSizeChanged(object? sender, EventArgs e)
    {
        if (_carouselView is not { Width: > 0, Height: > 0 } carouselView)
        {
            return;
        }

        var size = new Size(carouselView.Width, carouselView.Height);
        var isFirstLayout = _lastSize == Size.Zero;
        var isSameSize = Math.Abs(size.Width - _lastSize.Width) < 1 && Math.Abs(size.Height - _lastSize.Height) < 1;

        _lastSize = size;

        if (isFirstLayout)
        {
            // The page may open directly in a wide layout (open Duo in landscape).
            UpdatePeekAreaInsets(carouselView, size);
            return;
        }

        // A fold/unfold or rotation raises several SizeChanged events in a row: refresh once, with the final size.
        if (isSameSize || _isRestoring)
        {
            return;
        }

        var position = _stablePosition;

        _isRestoring = true;

        // Let the platform view receive its new frame before re-measuring the items.
        carouselView.Dispatcher.Dispatch(() =>
        {
            var currentSize = new Size(carouselView.Width, carouselView.Height);

            UpdatePeekAreaInsets(carouselView, currentSize);
            RefreshPlatformLayout(carouselView, currentSize);

            carouselView.ScrollTo(position, position: ScrollToPosition.Center, animate: false);
            carouselView.Position = position;

            _stablePosition = position;
            _isRestoring = false;
        });
    }

    private void UpdatePeekAreaInsets(CarouselView carouselView, Size size)
    {
        _regularCardMargin ??= carouselView.Resources.TryGetValue(CardMarginResourceKey, out var value)
            && value is Thickness margin ? margin : null;

        var sideMargin = _regularCardMargin?.Left ?? 0;
        var itemSpacing = (carouselView.ItemsLayout as LinearItemsLayout)?.ItemSpacing ?? 0;
        var isLandscape = size.Width > size.Height;

        // Each gap includes the trailing margin, item spacing, and the next card's leading margin.
        var gap = 2 * sideMargin + itemSpacing;
        var visibleCardWidths = 1 + 2 * NeighbourVisibleFraction;
        var maxCardWidth = (size.Width - 2 * gap) / visibleCardWidths;
        var isWide = isLandscape && maxCardWidth >= CompactCardWidth;

        var minItemWidth = CompactCardWidth + 2 * sideMargin;
        var maxItemWidth = maxCardWidth + 2 * sideMargin;
        var itemWidth = isWide
            ? Math.Clamp(size.Height * WideItemWidthRatio, minItemWidth, maxItemWidth)
            : size.Width;
        var peekInsets = new Thickness((size.Width - itemWidth) / 2, 0);

        if (carouselView.PeekAreaInsets != peekInsets)
        {
            carouselView.PeekAreaInsets = peekInsets;
        }

        UpdateCardMargin(carouselView, itemWidth, isLandscape && !isWide);
    }

    /// <summary>Increase side margins in single-card landscape to keep the card at its target width.</summary>
    private void UpdateCardMargin(CarouselView carouselView, double itemWidth, bool isSingleCardLandscape)
    {
        if (_regularCardMargin is not { } regular)
        {
            return;
        }

        var side = isSingleCardLandscape
            ? Math.Max(Math.Floor((itemWidth - CompactCardWidth) / 2), regular.Left)
            : regular.Left;
        var margin = new Thickness(side, regular.Top, side, regular.Bottom);

        if (!carouselView.Resources.TryGetValue(CardMarginResourceKey, out var current) || current is not Thickness old || old != margin)
        {
            carouselView.Resources[CardMarginResourceKey] = margin;
        }
    }

    private static void RefreshPlatformLayout(CarouselView carouselView, Size size)
    {
#if IOS
        if (GetCollectionView(carouselView) is not { } collectionView
            || collectionView.CollectionViewLayout is not ItemsViewLayout layout)
        {
            return;
        }

        // CarouselViewLayout.ConstrainTo subtracts PeekAreaInsets itself.
        layout.ConstrainTo(new CoreGraphics.CGSize(size.Width, size.Height));
        layout.InvalidateLayout();

        // Visible cells keep the constraint they were bound with; rebinding re-measures the MAUI content.
        collectionView.ReloadData();
        collectionView.LayoutIfNeeded();
#endif
    }

#if IOS
    private static UICollectionView? GetCollectionView(CarouselView carouselView) =>
        carouselView.Handler?.PlatformView is UIView platformView ? FindCollectionView(platformView) : null;

    private static UICollectionView? FindCollectionView(UIView view)
    {
        if (view is UICollectionView collectionView)
        {
            return collectionView;
        }

        foreach (var subview in view.Subviews)
        {
            if (FindCollectionView(subview) is { } found)
            {
                return found;
            }
        }

        return null;
    }
#endif
}
