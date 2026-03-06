using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using TaskAutomation.Core.Models;

namespace TaskAutomation.App.Converters;

public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var boolVal = value switch
        {
            bool b => b,
            int i => i != 0,
            double d => d != 0,
            string s => !string.IsNullOrEmpty(s),
            null => false,
            _ => true
        };
        var invert = parameter?.ToString() == "Invert";
        return (boolVal ^ invert) ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => (Visibility)value == Visibility.Visible;
}

public class StepStatusToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not StepStatus) return new SolidColorBrush(Color.FromRgb(160, 160, 176));
        return (StepStatus)value switch
        {
            StepStatus.Success => new SolidColorBrush(Color.FromRgb(0, 184, 148)),
            StepStatus.Failed => new SolidColorBrush(Color.FromRgb(225, 112, 85)),
            StepStatus.Running => new SolidColorBrush(Color.FromRgb(108, 92, 231)),
            StepStatus.Skipped => new SolidColorBrush(Color.FromRgb(160, 160, 176)),
            StepStatus.Cancelled => new SolidColorBrush(Color.FromRgb(253, 203, 110)),
            _ => new SolidColorBrush(Color.FromRgb(160, 160, 176))
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class RunStatusToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not RunStatus) return new SolidColorBrush(Color.FromRgb(160, 160, 176));
        return (RunStatus)value switch
        {
            RunStatus.Completed => new SolidColorBrush(Color.FromRgb(0, 184, 148)),
            RunStatus.Failed => new SolidColorBrush(Color.FromRgb(225, 112, 85)),
            RunStatus.Running => new SolidColorBrush(Color.FromRgb(108, 92, 231)),
            RunStatus.Cancelled => new SolidColorBrush(Color.FromRgb(253, 203, 110)),
            _ => new SolidColorBrush(Color.FromRgb(160, 160, 176))
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool b ? !b : value;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool b ? !b : value;
}

public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        var invert = parameter?.ToString() == "Invert";
        var isNull = value is null;
        return (isNull ^ invert) ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
