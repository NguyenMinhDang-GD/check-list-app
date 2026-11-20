using System.Windows;

namespace GameChecklist.App.Helpers;

/// <summary>
/// Clamps restored window bounds inside the current virtual desktop so unplugging a secondary monitor
/// never strands the window off-screen.
/// </summary>
public static class ScreenBoundsHelper
{
    public static (double Left, double Top, double Width, double Height) ClampToVirtualScreen(
        double? savedLeft,
        double? savedTop,
        double width,
        double height,
        double minWidth,
        double minHeight)
    {
        var vLeft = SystemParameters.VirtualScreenLeft;
        var vTop = SystemParameters.VirtualScreenTop;
        var vWidth = Math.Max(SystemParameters.VirtualScreenWidth, 640);
        var vHeight = Math.Max(SystemParameters.VirtualScreenHeight, 480);

        var clampedWidth = Math.Clamp(width, minWidth, vWidth);
        var clampedHeight = Math.Clamp(height, minHeight, vHeight);

        double left;
        double top;

        if (savedLeft.HasValue && savedTop.HasValue &&
            !double.IsNaN(savedLeft.Value) && !double.IsNaN(savedTop.Value))
        {
            left = Math.Clamp(savedLeft.Value, vLeft, vLeft + vWidth - Math.Min(clampedWidth, 120));
            top = Math.Clamp(savedTop.Value, vTop, vTop + vHeight - Math.Min(clampedHeight, 80));
        }
        else
        {
            var workArea = SystemParameters.WorkArea;
            left = workArea.Left + Math.Max(0, (workArea.Width - clampedWidth) / 2.0);
            top = workArea.Top + Math.Max(0, (workArea.Height - clampedHeight) / 2.0);
        }

        return (left, top, clampedWidth, clampedHeight);
    }
}
