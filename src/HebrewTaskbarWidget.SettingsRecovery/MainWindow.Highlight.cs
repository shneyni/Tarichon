using HebrewTaskbarWidget.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Color = Windows.UI.Color;

namespace HebrewTaskbarWidget
{
    /// <summary>הדגשה בריחוף, בלחיצה וכשחלונית הזמנים פתוחה, כמו בכפתורי המגש של Windows 11.</summary>
    public sealed partial class MainWindow
    {
        private bool _pointerOver;
        private bool _pointerDown;

        private void HookHighlight()
        {
            WidgetBackground.PointerEntered += (_, _) => SetPointerState(over: true, down: false);
            WidgetBackground.PointerExited += (_, _) => SetPointerState(over: false, down: false);
            WidgetBackground.PointerPressed += (_, e) =>
                SetPointerState(over: true, down: e.GetCurrentPoint(WidgetBackground).Properties.IsLeftButtonPressed);
            WidgetBackground.PointerReleased += (_, _) => SetPointerState(_pointerOver, down: false);
            WidgetBackground.PointerCanceled += (_, _) => SetPointerState(over: false, down: false);
            WidgetBackground.PointerCaptureLost += (_, _) => SetPointerState(_pointerOver, down: false);
        }

        private void SetPointerState(bool over, bool down)
        {
            _pointerOver = over;
            _pointerDown = down;
            UpdateHighlight();
        }

        private void UpdateHighlight()
        {
            Color fill = Colors.Transparent;
            Color stroke = Colors.Transparent;
            if (_pointerOver || _pointerDown || IsZmanimPopupOpen)
            {
                // הגוונים של Windows 11: לבן שקוף, חזק יותר בשורת משימות בהירה, וחלש יותר בזמן לחיצה
                bool light = TaskbarThemeService.IsTaskbarLightTheme();
                byte alpha = light ? (_pointerDown ? (byte)0x4D : (byte)0x80) : (_pointerDown ? (byte)0x0A : (byte)0x0F);
                fill = ColorHelper.FromArgb(alpha, 255, 255, 255);
                stroke = light ? ColorHelper.FromArgb(0x0F, 0, 0, 0) : ColorHelper.FromArgb(0x12, 255, 255, 255);
            }

            HighlightLayer.Background = new SolidColorBrush(fill);
            HighlightLayer.BorderBrush = new SolidColorBrush(stroke);
            RootLayoutPanel.Opacity = _pointerDown ? 0.8 : 1;
        }
    }
}
