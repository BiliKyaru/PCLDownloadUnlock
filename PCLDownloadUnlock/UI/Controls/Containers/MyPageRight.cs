using Avalonia.Controls;
using Avalonia.Media;
using PCLDownloadUnlock.UI.Animation;

namespace PCLDownloadUnlock.UI.Controls;

public class MyPageRight : Decorator
{
    private static int _uuidSeed;
    private readonly string _enterKey = $"PageRight Enter {Interlocked.Increment(ref _uuidSeed)}";

    public MyPageRight()
    {
        ClipToBounds = true;
    }

    public void PlayEnterAnimation()
    {
        if (!AnimationService.IsEnabled)
        {
            Opacity = 1d;
            ResetTranslate();
            return;
        }

        AnimationService.Cancel(_enterKey);
        var translate = TranslateXAnimation.EnsureTranslate(this);
        Opacity = 0d;
        translate.Y = 14d;
        AnimationService.Run(
            [
                new OpacityAnimation(this, 1d, 180, ease: new FluentEaseOut()),
                new TranslateYAnimation(this, -14d, 240, ease: new FluentEaseOut(EasePower.Strong))
            ],
            _enterKey);
    }

    private void ResetTranslate()
    {
        if (RenderTransform is TranslateTransform translate)
        {
            translate.X = 0d;
            translate.Y = 0d;
        }
    }
}
