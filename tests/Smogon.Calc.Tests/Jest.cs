using System.Collections;
using System.Reflection;
using NUnit.Framework;

namespace Smogon.Calc.Tests;

internal delegate void TestFn(string name, Action fn);

internal static class Jest
{
    private static readonly List<string> path = [];
    private static List<(string name, Action fn, bool skipped)>? cases;

    public static readonly TestFn test = (name, fn) => add(name, fn, false);
    public static readonly TestFn it = (name, fn) => add(name, fn, false);

    public static void describe(string name, Action fn)
    {
        path.Add(name);
        try
        {
            fn();
        }
        finally
        {
            path.RemoveAt(path.Count - 1);
        }
    }

    public static void skip(this TestFn _, string name, Action fn)
    {
        add(name, fn, true);
    }

    public static void only(this TestFn _, string name, Action fn)
    {
        add(name, fn, false);
    }

    public static IEnumerable<TestCaseData> collect(Action register)
    {
        var collected = new List<(string name, Action fn, bool skipped)>();
        cases = collected;
        path.Clear();
        try
        {
            register();
        }
        finally
        {
            cases = null;
            path.Clear();
        }

        var seen = new Dictionary<string, int>();
        var result = new List<TestCaseData>();
        foreach (var (name, fn, skipped) in collected)
        {
            seen[name] = seen.GetValueOrDefault(name) + 1;
            var n = seen[name];
            var data = new TestCaseData(fn).SetName(n == 1 ? name : name + " #" + n);
            if (skipped)
            {
                data.Ignore("test.skip upstream");
            }
            result.Add(data);
        }
        return result;
    }

    public static Expectation<T> expect<T>(T actual)
    {
        return new Expectation<T>(actual, false);
    }

    private static void add(string name, Action fn, bool skipped)
    {
        if (cases == null)
        {
            throw new InvalidOperationException("test called outside collect");
        }
        cases.Add((string.Join(" ", path.Append(name)), fn, skipped));
    }
}

internal sealed class Expectation<T>
{
    public T actual { get; }
    public bool isNot { get; }
    public Expectation<T> not => new(this.actual, !this.isNot);

    internal Expectation(T actual, bool isNot)
    {
        this.actual = actual;
        this.isNot = isNot;
    }

    public void toBe(T expected)
    {
        this.verify("toBe", same(this.actual, expected), expected);
    }

    public void toEqual(T expected)
    {
        this.verify("toEqual", equal(this.actual, expected, typeof(T), false, []), expected);
    }

    public void toMatchObject(T expected)
    {
        this.verify("toMatchObject", equal(this.actual, expected, typeof(T), true, []), expected);
    }

    public void toBeUndefined()
    {
        this.verify("toBeUndefined", (object?)this.actual is null, null);
    }

    public void toBeDefined()
    {
        this.verify("toBeDefined", (object?)this.actual is not null, null);
    }

    public void toBeGreaterThan(double expected)
    {
        this.verify("toBeGreaterThan", numeric(this.actual, out var a) && a > expected, expected);
    }

    public void toBeGreaterThanOrEqual(double expected)
    {
        this.verify("toBeGreaterThanOrEqual", numeric(this.actual, out var a) && a >= expected, expected);
    }

    public void toBeLessThan(double expected)
    {
        this.verify("toBeLessThan", numeric(this.actual, out var a) && a < expected, expected);
    }

    private void verify(string matcher, bool pass, object? expected)
    {
        if (pass != this.isNot)
        {
            return;
        }
        var hasExpected = matcher is not ("toBeUndefined" or "toBeDefined");
        var message = "expect(received)." + (this.isNot ? "not." : "") + matcher + (hasExpected ? "(expected)" : "()");
        if (hasExpected)
        {
            message += "\n\nExpected: " + (this.isNot ? "not " : "") + format(expected);
        }
        Assert.Fail(message + "\nReceived: " + format(this.actual));
    }

    private static bool numeric(object? x, out double value)
    {
        switch (x)
        {
            case double d:
                value = d;
                return true;
            case float f:
                value = f;
                return true;
            case int i:
                value = i;
                return true;
            case long l:
                value = l;
                return true;
            case uint u:
                value = u;
                return true;
            case short s:
                value = s;
                return true;
            case byte b:
                value = b;
                return true;
            default:
                value = 0;
                return false;
        }
    }

    private static bool objectIs(double x, double y)
    {
        if (double.IsNaN(x) && double.IsNaN(y))
        {
            return true;
        }
        if (x == 0 && y == 0)
        {
            return double.IsNegative(x) == double.IsNegative(y);
        }
        return x == y;
    }

