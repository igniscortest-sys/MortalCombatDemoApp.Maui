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

## Step 1 on the iOS 27 SDK: UIScene lifecycle (done)

Toolchain: macOS 27.2.1, Xcode 27.2 (27B52), `ios` workload 27.2.10000 (→ `DTSDKName = iphonesimulator27.2`),
`maui` workload 10.0.110, iPhone Duo simulator on the iOS 27.2 runtime.

1. **The workload now fails the deployment at build time** instead of letting the app crash:
   "The app's Info.plist does not contain a UIApplicationSceneManifest dictionary…".
   `<ValidateSceneManifest>false</ValidateSceneManifest>` only skips this check: the app then deploys
   and silently exits right after launch (the OS requirement is still enforced).
2. Fix: [Platforms/iOS/SceneDelegate.cs](Platforms/iOS/SceneDelegate.cs) (`MauiUISceneDelegate`,
   `[Register("SceneDelegate")]`) + `UIApplicationSceneManifest` in `Platforms/iOS/Info.plist`
   with `__MAUI_DEFAULT_SCENE_CONFIGURATION__` and `UISceneDelegateClassName = SceneDelegate`.
3. Nothing else had to move: `AppDelegate` has no custom callbacks, and background music is driven by the
   cross-platform `Window.Created/Resumed/Stopped` events, which keep working with scenes.
4. Simulator tooling: the Duo has two displays, so `xcrun simctl io <udid> screenshot` needs
   `--display=1` (outer, 1398x2034) or `--display=3` (inner, 2007x2853). Folding/unfolding is only
   available in Device Hub (no `simctl` command and no scripting hooks for the hinge posture);
   rotating the open device reproduces most of the resize bugs without it.

First look on the folded Duo (outer display): the app is full-screen, no compatibility box. The status bar
lives in a vertical rail on the **right**, so the safe area is on the right and there is **no top inset**:
the carousel nav bar sticks to the top edge and "CHARACTERS" overlaps the Back button.

## Step 2: stabilizing for iPhone Duo

Window sizes seen by the carousel (points): folded 382x586, open portrait 669x777, open landscape 867x577,
plus transient sizes during the animations (466x504 when unfolding, 951x495 / 585x777 while rotating).
The inner display rotated freely even while `UISupportedInterfaceOrientations` (iPhone) was portrait-only: the inner
display ignores that list, only the outer display honors it (see "The frozen UI in detail" below).

| Problem on the Duo | Cause | Fix |
|---|---|---|
| After unfolding, three narrow "phone" cards, position jumps 0 → 8 | Legacy iOS `CarouselViewHandler` keeps the item size / cell constraints of the first layout | [CarouselViewResizeBehavior](Behaviors/CarouselViewResizeBehavior.cs): on a real size change `ItemsViewLayout.ConstrainTo` + `InvalidateLayout` + `ReloadData`, then restore the last settled position; several `SizeChanged` in a row are coalesced |
| Card shows only background, name shifted | Parallax computed from the new width with the old scroll offset | Parallax recomputed after the resize; page = offset / real item width |
| UIKit: "the item height must be less than the height of the UICollectionView minus … the content insets" | Between the bounds change and our refresh the old item size is too big; extra automatic insets make it worse | `ContentInsetAdjustmentBehavior = Never` on the carousel's `UICollectionView` (MAUI already handles the safe area) |
| One full-width card looks stretched in open landscape | Phone layout | In landscape, subtract the two inter-card gaps from the measured viewport and check whether there is room for a minimum-width card and the configured fraction of each neighbour. Each gap includes both card margins and `ItemSpacing`. When they fit, `PeekAreaInsets` centres the selected card and reveals the neighbours |
| Nav bar glued to the top edge (folded, open landscape), Back at the very left edge | Status bar moved to a side rail → no top/left safe-area inset | Nav bar padding `16,13,16,5` |
| "CHARACTERS" overlaps Back / not centered | Label spanned both columns without room for the button | Label spans both columns with a symmetric `Margin="115,0"` |
| Folded (~382pt content): title truncated, Back too wide | 115pt button + 25pt title do not fit | `VisualStateManager` + `AdaptiveTrigger` (window < 560pt): Back `Scale=0.75` (AnchorX=0), title 20pt, margins/divider adjusted |
| Logo covers "TEST YOUR MIGHT" in landscape | `Margin="70"` sized for portrait | `Margin="70,120,70,110"` |
| Outer display stays portrait while the device is held landscape (the inner display rotates) | Portrait-only `UISupportedInterfaceOrientations` for iPhone: the outer display honors it, the inner display ignores it | All four orientations declared for iPhone in `Platforms/iOS/Info.plist` |
| Folded landscape (594x374 carousel): one card stretched across the screen | Single-card layout made for portrait | With the demo's margins (50pt per side), 282pt minimum card width, and two half-card previews, the wide layout needs 764pt. The folded viewport uses one card and increases its side margins through `{DynamicResource CarouselCardMargin}` to keep the card at approximately `CompactCardWidth` |
| Folded landscape: long names ("ERRON BLACK") run into the rounded corners of the card | The card is only ~174pt high, so the name row (~50pt) sits next to the 45–50pt corner radius | The card picks a smaller name (28 instead of 40pt) and band (44 instead of 60pt) when it is lower than 260pt (`CharactersCarouselCell.OnSizeAllocated`) |
| Folded, device turned upside down: the UI stays in the previous (landscape) orientation | iOS behaviour, not the app: like any Face ID iPhone, the outer display never rotates to `PortraitUpsideDown`, even though it is declared. Safari does the same (L → upside down: still L → L → portrait). The inner display does rotate to it | None |
| Carousel stutters while scrolling (~120 ms freeze on every swipe) | MAUI's iOS `FileImageSourceService` re-reads and re-decodes the image file on the main thread every time a card is rebound (see below) | [CachedFileImageSourceService](Platforms/iOS/CachedFileImageSourceService.cs): carousel images decoded once, in the background, and shared by all cards |
| **The whole UI stops responding** (carousel, Back, Select) after a rotation, sometimes only after the next fold/unfold | **Not the app**: the third-party simulator viewer used for testing stopped forwarding clicks; the simulated device received no input at all (see below) | None in the app; test with Simulator.app / Device Hub |

