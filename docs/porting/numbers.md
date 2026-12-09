[Contents](README.md)

# Numbers

Every `number` is a `double`, so results match JavaScript bit for bit.

## Types

| Upstream | C# | Example |
|---|---|---|
| `number` | `double` | `getFinalDamage` divides `OF32(...) / 4096`, `mechanics/util.ts:553` |
| `GenerationNum` | `int` | `MECHANICS[gen.num]`, `calc.ts:34` |
| array index from a `double` | `(int)` cast at the index | `HP_TYPES[tr(hpTypeX * 15 / 63)]`, `stats.ts:246` |
| loop counter used as an index | `int` | `for (let i = 0; i < 16; i++)` |

## Arithmetic

| Upstream | C# | Example |
|---|---|---|
| `a / b` with both operands integral (literals, `int`, `.length`) | one operand written as `double`: `2.0 / 3`, `(double)i / 2` | `mechanics/gen3.ts:394`; `5461 / 4096`, `mechanics/gen789.ts:1139` |
| `Math.floor(x)` | `Math.Floor(x)` on a `double` argument (an `int` argument is ambiguous, CS0121) | `mechanics/gen3.ts:222` |
| `Math.ceil`, `Math.trunc` | `Math.Ceiling`, `Math.Truncate` | `pokemon.ts:115`, `desc.ts:157` |
| `Math.round` | `JS.round`: half rounds toward +∞, which no `MidpointRounding` matches | `desc.ts:317` |
| `Math.abs`, `Math.sqrt` | `Math.Abs`, `Math.Sqrt` | |
| `Math.max`, `Math.min` with two arguments | `Math.Max`, `Math.Min`; both return NaN on NaN, as JS does | `mechanics/util.ts:558` |
| `Math.max(a, b, c)` | nested: `Math.Max(a, Math.Max(b, c))` | |
| `%` | `%`, with the same fmod semantics on `double` | `mechanics/util.ts:701` |
| `2 ** bits` | `Math.Pow(2, bits)` | `stats.ts:215` |
| `OF16`, `OF32`, `pokeRound` | ported as written, on `double` | `mechanics/util.ts:700-712` |
| compare to `NaN` | `double.IsNaN(x)` (CA2242) | |

## Bit operations

| Upstream | C# | Example |
|---|---|---|
| `x >> n` | `JS.toInt32(x) >> n` | `mechanics/util.ts:475`, `stats.ts:228-231` |
| `x >>> 0` | `JS.toUint32(x)` | `stats.ts:215-216` |

## Parsing

| Upstream | C# | Example |
|---|---|---|
| `Number(s)` | `int.Parse(s, CultureInfo.InvariantCulture)`; nothing where the key is already `int` | `Number(g)`, `test/helper.ts:164` |

## Numbers in strings

| Upstream | C# | Example |
|---|---|---|
| `${n}` or `'' + n` with a number | `JS.str(n)`; a `double` or `int` is never interpolated or concatenated directly (culture, `-0`, exponent form) | `` `${gen4CrashDamage}% crash damage` ``, `desc.ts:242` |
| `${s}` with a string | `{s}` in `$"..."` | `desc.ts:248` |
| `` `...${gen.num}` `` | `JS.str(gen.num)`, the `int` overload | `stats.ts:127` |