    private static bool same(object? a, object? b)
    {
        if (a is null || b is null)
        {
            return a is null && b is null;
        }
        if (numeric(a, out var x) && numeric(b, out var y))
        {
            return objectIs(x, y);
        }
        if (a is string s && b is string t)
        {
            return string.Equals(s, t, StringComparison.Ordinal);
        }
        if (a.GetType().IsValueType)
        {
            return a.Equals(b);
        }
        return ReferenceEquals(a, b);
    }

    private static bool equal(object? a, object? b, Type declared, bool subset, List<(object, object)> visiting)
    {
        if (b is null)
        {
            return subset || a is null;
        }
        if (a is null)
        {
            return false;
        }
        if (numeric(a, out var x) && numeric(b, out var y))
        {
            return objectIs(x, y);
        }
        if (a is string || b is string || a is bool || b is bool || a is Enum || b is Enum)
        {
            return a.GetType() == b.GetType() && a.Equals(b);
        }
        if (a is Damage da && b is Damage db)
        {
            if (da.isNumber || db.isNumber)
            {
                return da.isNumber && db.isNumber && objectIs(da.number, db.number);
            }
            if (da.isArray || db.isArray)
            {
                return da.isArray && db.isArray && equal(da.array, db.array, typeof(double[]), subset, visiting);
            }
            return equal(da.matrix, db.matrix, typeof(double[][]), subset, visiting);
        }

        foreach (var (va, vb) in visiting)
        {
            if (ReferenceEquals(va, a) && ReferenceEquals(vb, b))
            {
                return true;
            }
        }
        visiting.Add((a, b));
        try
        {
            if (a is IDictionary ma && b is IDictionary mb)
            {
                return equalDictionaries(ma, mb, subset, visiting);
            }
            if (a is IList la && b is IList lb)
            {
                if (la.Count != lb.Count)
                {
                    return false;
                }
                for (var i = 0; i < la.Count; i++)
                {
                    if (!equal(la[i], lb[i], typeof(object), subset, visiting))
                    {
                        return false;
                    }
                }
                return true;
            }
            if (a is IList || b is IList || a is IDictionary || b is IDictionary)
            {
                return false;
            }

            var type = declared == typeof(object) || declared.IsValueType ? a.GetType() : declared;
            var properties = members(type);
            if (properties.Count == 0)
            {
                return a.Equals(b);
            }
            foreach (var property in properties)
            {
                if (!equal(property.GetValue(a), property.GetValue(b), property.PropertyType, subset, visiting))
                {
                    return false;
                }
            }
            return true;
        }
        finally
        {
            visiting.RemoveAt(visiting.Count - 1);
        }
    }

    private static bool equalDictionaries(IDictionary a, IDictionary b, bool subset, List<(object, object)> visiting)
    {
        var expectedCount = 0;
        foreach (DictionaryEntry entry in b)
        {
            if (entry.Value is null)
            {
                continue;
            }
            expectedCount++;
            if (!a.Contains(entry.Key) || !equal(a[entry.Key], entry.Value, typeof(object), subset, visiting))
            {
                return false;
            }
        }
        if (subset)
        {
            return true;
        }
        var actualCount = 0;
        foreach (DictionaryEntry entry in a)
        {
            if (entry.Value is not null)
            {
                actualCount++;
            }
        }
        return actualCount == expectedCount;
    }

    private static List<PropertyInfo> members(Type type)
    {
        var types = new List<Type> { type };
        if (type.IsInterface)
        {
            types.AddRange(type.GetInterfaces());
        }
        var result = new List<PropertyInfo>();
        foreach (var t in types)
        {
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.CanRead && p.GetIndexParameters().Length == 0)
                {
                    result.Add(p);
                }
            }
        }
        return result;
    }

    private static string format(object? value)
    {
        switch (value)
        {
            case null:
                return "undefined";
            case string s:
                return "\"" + s + "\"";
            case bool b:
                return b ? "true" : "false";
            case double d:
                return JS.str(d);
            case Damage damage:
                return damage.ToString();
            case IDictionary map:
                var entries = new List<string>();
                foreach (DictionaryEntry entry in map)
                {
                    entries.Add(format(entry.Key) + ": " + format(entry.Value));
                }
                return "{" + string.Join(", ", entries) + "}";
            case IList list:
                var items = new List<string>();
                foreach (var item in list)
                {
                    items.Add(format(item));
                }
                return "[" + string.Join(", ", items) + "]";
            default:
                return numeric(value, out var n) ? JS.str(n) : value.ToString() ?? "";
        }
    }
}
