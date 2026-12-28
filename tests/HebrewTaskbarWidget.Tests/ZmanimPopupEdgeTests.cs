using Xunit;

namespace HebrewTaskbarWidget.Tests;

/// <summary>מרחק החלונית מקצה המסך, כמו בחלונות של Windows 11.</summary>
public class ZmanimPopupEdgeTests
{
    private const double PopupWidth = 364;

    [Theory]
    [InlineData(13, 190, 12)]       // וידג'ט בקצה השמאלי
    [InlineData(1717, 190, 1920 - 12 - 340)] // בקצה הימני
    [InlineData(800, 190, 700)]     // באמצע: בלי שינוי
    [InlineData(100, 40, 12)]       // ממורכז היה יוצא מהמסך
    public void VisibleSurfaceKeepsWindowsMargin(double widgetLeft, double widgetWidth, double expectedVisibleLeft)
    {
        double inset = ZmanimPopup.ShadowInset;
        double requested = widgetLeft == 800 ? expectedVisibleLeft - inset : widgetLeft + widgetWidth / 2 - PopupWidth / 2;

        double left = ZmanimPopup.SnapToScreenEdges(requested, widgetLeft, widgetWidth, PopupWidth, 0, 1920);

        Assert.Equal(expectedVisibleLeft, left + inset);
    }
}
