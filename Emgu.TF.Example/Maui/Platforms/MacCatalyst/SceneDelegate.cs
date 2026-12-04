using Foundation;

namespace Maui;

// Named by UISceneDelegateClassName in Info.plist: apps built with the iOS/Mac Catalyst 27.0 SDK or later must
// adopt the UIScene life cycle or they crash at launch on iOS/macOS 27.0+. Use MAUI's scene delegate for MAUI's
// default scene configuration.
[Register("SceneDelegate")]
public class SceneDelegate : MauiUISceneDelegate
{
}
