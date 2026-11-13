using MKDemoApp.Abstractions;

namespace MKDemoApp.Behaviors;

/// <summary>
/// Shifts the content of the two items that are visible while the carousel is being dragged.
/// Unlike the Xamarin.Forms version, the visible pair is derived from the scroll offset only
/// (CenterItemIndex / LastVisibleItemIndex are reported differently by the iOS CarouselView handlers).
/// </summary>
public class ParallaxCarouselViewBehavior : Behavior<CarouselView>
{
    public static readonly BindableProperty ParallaxOffsetProperty = BindableProperty.Create(
        nameof(ParallaxOffset),
        typeof(double),
        typeof(ParallaxCarouselViewBehavior),
        500d);

    public double ParallaxOffset
    {
        get => (double)GetValue(ParallaxOffsetProperty);
        set => SetValue(ParallaxOffsetProperty, value);
    }

    protected override void OnAttachedTo(CarouselView bindable)
    {
        base.OnAttachedTo(bindable);

        bindable.Scrolled += OnScrolled;
    }

    protected override void OnDetachingFrom(CarouselView bindable)
    {
        bindable.Scrolled -= OnScrolled;

        base.OnDetachingFrom(bindable);
    }

    private void OnScrolled(object? sender, ItemsViewScrolledEventArgs e)
    {
        if (sender is not CarouselView { ItemsSource: System.Collections.IList items } carouselView
            || carouselView.ItemsLayout is not LinearItemsLayout itemsLayout
            || items.Count == 0)
        {
            return;
        }

        var isHorizontal = itemsLayout.Orientation == ItemsLayoutOrientation.Horizontal;

        var pageSize = isHorizontal ? carouselView.Width : carouselView.Height;
        var scrollOffset = isHorizontal ? e.HorizontalOffset : e.VerticalOffset;

        if (pageSize <= 0)
        {
            return;
        }

        var page = Math.Clamp(scrollOffset / pageSize, 0, items.Count - 1);
        var currentIndex = (int)Math.Floor(page);
        var progress = page - currentIndex;

        for (var i = 0; i < items.Count; i++)
        {
            var translation = 0d;

            if (i == currentIndex)
            {
                translation = -progress * ParallaxOffset;
            }
            else if (i == currentIndex + 1)
            {
                translation = (1 - progress) * ParallaxOffset;
            }

            if (items[i] is BaseParallaxCarouselItem item
                && Math.Abs(item.ParallaxTranslation - translation) > double.Epsilon)
            {
                item.ParallaxTranslation = translation;
            }
        }
    }
}
