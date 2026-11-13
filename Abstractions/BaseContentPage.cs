using CommunityToolkit.Maui.Behaviors;
using CommunityToolkit.Maui.Core;

namespace MKDemoApp.Abstractions;

public abstract class BaseContentPage : ContentPage
{
    protected BaseContentPage()
    {
        // Replaces the custom IStatusBarService from the Xamarin.Forms version.
        // The project targets iOS and Android only; the analyzer still reports Mac Catalyst reachability.
#pragma warning disable CA1416
        Behaviors.Add(new StatusBarBehavior
        {
            StatusBarColor = Color.FromArgb("#1C1414"),
            StatusBarStyle = StatusBarStyle.LightContent
        });
#pragma warning restore CA1416
    }
}
