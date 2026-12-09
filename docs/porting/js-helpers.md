[Contents](README.md)

# The `JS` helpers

`internal static class JS`, in `JS.cs`, reproduces JavaScript behavior that has no exact C# equivalent. Every member is camelCase, to read like the code it replaces.

## Numbers

| Member | Behavior | Holds |
|---|---|---|
| `round(double)` | ECMAScript `Math.round`: `r = Math.Floor(x)`; `x - r >= 0.5` gives `r + 1`; `-0.0` when `x` is in [-0.5, 0) | 2.5 → 3; -2.5 → -2; 0.49999999999999994 → 0; 1.5 → 2 |
| `toInt32(double)`, `toUint32(double)` | ECMAScript ToInt32 and ToUint32: NaN and ±∞ give 0; truncate; modulo 2^32 | `toUint32(-1)` → 4294967295; `toInt32(2147483648)` → -2147483648 |

## Truthiness

| Member | Behavior | Holds |
|---|---|---|
| `truthy(double)` | `x != 0 && !double.IsNaN(x)` | |
| `truthy(double?)`, `truthy(bool?)` | has a value, and that value is truthy | |
| `truthy(string?)` | `!string.IsNullOrEmpty(x)` | |
| `truthy(BoolOrGmax?)` | `x != null && x.truthy` | |
| `or(a, b)` (`double?`, `string?` overloads) | `a` when truthy, else `b`: JS `a \|\| b` | `or("", "M")` → `"M"`; `or(0, 100)` → 100 |

Every nullable `truthy` overload carries `[NotNullWhen(true)]`.

## Strings

| Member | Behavior | Holds |
|---|---|---|
| `str(double)` | ECMAScript Number::toString: NaN → `"NaN"`; ±0 → `"0"`; ±∞ → `"Infinity"`, `"-Infinity"`; otherwise the shortest round-trip digits of `x.ToString("R", CultureInfo.InvariantCulture)`, in fixed notation when 1e-7 ≤ \|x\| < 1e21 and as `1.5e-10` or `1e+21` otherwise | 0.1 + 0.2 → `"0.30000000000000004"`; 1e21 → `"1e+21"`; 1e15 → `"1000000000000000"`; 0.000001 → `"0.000001"`; 1e-7 → `"1e-7"`; -0.0 → `"0"`; 75.7 → `"75.7"` |
| `str(int)` | `x.ToString(CultureInfo.InvariantCulture)` | |
| `str(string?)` | `x ?? "undefined"` | |
| `substring(string, double, double)` | ECMAScript `substring`: NaN → 0; both clamped to [0, length]; swapped when start > end | `substring("abc", 0, -1)` → `""` |

## Arrays

| Member | Behavior |
|---|---|
| `includes(string?[], string?)` | `Array.IndexOf(array, value) >= 0` |
| `at<T>(IReadOnlyList<T>, int)` | `index < list.Count ? list[index] : null`: a read past the end gives `null` where JS gives `undefined` |
| `sort(string[])` | `Array.Sort(array, StringComparer.Ordinal)`; returns `array` |
| `Deconstruct<T>(this T[], out T, out T)` | `first = array[0]; second = array[1];`, so `var (a, b) = arr;` compiles |
