# MKDemoApp.Maui

A .NET MAUI port of the Xamarin.Forms Mortal Kombat character-card demo. The app uses a parallax carousel with flippable cards to show how a .NET MAUI interface can adapt as iPhone Duo folds, unfolds, and rotates.

The current version adopts the UIKit scene lifecycle and is configured for the iOS 27.2 toolchain. The original iOS 26.5 build is available in Git for a before-and-after comparison.

## Build and run

The iPhone Duo migration was tested with this setup.

| Component | Version |
|---|---|
| .NET SDK | 10.0.102 |
| Xcode | 27.2 (27B52) |
| .NET for iOS workload | 27.2.10000 |
| .NET MAUI workload and `Microsoft.Maui.Controls` | 10.0.110 |
| CommunityToolkit.Maui / CommunityToolkit.Mvvm | 15.0.1 / 8.4.2 |
| iPhone Duo simulator runtime | iOS 27.2 |

The project targets `net10.0-ios` and `net10.0-android`, with minimum OS versions of iOS 15.0 and Android API 23 in the project configuration. Use a .NET for iOS workload compatible with the selected Xcode version. [Project configuration](MKDemoApp.Maui.csproj)

From this directory, with the iPhone Duo simulator booted in Xcode's Device Hub, run:

```bash
dotnet build -f net10.0-ios -c Debug -r iossimulator-arm64
xcrun simctl install booted bin/Debug/net10.0-ios/iossimulator-arm64/MKDemoApp.Maui.app
xcrun simctl launch booted com.igniscor.mkdemoapp
```

These commands assume one booted simulator. If several are running, use the Duo's UDID from `xcrun simctl list devices booted` in place of `booted`. For scroll profiling, use `-c Release` and install the app from `bin/Release`.

To confirm the SDK used by the build, inspect its app bundle:

```bash
/usr/libexec/PlistBuddy -c 'Print :DTSDKName' \
  bin/Debug/net10.0-ios/iossimulator-arm64/MKDemoApp.Maui.app/Info.plist
```

The iOS 27.2 simulator build reports `iphonesimulator27.2`. To build the Android target with the Android workload installed, run `dotnet build -f net10.0-android`.

## UIKit scene lifecycle

