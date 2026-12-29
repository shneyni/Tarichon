using System;
using HebrewTaskbarWidget.Interop;
using HebrewTaskbarWidget.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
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

        // הלחיצה/הריחוף על חלק השעון הלועזי, כשהוידג'ט מחולק לשניים
        private bool _pointerOnClockPart;
        private bool _pressedOnClockPart;

        private void HookHighlight()
        {
            WidgetBackground.PointerEntered += (_, e) =>
            {
                _pointerOnClockPart = IsOnClockPart(e);
                SetPointerState(over: true, down: false);
            };
            WidgetBackground.PointerMoved += (_, e) =>
            {
                bool onClock = IsOnClockPart(e);
                if (onClock != _pointerOnClockPart)
                {
                    _pointerOnClockPart = onClock;
                    UpdateHighlight();
                }
            };
            WidgetBackground.PointerExited += (_, _) => SetPointerState(over: false, down: false);
            WidgetBackground.PointerPressed += (_, e) =>
            {
                _pointerOnClockPart = IsOnClockPart(e);
                SetPointerState(over: true, down: e.GetCurrentPoint(WidgetBackground).Properties.IsLeftButtonPressed);
            };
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

        /// <summary>
        /// כשמוצגים גם התאריך העברי וגם השעון הלועזי, הוידג'ט הוא שני כפתורים. מחזיר את תחום החלק
        /// הלועזי (בקואורדינטות של שכבת ההדגשה), או null כשאין חלוקה.
        /// </summary>
        private (double Start, double End)? ClockPart()
        {
            if (HighlightLayer.Parent is not FrameworkElement host || host.ActualWidth <= 0
                || GregorianClockPanel.Visibility != Visibility.Visible || WidgetLinesPanel.Visibility != Visibility.Visible
                || WidgetLinesPanel.ActualWidth <= 0)
            {
                return null;
            }

            Rect Bounds(FrameworkElement element) =>
                element.TransformToVisual(host).TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));

            Rect clock = Bounds(GregorianClockPanel);
            bool atStart = clock.X + (clock.Width / 2) < host.ActualWidth / 2;
            double edge = atStart ? clock.X + clock.Width : clock.X;
            if (ClockSeparator.Visibility == Visibility.Visible)
            {
                Rect separator = Bounds(ClockSeparator);
                edge = separator.X + (separator.Width / 2);
            }

            return atStart ? (0, edge) : (edge, host.ActualWidth);
        }

        private bool IsOnClockPart(PointerRoutedEventArgs e) =>
            HighlightLayer.Parent is UIElement host && ClockPart() is { } part
            && e.GetCurrentPoint(host).Position.X is var x && x >= part.Start && x <= part.End;

        /// <summary>פותח את ההתראות ולוח השנה של Windows, כמו לחיצה על השעון המקורי.</summary>
        private static void OpenWindowsCalendar()
        {
            // Windows 11: Win+N. ב-Windows 10: Win+Alt+D
            bool windows11 = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);
            const byte LeftWindows = 0x5B, Alt = 0x12;
            byte key = windows11 ? (byte)'N' : (byte)'D';

            NativeMethods.keybd_event(LeftWindows, 0, 0, UIntPtr.Zero);
            if (!windows11)
            {
                NativeMethods.keybd_event(Alt, 0, 0, UIntPtr.Zero);
            }

            NativeMethods.keybd_event(key, 0, 0, UIntPtr.Zero);
            NativeMethods.keybd_event(key, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
            if (!windows11)
            {
                NativeMethods.keybd_event(Alt, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
            }

            NativeMethods.keybd_event(LeftWindows, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        private void UpdateHighlight()
        {
            (double Start, double End)? part = ClockPart();
            bool onClock = part is not null && _pointerOnClockPart;
            bool pointing = _pointerOver || _pointerDown;

            if (pointing || IsZmanimPopupOpen)
            {
                AlignHighlightToTaskbarButtons();
            }

            // כל חלק מוגבל לתחום שלו, עם רווח קטן ביניהם כמו בין כפתורי המגש
            double width = (HighlightLayer.Parent as FrameworkElement)?.ActualWidth ?? 0;
            Thickness aligned = HighlightLayer.Margin;
            double mainLeft = part is { Start: 0 } start ? start.End + 1 : 0;
            double mainRight = part is { Start: > 0 } end ? width - end.Start + 1 : 0;
            HighlightLayer.Margin = new Thickness(mainLeft, aligned.Top, mainRight, aligned.Bottom);
            if (part is { } clock)
            {
                ClockHighlightLayer.Margin = new Thickness(clock.Start == 0 ? 0 : clock.Start + 1, aligned.Top,
                    clock.Start == 0 ? width - clock.End + 1 : 0, aligned.Bottom);
            }

            Paint(HighlightLayer, IsZmanimPopupOpen || (pointing && !onClock), _pointerDown && !onClock);
            Paint(ClockHighlightLayer, pointing && onClock, _pointerDown && onClock);

            RootLayoutPanel.Opacity = _pointerDown && part is null ? 0.8 : 1;
            GregorianClockPanel.Opacity = _pointerDown && onClock ? 0.8 : 1;
            WidgetLinesPanel.Opacity = _pointerDown && part is not null && !onClock ? 0.8 : 1;
        }

        private static void Paint(Border layer, bool active, bool pressed)
        {
            Color fill = Colors.Transparent;
            Brush stroke = new SolidColorBrush(Colors.Transparent);
            if (active)
            {
                // הגוונים נמדדו מכפתורי המגש של Windows 11: לבן שקוף, חזק יותר בשורת משימות בהירה,
                // וחלש יותר בזמן לחיצה
                bool light = TaskbarThemeService.IsTaskbarLightTheme();
                byte alpha = light ? (pressed ? (byte)0x4D : (byte)0x80) : (pressed ? (byte)0x0A : (byte)0x0F);
                fill = ColorHelper.FromArgb(alpha, 255, 255, 255);
                stroke = HighlightStroke(light, pressed);
            }

            layer.Background = new SolidColorBrush(fill);
            layer.BorderBrush = stroke;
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
