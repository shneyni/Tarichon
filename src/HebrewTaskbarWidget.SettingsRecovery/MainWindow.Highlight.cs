using System;
using HebrewTaskbarWidget.Interop;
using HebrewTaskbarWidget.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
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
            Brush stroke = new SolidColorBrush(Colors.Transparent);
            if (_pointerOver || _pointerDown || IsZmanimPopupOpen)
            {
                // הגוונים נמדדו מכפתורי המגש של Windows 11: לבן שקוף, חזק יותר בשורת משימות בהירה,
                // וחלש יותר בזמן לחיצה
                bool light = TaskbarThemeService.IsTaskbarLightTheme();
                byte alpha = light ? (_pointerDown ? (byte)0x4D : (byte)0x80) : (_pointerDown ? (byte)0x0A : (byte)0x0F);
                fill = ColorHelper.FromArgb(alpha, 255, 255, 255);
                stroke = HighlightStroke(light, _pointerDown);
                AlignHighlightToTaskbarButtons();
            }

            HighlightLayer.Background = new SolidColorBrush(fill);
            HighlightLayer.BorderBrush = stroke;
            RootLayoutPanel.Opacity = _pointerDown ? 0.8 : 1;
        }

        /// <summary>
        /// קו המתאר כמו ב-Windows: בשורה כהה הקצה העליון בהיר יותר, ובשורה בהירה הקצה התחתון
        /// כהה יותר. בזמן לחיצה הקו אחיד.
        /// </summary>
        private static LinearGradientBrush HighlightStroke(bool light, bool pressed)
        {
            Color sides = light ? ColorHelper.FromArgb(0x05, 0, 0, 0) : ColorHelper.FromArgb(0x0B, 255, 255, 255);
            Color edge = light ? ColorHelper.FromArgb(0x0F, 0, 0, 0) : ColorHelper.FromArgb(0x1B, 255, 255, 255);
            if (pressed)
            {
                edge = sides;
            }

            var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            brush.GradientStops.Add(new GradientStop { Color = edge, Offset = light ? 0.97 : 0.03 });
            brush.GradientStops.Add(new GradientStop { Color = sides, Offset = light ? 0.95 : 0.05 });
            return brush;
        }

        /// <summary>הגובה של כפתורי המגש: 4 יחידות מתחת לראש שורת המשימות ומעל תחתיתה.</summary>
        private void AlignHighlightToTaskbarButtons()
        {
            if (!TaskbarClockLocator.TryGetTaskbarRect(out RECT taskbar))
            {
                return;
            }

            double scale = GetTaskbarDpiScale();
            double top = taskbar.Top + (4 * scale) - AppWindow.Position.Y;
            double bottom = AppWindow.Position.Y + AppWindow.Size.Height - (taskbar.Bottom - (4 * scale));
            HighlightLayer.Margin = new Thickness(0, Math.Max(0, top / scale), 0, Math.Max(0, bottom / scale));
        }
    }
}
