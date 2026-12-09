using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Smogon.Calc;

internal static class JS
{
    public static double round(double x)
    {
        var r = Math.Floor(x);
        if (x - r >= 0.5)
        {
            r += 1;
        }
        if (r == 0 && x < 0)
        {
            return -0.0;
        }
        return r;
    }

    public static int toInt32(double x)
    {
        return unchecked((int)toUint32(x));
    }

    public static uint toUint32(double x)
    {
        if (double.IsNaN(x) || double.IsInfinity(x))
        {
            return 0;
        }
        var m = Math.Truncate(x) % 4294967296.0;
        if (m < 0)
        {
            m += 4294967296.0;
        }
        return (uint)m;
    }

    public static bool truthy(double x)
    {
        return x != 0 && !double.IsNaN(x);
    }

    public static bool truthy([NotNullWhen(true)] double? x)
    {
        return x.HasValue && truthy(x.Value);
    }

    public static bool truthy([NotNullWhen(true)] bool? x)
    {
        return x == true;
    }

    public static bool truthy([NotNullWhen(true)] string? x)
    {
        return !string.IsNullOrEmpty(x);
    }

    public static bool truthy([NotNullWhen(true)] BoolOrGmax? x)
    {
        return x != null && x.truthy;
    }

    public static double or(double? a, double b)
    {
        return truthy(a) ? a.Value : b;
    }

    public static double? or(double? a, double? b)
    {
        return truthy(a) ? a : b;
    }

    [return: NotNullIfNotNull(nameof(b))]
    public static string? or(string? a, string? b)
    {
        return truthy(a) ? a : b;
    }

    public static string str(double x)
    {
        if (double.IsNaN(x))
        {
            return "NaN";
        }
        if (x == 0)
        {
            return "0";
        }
        if (double.IsPositiveInfinity(x))
        {
            return "Infinity";
        }
        if (double.IsNegativeInfinity(x))
        {
            return "-Infinity";
        }

        var sign = x < 0 ? "-" : "";
        var r = Math.Abs(x).ToString("R", CultureInfo.InvariantCulture);
        var ePos = r.IndexOf('E');
        var mantissa = ePos < 0 ? r : r[..ePos];
        var exp = ePos < 0 ? 0 : int.Parse(r[(ePos + 1)..], CultureInfo.InvariantCulture);

        var dot = mantissa.IndexOf('.');
        var pointPos = dot < 0 ? mantissa.Length : dot;
        var digits = mantissa.Replace(".", "", StringComparison.Ordinal);
        var lead = 0;
        while (lead < digits.Length - 1 && digits[lead] == '0')
        {
            lead++;
        }
        digits = digits[lead..].TrimEnd('0');
        var n = pointPos + exp - lead;
        var k = digits.Length;

        if (k <= n && n <= 21)
        {
            return sign + digits + new string('0', n - k);
        }
        if (0 < n && n <= 21)
        {
            return sign + digits[..n] + "." + digits[n..];
        }
        if (-6 < n && n <= 0)
        {
            return sign + "0." + new string('0', -n) + digits;
        }

        var e = n - 1;
        var es = (e < 0 ? "-" : "+") + Math.Abs(e).ToString(CultureInfo.InvariantCulture);
        if (k == 1)
        {
            return sign + digits + "e" + es;
        }
        return sign + digits[..1] + "." + digits[1..] + "e" + es;
    }

    public static string str(int x)
    {
        return x.ToString(CultureInfo.InvariantCulture);
    }

    public static string str(string? x)
    {
        return x ?? "undefined";
    }

    public static string substring(string s, double start, double end)
    {
        var a = clamp(start, s.Length);
        var b = clamp(end, s.Length);
        if (a > b)
        {
            (a, b) = (b, a);
        }
        return s[a..b];
    }

    private static int clamp(double position, int length)
    {
        if (double.IsNaN(position))
        {
            return 0;
        }
        return (int)Math.Min(Math.Max(Math.Truncate(position), 0), length);
    }

    public static bool includes(string?[] array, string? value)
    {
        return Array.IndexOf(array, value) >= 0;
    }

    public static T? at<T>(IReadOnlyList<T> list, int index) where T : class
    {
        return index < list.Count ? list[index] : null;
    }

    public static string[] sort(string[] array)
    {
        Array.Sort(array, StringComparer.Ordinal);
        return array;
    }

    public static void Deconstruct<T>(this T[] array, out T first, out T second)
    {
        first = array[0];
        second = array[1];
    }
}
