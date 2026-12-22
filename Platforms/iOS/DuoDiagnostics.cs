#if DUO_DIAGNOSTICS
// Temporary iPhone Duo diagnostics, compiled only with: dotnet build -p:DuoDiagnostics=true
using System.Runtime.Versioning;
using UIKit;

namespace MKDemoApp;

/// <summary>
/// Temporary diagnostics for the iPhone Duo: hinge posture, reserved regions (fold / system UI)
/// and the pan gesture of the carousel's UICollectionView. Output goes to stdout
/// (<c>xcrun simctl launch --console-pty</c>).
/// </summary>
internal static class DuoDiagnostics
{
    [SupportedOSPlatformGuard("ios27.1")]
    [SupportedOSPlatformGuard("maccatalyst27.1")]
    private static bool IsHingeApiAvailable =>
        OperatingSystem.IsIOSVersionAtLeast(27, 1) || OperatingSystem.IsMacCatalystVersionAtLeast(27, 1);

    public static void Attach(UICollectionView collectionView)
    {
        collectionView.PanGestureRecognizer.AddTarget(() =>
        {
            var pan = collectionView.PanGestureRecognizer;

            if (pan.State is UIGestureRecognizerState.Began or UIGestureRecognizerState.Ended
                or UIGestureRecognizerState.Cancelled or UIGestureRecognizerState.Failed)
            {
                Log($"Pan {pan.State} at={pan.LocationInView(collectionView)} translation={pan.TranslationInView(collectionView)} " +
                    $"offset={collectionView.ContentOffset.X:F0} scrollEnabled={collectionView.ScrollEnabled} " +
                    $"interaction={collectionView.UserInteractionEnabled}{DescribeRegions(collectionView)}");
            }
        });

        if (IsHingeApiAvailable)
        {
            AttachHingeInteraction(collectionView);
        }

        AttachFrameMonitor(collectionView);
    }

    /// <summary>Time spent in the parallax update per Scrolled event (reported with the frame statistics).</summary>
    public static readonly List<double> ParallaxMilliseconds = [];

    private static CoreAnimation.CADisplayLink? _frameMonitor;

    /// <summary>
    /// Frame pacing while the carousel is dragged or decelerating: one line per scroll gesture with the
    /// number of frames, the average frame rate, the longest frame and the frames that took longer than 25 ms.
    /// </summary>
    private static void AttachFrameMonitor(UIScrollView scrollView)
    {
        _frameMonitor?.Invalidate();

        var intervals = new List<double>();
        var last = 0d;
        CoreAnimation.CADisplayLink? link = null;

        link = CoreAnimation.CADisplayLink.Create(() =>
        {
            if (scrollView.Window is null)
            {
                return;
            }

            var now = link!.Timestamp;
            var isScrolling = scrollView.Dragging || scrollView.Decelerating || scrollView.Tracking;

            if (isScrolling && last > 0)
            {
                intervals.Add((now - last) * 1000);
            }
            else if (!isScrolling && intervals.Count > 0)
            {
                var total = intervals.Sum();
                var parallax = ParallaxMilliseconds.Count > 0
                    ? $" parallax avg={ParallaxMilliseconds.Average():F2}ms max={ParallaxMilliseconds.Max():F2}ms n={ParallaxMilliseconds.Count}"
                    : string.Empty;

                Log($"Scroll frames={intervals.Count} duration={total:F0}ms fps={intervals.Count / (total / 1000):F0} " +
                    $"maxFrame={intervals.Max():F0}ms slow(>25ms)={intervals.Count(i => i > 25)} " +
                    $"screenMaxFps={scrollView.Window.Screen.MaximumFramesPerSecond}{parallax}");

                intervals.Clear();
                ParallaxMilliseconds.Clear();
            }

            last = now;
        });

        link.AddToRunLoop(Foundation.NSRunLoop.Main, Foundation.NSRunLoopMode.Common);
        _frameMonitor = link;
    }

    public static string DescribeRegions(UIView view) =>
        IsHingeApiAvailable ? DescribeReservedRegions(view) : string.Empty;

    [SupportedOSPlatform("ios27.1")]
    [SupportedOSPlatform("maccatalyst27.1")]
    private static void AttachHingeInteraction(UICollectionView collectionView)
    {
        var hinge = new UIHingeInteraction((_, update) =>
        {
            Log($"Hinge status={update.Hinge?.Status} angle={update.Hinge?.Angle:F1}{DescribeReservedRegions(collectionView)}");
        });

        collectionView.AddInteraction(hinge);
    }

    [SupportedOSPlatform("ios27.1")]
    [SupportedOSPlatform("maccatalyst27.1")]
    private static string DescribeReservedRegions(UIView view)
    {
        var division = view.GetReservedRegions(UIViewReservedRegionKind.CreateDivision(),
            UIViewReservedRegionQueryOptions.IncludeInactive);
        var occlusion = view.GetReservedRegions(UIViewReservedRegionKind.CreateOcclusion(),
            UIViewReservedRegionQueryOptions.IncludeInactive);

        return $" division=[{string.Join("; ", division.Select(Describe))}] occlusion=[{string.Join("; ", occlusion.Select(Describe))}]";

        static string Describe(UIViewReservedRegion region) =>
            $"{region.Frame} active={region.Active} margins={region.Margins}";
    }

    public static void LogTouch(UITouch touch)
    {
        var window = touch.Window;
        var location = window is null ? "-" : Format(touch.LocationInView(window));

        Log($"Touch {touch.Phase} at={location} window={window?.GetType().Name ?? "null"} frame={window?.Frame} " +
            $"view={touch.View?.GetType().Name ?? "null"} | {DescribeOrientation(window?.WindowScene)}");
    }

    public static void LogSceneGeometry(UIWindowScene scene, UIInterfaceOrientation previousInterfaceOrientation) =>
        Log($"Scene geometry: interface {previousInterfaceOrientation} -> {DescribeOrientation(scene)}");

    public static string DescribeOrientation(UIWindowScene? scene) =>
        $"device={UIDevice.CurrentDevice.Orientation} interface={GetInterfaceOrientation(scene)} " +
        $"window={scene?.Windows.FirstOrDefault()?.Bounds.Size} windows={scene?.Windows.Length}";

    private static string GetInterfaceOrientation(UIWindowScene? scene)
    {
        if (scene is null)
        {
            return "none";
        }

        return OperatingSystem.IsIOSVersionAtLeast(16) || OperatingSystem.IsMacCatalystVersionAtLeast(16)
            ? scene.EffectiveGeometry.InterfaceOrientation.ToString()
            : "?";
    }

    private static string Format(CoreGraphics.CGPoint point) => $"{{{point.X:F0}, {point.Y:F0}}}";

    private static void Log(string message) => Console.WriteLine($"[MKDemoApp] {message}");
}
#endif
