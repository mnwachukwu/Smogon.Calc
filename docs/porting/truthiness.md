[Contents](README.md)

# Truthiness and logical operators

## Conditions

| Upstream | C# | Example |
|---|---|---|
| `if (n)`, `!n` on a number | `JS.truthy(n)`, `!JS.truthy(n)`: 0 and NaN are falsy | `if (fixedDamage)`, `mechanics/gen12.ts:97` |
| `if (s)` on a string | `JS.truthy(s)`: `null` and `""` are falsy | `attacker.hasAbility('Guts') && attacker.status`, `mechanics/gen3.ts:323` |
| `if (b)` on `boolean?` | `b == true` | `field.ts` `isAuraBreak` |
| `if (o)` on an object or array | `o != null` | `if (move.recoil)`, `desc.ts:193` |
| `!!x` | `JS.truthy(x)` or `x == true`, by the rows above | `!!options.abilityOn`, `pokemon.ts:62` |

`JS.truthy` carries `[NotNullWhen(true)]`, so `if (JS.truthy(pokemon.item)) pokemon.item.EndsWith(...)` compiles without `!`.

## `||` and `&&`

| Upstream | C# | Example |
|---|---|---|
| `a \|\| b` on numbers | `JS.or(a, b)` | `options.level \|\| 100`, `pokemon.ts:59`; `Math.floor(...) \|\| 1`, `mechanics/gen789.ts:985` |
| `a \|\| b` on strings | `JS.or(a, b)`; `??` is wrong because `""` is falsy | `pokemon.ts:60-61` |
| `a \|\| false` on `boolean?` | `a ?? false` | `field.ts:28` |
| `a \|\| {}` on an object | `a ?? new()` | `field.ts:36` |
| `a && b` used as a value, not a condition | a conditional expression | |

## Statements

| Upstream | C# | Example |
|---|---|---|
| assignment inside a condition | kept; it is legal C# | `if ((isAerilate = ...))`, `mechanics/gen789.ts:361-373` |
| conditional expression used as a statement | `if (c) x = a; else y = b;` | `mechanics/gen789.ts:250`, `:1693`, `:1700`, `:1706`; `champions.ts:151`, `:1074`, `:1080` |
