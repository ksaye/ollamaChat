using System.Globalization;

namespace OllamaChat.Converters;

public class RoleToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var role = value as string;
        return role switch
        {
            "user" => Color.FromArgb("#0F3460"),
            "assistant" => Color.FromArgb("#1A1A2E"),
            "system" => Color.FromArgb("#2D2D44"),
            _ => Color.FromArgb("#16213E")
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class InvertBoolConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is bool b ? !b : value;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is bool b ? !b : value;
    }
}
