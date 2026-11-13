# MKDemoApp.Maui

.NET MAUI port of the Xamarin.Forms `MKDemoApp` (Mortal Kombat character cards).
This is the **baseline** for the article: it builds and runs against **iOS SDK 26.5**
before the move to iOS SDK 27.1.

## Toolchain (baseline)

| Component | Version |
|---|---|
| .NET SDK | 10.0.102 (workload set 10.0.110) |
| `ios` workload | 26.5.10301 → `net10.0-ios` resolves to iOS SDK 26.5 |
| `maui` workload | 10.0.20 |
| Xcode | 26.6 (17F113) |
| Microsoft.Maui.Controls | 10.0.110 |
| CommunityToolkit.Maui | 15.0.1 (16.x also targets net10; 17.x needs net11 / iOS 27.2) |
| CommunityToolkit.Mvvm | 8.4.2 |

The built `Info.plist` reports `DTSDKName = iphonesimulator26.5`, `MinimumOSVersion = 15.0`.

> **Intentionally not adopted: the UIScene lifecycle.** There is no `SceneDelegate` and no
> `UIApplicationSceneManifest` in `Platforms/iOS/Info.plist`. That is fine on the 26.5 SDK, but an app
> built with the iOS 27 SDK shows the splash and exits with code 0
> ("UIScene life cycle is required for apps built with this SDK"). The article reproduces this crash
> first and then fixes it (`MauiUISceneDelegate` + scene manifest, MAUI ≥ 10.0.110).

## Next: iOS 27.1 / iPhone Duo

Requires macOS 26.6+, Xcode 27.1 (Duo simulator in Device Hub) and a .NET iOS workload built for
Xcode 27.1. Expected Duo hotspots in this app: portrait-only orientation lock, phone-sized fixed
margins (`50,90,50,110` card, `Margin="70"` logo, `ParallaxOffset="500"`), fixed-size path-clipped
buttons and popup, CarouselView item sizing when the window resizes on fold/unfold, and the hinge /
system rail (`UIViewReservedRegion`, MAUI Controls.Foldable gated on iOS 27.1+).

## Build & run

```bash
dotnet build -f net10.0-ios -p:RuntimeIdentifier=iossimulator-arm64
xcrun simctl install booted bin/Debug/net10.0-ios/iossimulator-arm64/MKDemoApp.Maui.app
xcrun simctl launch booted com.igniscor.mkdemoapp
```

or `dotnet build -t:Run -f net10.0-ios`. Android: `dotnet build -f net10.0-android`.

## Xamarin.Forms → MAUI mapping

| Xamarin.Forms project | MAUI project |
|---|---|
| 3 projects (shared + iOS + Android) | single project, `Platforms/iOS`, `Platforms/Android` |
| `DependencyService` + `[assembly: Dependency]` | DI in `MauiProgram` |
| PropertyChanged.Fody | CommunityToolkit.Mvvm `[ObservableProperty]` (partial properties) |
| XCT `AsyncCommand(allowsMultipleExecutions: false)` | `[RelayCommand]` → `AsyncRelayCommand` (no concurrent runs by default) |
| XCT `TouchEffect` | CommunityToolkit.Maui `TouchBehavior` |
| Rg.Plugins.Popup `PopupPage` | CommunityToolkit.Maui `Popup` + `ShowPopupAsync(..., PopupOptions)` |
| FFImageLoading `CachedImage` + `resource://` embedded images | `Image` + `MauiImage` |
| `[assembly: ExportFont]` embedded fonts | `MauiFont` + `ConfigureFonts` aliases |
| Embedded `mk_background.mp3` | `MauiAsset` + `FileSystem.OpenAppPackageFileAsync` |
| `Frame` | `Border` + `RoundRectangle` |
| custom `IStatusBarService` (KeyWindow hack) | `StatusBarBehavior` + `UIViewControllerBasedStatusBarAppearance=false` |
| `App.OnStart/OnSleep/OnResume` | `Window.Created/Stopped/Resumed` in `CreateWindow` |

The native audio players (`AVAudioPlayer` / `MediaPlayer`) are ported as-is to
`Platforms/*/Services/AudioPlayerService.cs`.

## Issues found while porting (worth a section in the article)

1. **`CarouselView.Scrolled` never fires on iOS with the default .NET 10 handler.**
   `CarouselViewHandler2` scrolls an orthogonal `UICollectionView` section, so the
   parallax behavior got no offsets at all (swiping still works). Fix: register the
   legacy handler on iOS in `MauiProgram`:
   `handlers.AddHandler<CarouselView, Microsoft.Maui.Controls.Handlers.Items.CarouselViewHandler>();`
2. **Behaviors do not inherit `BindingContext`.** `TouchBehavior.Command` stayed `null`
   (tap did nothing) until `BindingContext` was bound explicitly to the parent's.
3. **Resized JPEG keeps its extension.** With `BaseSize` set, Resizetizer emits
   `backboard_background.jpg` (+ `@2x/@3x`), not `.png`; referencing `.png` shows nothing.
4. **`WidthRequest` is honored with `Fill`.** XF ignored `WidthRequest="125"` on the nav bar
   grid; MAUI centers a 125pt grid. Removed.
5. **The original `AudioPlayerService.Init` threw on first call** (`DeletePlayer()` → `Stop()`
   on a null player). Fixed in the port.
6. Replacing the file behind `MauiIcon` is not picked up by an incremental build
   (the old icon stays in the bundle); `rm -rf bin obj` fixed it.
7. Pushing the carousel page takes ~2 s in Debug on the simulator (12 cells, large PNGs);
   check again in Release/AOT before blaming the SDK update.
