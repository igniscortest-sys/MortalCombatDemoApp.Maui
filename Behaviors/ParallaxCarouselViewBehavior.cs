using MKDemoApp.Abstractions;

namespace MKDemoApp.Behaviors;

/// <summary>
/// Shifts the content of the carousel items relative to their cards while the carousel is scrolled.
/// Every item is translated by its distance from the current scroll position:
/// <c>translation = (index - page) * offset</c>. For the two items visible in the single-card layout this is
/// exactly the formula of the Xamarin.Forms version (current: -progress * offset, next: (1 - progress) * offset).
/// Unlike the Xamarin.Forms version the page is derived from the scroll offset and the real item width
/// (carousel width minus PeekAreaInsets): CenterItemIndex / LastVisibleItemIndex are reported differently
/// by the iOS CarouselView handlers and are meaningless while the window is being resized.
/// </summary>
public class ParallaxCarouselViewBehavior : Behavior<CarouselView>
{
    /// <summary>Translation of a neighbour card when one card fills the carousel.</summary>
    public static readonly BindableProperty ParallaxOffsetProperty = BindableProperty.Create(
        nameof(ParallaxOffset),
        typeof(double),
        typeof(ParallaxCarouselViewBehavior),
        500d);

    /// <summary>Translation of a neighbour card when neighbours peek in (wide layout): must stay small enough
    /// for the peeking cards to keep their image visible.</summary>
    public static readonly BindableProperty PeekParallaxOffsetProperty = BindableProperty.Create(
        nameof(PeekParallaxOffset),
        typeof(double),
        typeof(ParallaxCarouselViewBehavior),
        60d);

    public double ParallaxOffset
    {
        get => (double)GetValue(ParallaxOffsetProperty);
        set => SetValue(ParallaxOffsetProperty, value);
    }

    public double PeekParallaxOffset
    {
        get => (double)GetValue(PeekParallaxOffsetProperty);
        set => SetValue(PeekParallaxOffsetProperty, value);
    }

    protected override void OnAttachedTo(CarouselView bindable)
    {
        base.OnAttachedTo(bindable);

        bindable.Scrolled += OnScrolled;
        bindable.SizeChanged += OnSizeChanged;
    }

    protected override void OnDetachingFrom(CarouselView bindable)
    {
        bindable.Scrolled -= OnScrolled;
        bindable.SizeChanged -= OnSizeChanged;

        base.OnDetachingFrom(bindable);
    }

    /// <summary>
    /// While the window is being resized (fold/unfold, rotation) the scroll offset still belongs
    /// to the old page size, so the translations computed from it are garbage. Reset them once
    /// the new layout has been applied; the next Scrolled event recomputes them.
    /// </summary>
    private void OnSizeChanged(object? sender, EventArgs e)
    {
        if (sender is not CarouselView carouselView)
        {
            return;
        }

        carouselView.Dispatcher.Dispatch(() => Apply(carouselView, carouselView.Position));
    }

    private void OnScrolled(object? sender, ItemsViewScrolledEventArgs e)
    {
        if (sender is not CarouselView { ItemsLayout: LinearItemsLayout itemsLayout } carouselView)
        {
            return;
        }

        var isHorizontal = itemsLayout.Orientation == ItemsLayoutOrientation.Horizontal;
        var peek = carouselView.PeekAreaInsets;

        var pageSize = isHorizontal
            ? carouselView.Width - peek.Left - peek.Right + itemsLayout.ItemSpacing
            : carouselView.Height - peek.Top - peek.Bottom + itemsLayout.ItemSpacing;

        // The legacy iOS handler implements the peek area with section insets, so offset 0 is still item 0.
        var scrollOffset = isHorizontal ? e.HorizontalOffset : e.VerticalOffset;

        if (pageSize <= 0)
        {
            return;
        }

#if IOS && DUO_DIAGNOSTICS
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        Apply(carouselView, scrollOffset / pageSize);
        DuoDiagnostics.ParallaxMilliseconds.Add(stopwatch.Elapsed.TotalMilliseconds);
#else
        Apply(carouselView, scrollOffset / pageSize);
#endif
    }

    private void Apply(CarouselView carouselView, double page)
    {
        if (carouselView.ItemsSource is not System.Collections.IList { Count: > 0 } items)
        {
            return;
        }

        var isPeeking = carouselView.PeekAreaInsets.Left > 0 || carouselView.PeekAreaInsets.Top > 0;

        // Single card: the incoming image slides in from outside the card (original effect).
        // Peeking neighbours: lean their images towards the center so the visible part of a neighbour
        // card shows the character, not just the background.
        var offset = isPeeking ? -PeekParallaxOffset : ParallaxOffset;

        page = Math.Clamp(page, 0, items.Count - 1);

        for (var i = 0; i < items.Count; i++)
        {
            // Items further than two pages away are off screen; clamping keeps the values bounded.
            var translation = Math.Clamp(i - page, -2, 2) * offset;

            if (items[i] is BaseParallaxCarouselItem item
                && Math.Abs(item.ParallaxTranslation - translation) > 0.01)
            {
                item.ParallaxTranslation = translation;
            }
        }
    }
}