### Scrolling performance in detail

Measured on the iPhone Duo simulator (open, landscape, 3 cards visible) with the diagnostics build: a `CADisplayLink`
records the frame intervals while the carousel is dragged or decelerating and logs one line per swipe
(`Scroll frames=… fps=… maxFrame=… slow(>25ms)=…`). Four identical swipes each:

| Build | fps | Longest frame per swipe |
|---|---|---|
| Debug, before | 45–51 | 120–200 ms |
| Release, before | 48–52 | 117–120 ms |
| Release, image cache | 55–58 | 41 ms |
| Debug, image cache | 40–51 | 120–128 ms |

- **Not the parallax.** The parallax update costs 0.15–0.6 ms per frame. Binding, measuring and arranging a card take
  under 1.5 ms.
- **The images.** On iOS, MAUI's `FileImageSourceService` opens the file with `CGImageSource.FromUrl` every time an
  `Image` gets a source and keeps nothing; the pixels are decoded lazily on the main thread when the image is drawn.
  The carousel rebinds a card every time one scrolls into view, so every swipe decoded the character PNG
  (~1000x1000) and every new card the 1824x2736 background JPEG twice (front and back).
- **The fix.** `CachedFileImageSourceService` (a `FileImageSourceService` subclass) decodes the carousel images
  (`Constants.Images.Carousel`) on a background thread at startup (`UIImage.GetImageByPreparingForDisplay`, iOS 15+)
  and answers requests for them with the shared, already decoded image (no dispose callback). Cost: ~60 MB of decoded
  bitmaps kept in memory.
- **Registration gotcha.** `ConfigureImageSources(s => s.AddService<IFileImageSource, …>())` has no effect:
  MAUI Controls registers its services for the concrete `FileImageSource` type, which wins over the interface. The
  override has to use the same key: `s.AddService<FileImageSource>(sp => new CachedFileImageSourceService(…))`.
- **Debug is not representative.** Debug builds for iOS run all managed code in the interpreter
  (`UseInterpreter=True`, `MtouchInterpreter=all`, needed for Hot Reload), which adds ~80 ms per swipe in MAUI's own
  code even with the cache. `-p:UseInterpreter=false` is not an option for Debug: the runtime XAML inflater then fails
  (`No parameterless constructor defined for type 'CommunityToolkit.Maui.Behaviors.TouchBehavior'`). Judge
  performance in Release; the remaining 41 ms frames in Release still need checking on a real device.

### The "frozen UI" in detail

What the user saw (iPhone Duo simulator clicked with the mouse in a simulator viewer, see step 4): in the default
position the app always works, folded or open. After rotating the device the carousel, Back and Select stop
reacting, either right away or after the next fold/unfold, until the device is rotated again.

How it was narrowed down. The diagnostics stay in the project but are compiled only on request
(`DUO_DIAGNOSTICS`, output goes to stdout):

```bash
dotnet build -f net10.0-ios -p:RuntimeIdentifier=iossimulator-arm64 -p:DuoDiagnostics=true
xcrun simctl launch --console-pty booted com.igniscor.mkdemoapp
```

