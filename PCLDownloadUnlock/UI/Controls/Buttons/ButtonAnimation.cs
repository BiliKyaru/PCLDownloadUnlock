using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using PCLDownloadUnlock.UI.Animation;

namespace PCLDownloadUnlock.UI.Controls;

internal static class ButtonAnimation
{
    private static readonly string[] SpinIcons = ["refresh-cw", "refresh-ccw", "rotate-cw", "rotate-ccw"];

    internal static string Name(string prefix, int uuid) => $"{prefix} {uuid}";

    internal static bool CanAnimate(Control control) =>
        AnimationService.IsEnabled && control.IsLoaded && TopLevel.GetTopLevel(control) is not null;

    internal static Color? ThemeColor(StyledElement element, string key)
    {
        if (!element.TryFindResource(key, out var resource)
            && Application.Current?.TryFindResource(key, out resource) != true)
        {
            return null;
        }

        return resource switch
        {
            ISolidColorBrush brush => brush.Color,
            Color color => color,
            _ => null
        };
    }

    internal static void ApplyColor(
        Control control,
        AvaloniaProperty property,
        string key,
        Color? literal,
        int time,
        bool animate,
        string name,
        IEasing? ease = null)
    {
        var target = literal ?? ThemeColor(control, key);
        if (target is null)
        {
            AnimationService.Cancel(name);
            control.ClearValue(property);
            return;
        }

        if (animate && CanAnimate(control))
        {
            if (control.GetValue(property) is ISolidColorBrush current && current.Color == target.Value)
            {
                AnimationService.Cancel(name);
                return;
            }

            AnimationService.Run(new ColorAnimation(control, property, target.Value, time, ease: ease), name);
            return;
        }

        AnimationService.Cancel(name);
        control.SetValue(property, new SolidColorBrush(target.Value));
    }

    internal static double CurrentScale(Visual visual) =>
        visual.RenderTransform is ScaleTransform transform ? transform.ScaleX : 1d;

    internal static void SetScale(Visual visual, double scale)
    {
        visual.RenderTransformOrigin = RelativePoint.Center;
        if (visual.RenderTransform is ScaleTransform transform)
        {
            transform.ScaleX = scale;
            transform.ScaleY = scale;
            return;
        }

        visual.RenderTransform = new ScaleTransform(scale, scale);
    }

    internal static void AnimateScale(
        Control control,
        double target,
        int time,
        string name,
        int delay = 0,
        IEasing? ease = null)
    {
        if (!CanAnimate(control))
        {
            SetScale(control, target);
            return;
        }

        var delta = target - CurrentScale(control);
        if (Math.Abs(delta) < 0.0001d)
        {
            return;
        }

        control.RenderTransformOrigin = RelativePoint.Center;
        AnimationService.Run(new ScaleTransformAnimation(control, delta, time, delay, ease), name);
    }

    internal static void AnimateSpin(Control? icon, string name, string? svgIcon)
    {
        if (icon is null || string.IsNullOrWhiteSpace(svgIcon))
        {
            return;
        }

        var iconName = svgIcon.Split('/')[^1];
        if (!SpinIcons.Contains(iconName, StringComparer.Ordinal) || !CanAnimate(icon))
        {
            return;
        }

        if (icon.RenderTransform is RotateTransform rotate)
        {
            rotate.Angle = 0d;
        }

        var delta = iconName.EndsWith("-ccw", StringComparison.Ordinal) ? -360d : 360d;
        AnimationService.Run(new RotateTransformAnimation(icon, delta, 420, ease: new FluentEaseOut()), name);
    }
}
