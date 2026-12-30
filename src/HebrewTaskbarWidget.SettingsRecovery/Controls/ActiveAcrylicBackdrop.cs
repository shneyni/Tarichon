using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace HebrewTaskbarWidget.Controls
{
    /// <summary>
    /// Acrylic שקוף מרגע הפתיחה. DesktopAcrylicBackdrop הרגיל מציג צבע גיבוי אטום כל עוד לחלון אין
    /// מיקוד קלט, והחלונית לא תמיד נפתחת עם מיקוד - ולכן השקיפות הופיעה רק אחרי לחיצה עליה.
    /// כשאפקטי השקיפות כבויים ב-Windows (או בחיסכון בסוללה) הרקע עדיין אטום.
    /// </summary>
    public sealed partial class ActiveAcrylicBackdrop : SystemBackdrop
    {
        // תצורה משלנו: בתצורת ברירת המחדל XAML מכבה את IsInputActive כשאין מיקוד
        private readonly SystemBackdropConfiguration _configuration = new() { IsInputActive = true };
        private DesktopAcrylicController? _controller;

        protected override void OnTargetConnected(ICompositionSupportsSystemBackdrop connectedTarget, XamlRoot xamlRoot)
        {
            base.OnTargetConnected(connectedTarget, xamlRoot);
            if (!DesktopAcrylicController.IsSupported())
            {
                return;
            }

            FollowSystem(connectedTarget, xamlRoot);
            _controller = new DesktopAcrylicController();
            _controller.SetSystemBackdropConfiguration(_configuration);
            _controller.AddSystemBackdropTarget(connectedTarget);
        }

        protected override void OnDefaultSystemBackdropConfigurationChanged(ICompositionSupportsSystemBackdrop target, XamlRoot xamlRoot)
        {
            // XAML עשוי להעביר null (למשל בזמן סגירה)
            if (target is null || xamlRoot is null)
            {
                return;
            }

            base.OnDefaultSystemBackdropConfigurationChanged(target, xamlRoot);
            FollowSystem(target, xamlRoot);
        }

        protected override void OnTargetDisconnected(ICompositionSupportsSystemBackdrop disconnectedTarget)
        {
            base.OnTargetDisconnected(disconnectedTarget);
            _controller?.Dispose();
            _controller = null;
        }

        // בהיר/כהה וניגודיות גבוהה כמו בתצורת ברירת המחדל
        private void FollowSystem(ICompositionSupportsSystemBackdrop target, XamlRoot xamlRoot)
        {
            if (GetDefaultSystemBackdropConfiguration(target, xamlRoot) is { } defaults)
            {
                _configuration.Theme = defaults.Theme;
                _configuration.IsHighContrast = defaults.IsHighContrast;
            }
        }
    }
}
