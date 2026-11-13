using MKDemoApp.Abstractions;

namespace MKDemoApp.Models;

public sealed class Character(string name, string info, string image) : BaseParallaxCarouselItem
{
    public string Name { get; } = name;

    public string Info { get; } = info;

    public string Image { get; } = image;
}
