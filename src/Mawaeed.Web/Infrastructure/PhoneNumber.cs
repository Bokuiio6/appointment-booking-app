using System.Text;

namespace Mawaeed.Web.Infrastructure;

public static class PhoneNumber
{
    /// <summary>
    /// بيحوّل رقم الموبايل لأبسط صورة موحدة (01xxxxxxxxx) عشان الأرقام
    /// تتسجل بنفس الشكل مهما كتبها المريض: "+20 100 123 4567" أو "0100-123-4567".
    /// </summary>
    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var digits = new StringBuilder();
        foreach (var ch in input)
        {
            if (char.IsDigit(ch))
            {
                digits.Append(ch);
            }
            else if (ch is ' ' or '-' or '(' or ')' or '.' or '+')
            {
                continue;
            }
            else
            {
                return false;
            }
        }

        var value = digits.ToString();

        if (value.StartsWith("0020", StringComparison.Ordinal))
        {
            value = value[4..];
        }
        else if (value.StartsWith("20", StringComparison.Ordinal) && value.Length == 12)
        {
            value = value[2..];
        }

        if (value.Length == 10 && value.StartsWith('1'))
        {
            value = "0" + value;
        }

        if (value.Length is < 8 or > 15)
        {
            return false;
        }

        normalized = value;
        return true;
    }
}
