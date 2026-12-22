using Foundation;

namespace MKDemoApp;

/// <summary>
/// Required since the iOS 27 SDK: apps without the UIScene lifecycle are terminated at launch.
/// The class name must match UISceneDelegateClassName in Info.plist.
/// MauiUISceneDelegate creates the MAUI window for the scene, so nothing else is needed here
/// as long as all lifecycle code lives in cross-platform Window events (see App.CreateWindow).
/// </summary>
[Register("SceneDelegate")]
public class SceneDelegate : MauiUISceneDelegate
{
}
