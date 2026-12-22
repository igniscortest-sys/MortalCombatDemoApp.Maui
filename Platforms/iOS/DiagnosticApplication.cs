#if DUO_DIAGNOSTICS
// Temporary iPhone Duo diagnostics, compiled only with: dotnet build -p:DuoDiagnostics=true
using Foundation;
using ObjCRuntime;
using UIKit;

namespace MKDemoApp;

/// <summary>
/// Temporary diagnostics for the iPhone Duo: logs every touch the process receives, before UIKit
/// dispatches it to a window/view. If nothing is logged while the UI does not respond, the touches
/// never reach the app.
/// </summary>
[Register("DiagnosticApplication")]
public sealed class DiagnosticApplication : UIApplication
{
    private DiagnosticApplication(NativeHandle handle) : base(handle)
    {
    }

    public override void SendEvent(UIEvent uievent)
    {
        if (uievent.Type == UIEventType.Touches && uievent.AllTouches is { } touches)
        {
            foreach (var touch in touches.ToArray<UITouch>())
            {
                if (touch.Phase is UITouchPhase.Began or UITouchPhase.Ended or UITouchPhase.Cancelled)
                {
                    DuoDiagnostics.LogTouch(touch);
                }
            }
        }

        base.SendEvent(uievent);
    }
}
#endif
