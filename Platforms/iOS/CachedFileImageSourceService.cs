using System.Collections.Concurrent;
using CoreGraphics;
using Foundation;
using ImageIO;
using Microsoft.Extensions.Logging;
using UIKit;

namespace MKDemoApp;

/// <summary>
/// File images (MauiImage) for the carousel, decoded once and off the main thread.
/// <para>
/// MAUI's <see cref="FileImageSourceService"/> on iOS opens the file with <c>CGImageSource.FromUrl</c> every time an
/// <c>Image</c> gets a source and does not cache the result; the pixels are decoded lazily, on the main thread, when
/// the image is first drawn. The carousel rebinds a card every time one scrolls into view, so every swipe decoded a
/// ~1000x1000 PNG (character) on the main thread, and every new card two 1824x2736 JPEGs (front and back background):
/// a ~120 ms hitch per swipe even in Release.
/// </para>
/// <para>
/// <see cref="PreloadAsync"/> decodes the listed images on a background thread (<c>UIImage.GetImageByPreparingForDisplay</c>)
/// and keeps them; requests for those files are then answered from the cache with the already decoded image.
/// Everything else falls back to the default service.
/// </para>
/// </summary>
public sealed class CachedFileImageSourceService(ILogger<FileImageSourceService>? logger = null) : FileImageSourceService(logger)
{
    private static readonly ConcurrentDictionary<string, UIImage> Cache = new();

    public override Task<IImageSourceServiceResult<UIImage>?> GetImageAsync(IImageSource imageSource, float scale = 1,
        CancellationToken cancellationToken = default)
    {
        if (imageSource is IFileImageSource { IsEmpty: false } fileImageSource
            && Cache.TryGetValue(fileImageSource.File, out var image))
        {
#if DUO_DIAGNOSTICS
            Console.WriteLine($"[MKDemoApp] Image cache hit {fileImageSource.File}");
#endif
            // No dispose callback: the cached image is shared by all cards.
            return Task.FromResult<IImageSourceServiceResult<UIImage>?>(new ImageSourceServiceResult(image));
        }

#if DUO_DIAGNOSTICS
        Console.WriteLine($"[MKDemoApp] Image cache miss {(imageSource as IFileImageSource)?.File}");
#endif
        return base.GetImageAsync(imageSource, scale, cancellationToken);
    }

    /// <summary>Loads and decodes the given app package images in the background. Call on the main thread.</summary>
    public static Task PreloadAsync(IEnumerable<string> files)
    {
        var screenScale = (int)UIScreen.MainScreen.Scale;
        var pending = files.Distinct().Where(file => !Cache.ContainsKey(file)).ToArray();

        return Task.Run(() => Parallel.ForEach(pending, file =>
        {
            if (Load(file, screenScale) is { } image)
            {
                Cache.TryAdd(file, image);
            }
        }));
    }

    /// <summary>Same file lookup as MAUI (name@3x.ext, name@2x.ext, name.ext), then a forced decode.</summary>
    private static UIImage? Load(string file, int screenScale)
    {
        var path = Path.Combine(NSBundle.MainBundle.BundlePath, file);
        var scale = 1;

        for (var candidateScale = Math.Min(screenScale, 3); candidateScale >= 2; candidateScale--)
        {
            var candidate = Path.Combine(Path.GetDirectoryName(path)!,
                $"{Path.GetFileNameWithoutExtension(path)}@{candidateScale}x{Path.GetExtension(path)}");

            if (File.Exists(candidate))
            {
                path = candidate;
                scale = candidateScale;
                break;
            }
        }

        if (!File.Exists(path))
        {
            return null;
        }

        using var source = CGImageSource.FromUrl(NSUrl.CreateFileUrl(path));
        using var cgImage = source?.CreateImage(0, new CGImageOptions());

        if (cgImage is null)
        {
            return null;
        }

        var image = UIImage.FromImage(cgImage, scale, UIImageOrientation.Up);

        // UIImage.imageByPreparingForDisplay (iOS 15+): a copy with the pixels already decoded, so drawing it later
        // on the main thread costs nothing.
        return image.GetImageByPreparingForDisplay() ?? image;
    }
}