1. [Platforms/iOS/DuoDiagnostics.cs](Platforms/iOS/DuoDiagnostics.cs) logs the pan gesture of the carousel's
   `UICollectionView`, the hinge (`UIHingeInteraction`) and the reserved regions. During the freeze there was **no**
   `Pan Began` at all, and insets stayed 0, so it was not a carousel/layout problem.
2. [Platforms/iOS/DiagnosticApplication.cs](Platforms/iOS/DiagnosticApplication.cs) (a `UIApplication` subclass,
   registered in `Program.cs`) logs every touch in `SendEvent`, before UIKit dispatches it to a window.
   During the freeze it logged **nothing**.
3. One level lower, `backboardd` (the iOS process that owns touch input) logs every contact and where it went:

   ```bash
   xcrun simctl spawn <udid> log show --last 10m --style compact \
     --predicate 'process == "backboardd" AND category == "TouchEvents"'
   ```

   `contact 1 presence: touching` lines and `touchstats … destinations: { MKDemoApp.Maui.<pid> … }` blocks matched
   the app's own touch log one to one, and during each freeze window backboardd logged **no contacts and no input
   events at all**. The clicks never reached the simulated iPhone.
4. Which Mac process sends the clicks: the viewer asks the device for display info before every click, and
   `dtdeviceinfod` logs the caller (`com.apple.coredevice.feature.getdisplayinfo.peer[<pid>]`). All clicks in the
   frozen sessions came from a third-party simulator viewer (`claude-ios-sim`, the Claude desktop app's iOS simulator
   panel), not from Simulator.app or Device Hub, and during each freeze it sent **no** requests at all: the viewer
   stopped forwarding mouse input after rotate + fold/unfold. Settings, driven through Device Hub, kept working.
   Touches injected directly into the simulator kept working in every posture and orientation.
5. `WindowSceneDidUpdateCoordinateSpace` (MAUI lifecycle event) logs interface vs device orientation. It first
   pointed at the portrait-only declaration (freezes started while `device=Landscape…` / `interface=Portrait`), but
   the freeze also happened after all orientations were allowed and both matched, so that was a coincidence.

Why the outer display stayed portrait: Apple's iPhone Duo guidance says the interface orientation on the outer
display "behaves like any other iPhone" (it honors `UISupportedInterfaceOrientations`), while the inner display
"doesn't honor your supported interface orientations". A portrait-only app therefore rotates on the inner display
but not on the outer one. Declaring all orientations makes both displays follow the device (Apple also suggests
supporting landscape on the Duo); this is a layout decision, not the freeze fix.

Not the cause, but logged on the way:

- `UIHinge.Angle` is in radians (0 = closed, ≈ π = flat). Below ≈ 1.0–1.5 rad the status turns `Closed` and the
  scene moves to the outer display.
- The fold is a 40pt division region: a vertical band in the middle in open landscape (exactly under the centered
  card), a horizontal band across the middle in open portrait. It is `active=False` while the hinge moves or lies
  flat and turns `active=True` once the device rests half-open. Swipes on, above and below an active fold work.
- Swipes that "did nothing" while the UI was responsive were short or slow drags, which `MandatorySingle` snaps
  back by design.
- The iOS 27.1 hinge APIs need `[SupportedOSPlatform("ios27.1")]` / `OperatingSystem.IsIOSVersionAtLeast(27, 1)`
  guards (CA1416) because the app still targets iOS 15+.

Also found: `StatusBarBehavior` (CommunityToolkit) with `UIViewControllerBasedStatusBarAppearance=false` ends up in
`-[UIApplication setStatusBarStyle:animated:]`, which UIKit reports as "deprecated and is a no-op on 27.0 and later".

Remaining ideas: `UIViewReservedRegion` (iOS 27.1) to keep the cards away from the fold; MAUI Controls.Foldable
(gated on iOS 27.1+ target platform).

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
   (the old icon stays in the bundle); `rm -rf bin obj` fixed it. The same happened to a change of
   `UISupportedInterfaceOrientations` in `Platforms/iOS/Info.plist`: check the built `.app/Info.plist`.
7. Pushing the carousel page takes ~2 s in Debug on the simulator (12 cells, large PNGs). Debug runs all managed
   code in the interpreter; measure in Release. Scroll stutter was the image decoding, see
   "Scrolling performance in detail".
8. Switching between Debug builds with different `UseInterpreter` values without a clean leaves a broken app:
   `Failed to load AOT module 'System.Private.CoreLib' while running in aot-only mode: doesn't match assembly`.
   `rm -rf bin/Debug obj/Debug` fixed it.