The iOS 27 toolchain requires scene lifecycle adoption for launch on iOS 27. In the baseline, the .NET for iOS workload reported a missing `UIApplicationSceneManifest` before deployment. Setting `ValidateSceneManifest=false` skipped that build-time check. The installed baseline still exited after the splash screen when rebuilt with the new SDK. [Apple's UIKit scene migration guide](https://developer.apple.com/documentation/uikit/transitioning-to-the-uikit-scene-based-life-cycle)

The current app declares one application scene in `Info.plist`. The configuration name is `__MAUI_DEFAULT_SCENE_CONFIGURATION__`, and the delegate class is `SceneDelegate`. The delegate inherits from `MauiUISceneDelegate`, which connects UIKit's scene to the MAUI window. Audio starts from `Window.Created` and follows `Window.Resumed` and `Window.Stopped`. [Scene delegate](Platforms/iOS/SceneDelegate.cs) · [Scene manifest](Platforms/iOS/Info.plist) · [Window lifecycle](App.xaml.cs)

## Layout on iPhone Duo

The carousel measures its viewport. In landscape it reveals neighbouring cards when the viewport can fit the centre card, two gaps, and the requested portion of both neighbours. An item includes the card and its side margins. A gap between cards includes both adjacent margins and the carousel's `ItemSpacing`. [Carousel sizing behavior](Behaviors/CarouselViewResizeBehavior.cs)

```text
gap = 2 × sideMargin + itemSpacing
requiredViewportWidth = minimumCardWidth × (1 + 2 × neighbourVisibleFraction) + 2 × gap
```

With a minimum card width of **282 pt**, side margins of **50 pt**, zero item spacing, and half of each neighbour visible, the wide layout needs **764 pt**. These values come from the carousel's design settings. In wide mode, the behavior sizes the item in proportion to the viewport height and clamps it to the available range. It uses `PeekAreaInsets` to centre the current card and reveal neighbours.

| iPhone Duo configuration | Measured carousel viewport | Layout from the current sizing rule |
|---|---:|---|
| Folded, portrait | 382 × 586 pt | One card |
| Folded, landscape | 594 × 374 pt | One card with larger side margins |
| Unfolded, portrait | 669 × 777 pt | One card |
| Unfolded, landscape | 867 × 577 pt | Centred card with neighbouring previews |

When the viewport resizes, the behavior refreshes the native iOS collection view layout, reloads the cells, and restores the selected character without animation. The parallax calculation uses the resized item width and spacing. The demo registers the legacy iOS `CarouselViewHandler` because its parallax implementation uses the offsets from `CarouselView.Scrolled`. [Handler registration](MauiProgram.cs) · [Parallax behavior](Behaviors/ParallaxCarouselViewBehavior.cs)

### Header, status bar, and card details

On the Duo simulator, the status bar moved to the side on the outer display and on the inner display in landscape. The custom header uses `Padding="16,13,16,5"` for its own spacing inside the page's safe area. It also uses a compact visual state for narrow windows. On iOS 27.2, UIKit reports that the legacy `UIApplication.setStatusBarStyle(_:animated:)` call used by the configured CommunityToolkit `StatusBarBehavior` has no effect. The header spacing is handled by the layout. [Carousel page](Views/CharactersCarouselPage.xaml) · [Apple's Duo design guidelines](https://developer.apple.com/design/human-interface-guidelines/designing-for-iphone-duo)

The dragon artwork sits between the **Choose your fighter** heading and the **Select** button. Cards shorter than 260 pt use a 28 pt name and a 44 pt banner so long names such as **ERRON BLACK** clear the rounded corners. [Card layout](Views/CharactersCarouselCell.xaml.cs)

### Fold and rotation checks

In Device Hub, check the outer and inner displays in portrait and landscape, plus the two half-open postures. Select a character, fold or unfold, then swipe and tap **Select**. This exercises the layout refresh and selection restoration in the same session.

The current layout responds to viewport size. In the half-open book posture, the centre card can cross the fold. A hinge-aware layout would need to account for the system's reserved region. [Apple's iPhone Duo layout guide](https://developer.apple.com/iphone-duo/prepare/)

## Scrolling performance

On iOS, the app predecodes the bundled carousel artwork in the background when the window opens. A service registered for the concrete `FileImageSource` type shares the prepared images across carousel cells. The decoded cache used roughly 60 MB in the simulator. [Image source service](Platforms/iOS/CachedFileImageSourceService.cs) · [Preloaded assets](Helpers/Constants.Images.cs)

In four comparable swipes per build on the unfolded Duo simulator in landscape, a diagnostic build recorded these frame intervals:

| Release build | Measured frame rate | Longest frame per swipe |
|---|---:|---:|
| Before image caching | 48–52 fps | 117–120 ms |
| With predecoded images | 55–58 fps | 41 ms |

Use Release for performance comparisons. The Debug configuration used the managed interpreter and showed longer frame times. The numbers above are simulator measurements. The remaining spikes and memory cost need checking on a physical Duo.

## Optional diagnostics

Pass `DuoDiagnostics=true` to log touch delivery, pan gestures, scene geometry, hinge state, and scroll frame intervals. Install the diagnostic build before launching it with console output attached.

```bash
dotnet build -f net10.0-ios -c Release -r iossimulator-arm64 -p:DuoDiagnostics=true
xcrun simctl terminate booted com.igniscor.mkdemoapp 2>/dev/null || true
xcrun simctl install booted bin/Release/net10.0-ios/iossimulator-arm64/MKDemoApp.Maui.app
xcrun simctl launch --console-pty booted com.igniscor.mkdemoapp
```

During one test, mouse input stopped reaching the simulated device after a rotation and fold transition in a simulator viewer. The app's touch logs and the system's `backboardd` logs showed a gap in input. The same interaction worked in Xcode's Device Hub. [Duo diagnostics](Platforms/iOS/DuoDiagnostics.cs) · [Application touch logging](Platforms/iOS/DiagnosticApplication.cs)

## Reproduce the iOS 26.5 comparison

Commit `bdb0f3e` contains the original arm64 simulator app built with Xcode 26.6. Its bundle reports `DTSDKName=iphonesimulator26.5`. Extract the app and install it on the iOS 27.2 Duo simulator to reproduce the compatibility layout of the original build.

```bash
baseline_dir=$(mktemp -d)
baseline_app=bin/Debug/net10.0-ios/iossimulator-arm64/MKDemoApp.Maui.app

git archive bdb0f3e "$baseline_app" | tar -xf - -C "$baseline_dir"
xcrun simctl terminate booted com.igniscor.mkdemoapp 2>/dev/null || true
xcrun simctl install booted "$baseline_dir/$baseline_app"
xcrun simctl launch booted com.igniscor.mkdemoapp
```

Both versions use the same bundle ID, so installing one replaces the other on the simulator. For a side-by-side comparison, capture the same screen and posture with each build. Set the posture in Device Hub. On the simulator used for this case study, `--display=3` selected the inner display and `--display=1` selected the outer display.

```bash
xcrun simctl io booted screenshot --display=3 --mask=alpha open-landscape.png
```

## From Xamarin.Forms to MAUI

| Xamarin.Forms | .NET MAUI |
|---|---|
| Shared, iOS, and Android projects | One project with platform code under `Platforms/` |
| `DependencyService` | Dependency injection in `MauiProgram` |
| PropertyChanged.Fody and XCT async commands | CommunityToolkit.Mvvm observable properties and relay commands |
| XCT touch effects and popup library | CommunityToolkit.Maui touch behaviors and popups |
| Embedded images, fonts, and audio | `MauiImage`, `MauiFont`, and `MauiAsset` |
| `Frame` | `Border` with `RoundRectangle` |
| Application-level audio callbacks | MAUI window lifecycle events with platform audio services |
