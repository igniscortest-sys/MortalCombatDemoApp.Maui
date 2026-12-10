using UIKit;

namespace MKDemoApp;

public static class Program
{
#if DUO_DIAGNOSTICS
    // DiagnosticApplication logs every incoming touch (see DuoDiagnostics).
    private static void Main(string[] args) => UIApplication.Main(args, typeof(DiagnosticApplication), typeof(AppDelegate));
#else
    private static void Main(string[] args) => UIApplication.Main(args, null, typeof(AppDelegate));
#endif
}
