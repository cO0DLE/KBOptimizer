using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace KBOptimizer.Behaviors;

/// <summary>anim:Animate.Press="Shrink" — a short press-down scale animation for any element.</summary>
public static class Animate
{
    public static readonly DependencyProperty PressProperty = DependencyProperty.RegisterAttached(
        "Press", typeof(string), typeof(Animate), new PropertyMetadata(null, OnPressChanged));

    public static string? GetPress(DependencyObject element) => (string?)element.GetValue(PressProperty);

    public static void SetPress(DependencyObject element, string? value) => element.SetValue(PressProperty, value);

    private static void OnPressChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element) return;

        element.PreviewMouseLeftButtonDown -= Down;
        element.PreviewMouseLeftButtonUp -= Up;
        element.MouseLeave -= Up;

        if (e.NewValue is not string { Length: > 0 }) return;

        element.RenderTransformOrigin = new Point(0.5, 0.5);
        element.RenderTransform = new ScaleTransform(1, 1);
        element.PreviewMouseLeftButtonDown += Down;
        element.PreviewMouseLeftButtonUp += Up;
        element.MouseLeave += Up;
    }

    private static void Down(object sender, RoutedEventArgs e) => ScaleTo(sender, 0.97, 80);

    private static void Up(object sender, RoutedEventArgs e) => ScaleTo(sender, 1, 140);

    private static void ScaleTo(object sender, double target, int milliseconds)
    {
        if (sender is not UIElement { RenderTransform: ScaleTransform scale }) return;

        var animation = new DoubleAnimation(target, TimeSpan.FromMilliseconds(milliseconds))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }
}
