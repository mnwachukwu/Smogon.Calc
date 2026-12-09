[Contents](README.md)

# Unions of runtime types

A TypeScript union whose members are different runtime types has no direct C# form. Each one gets a type of its own or a narrowing.

## The mapping

| Upstream | C# |
|---|---|
| `Damage = number \| number[] \| [number, number] \| number[][]` (`result.ts:7`) | `sealed class Damage` |
| `multiDamageRange`'s `[number, number] \| [number[], number[]]` (`result.ts:98`) | `Damage`: `isArray` for the first shape, `isMatrix` for the second |
| `getRecoil`'s `recoil: [number, number] \| number` (`desc.ts:189`) | `Damage` |
| `boolean \| 'gmax'` (`state.ts:9`, `:30`, `pokemon.ts:22`, `move.ts:15`, `desc.ts:56`) | `BoolOrGmax?` |
| `multihit?: number \| number[]` (`interface.ts:134`, `data/moves.ts:28`) | `object?` holding a boxed `double` or a `double[]` |
| `isZ?: boolean \| string`, `isMax?: boolean \| 'gmax'` (`interface.ts:126`, `:130`) | `bool?`: no string value exists in `data/moves.ts:26-27` or in `test/gen.ts:243`, `:247` |
| `secondaries?: any` (`interface.ts:110`, `move.ts:26`) | `bool?`: the data and `test/gen.ts:234-235` only ever store `true` |
| `GenerationNum \| Generation` (`index.ts:61`, `:78`, `:92`, `:109`, `:124`) | two overloads, `int` and `I.Generation` |
| `StatID \| 'spc'` | `string` |
| `I.GenerationNum \| [I.GenerationNum, I.GenerationNum]` (`test/helper.ts:62-65`) | `GenOrRange` ([The Jest layer](jest-layer.md)) |

## `Damage`

| Member | Behavior |
|---|---|
| `isNumber`, `isArray`, `isMatrix` | which shape it holds |
| `number`, `array`, `matrix` | the value; `InvalidOperationException` for any other shape |
| `length` | `array.Length` or `matrix.Length`; throws for a number |
| implicit conversions | from `double`, `double[]`, and `double[][]` |
| `ToString()` | JSON-like, numbers through `JS.str` |

It holds arrays by reference, as JS does. `result.damage = childDamage != null ? new[] { damage, childDamage } : damage;` (`mechanics/gen789.ts:685`) compiles through a target-typed conditional.

| Upstream | C# |
|---|---|
| `typeof d === 'number'` | `d.isNumber` |
| `typeof d[0] === 'number'` | `d.isArray` |
| `d.length` | `d.length` |
| `d as number[]` | `d.array` |
| `d as number[][]` | `d.matrix` |

`typeof d[0] === 'number'` and `d.isArray` disagree only for an array of 0 or 1 entries. No mechanic builds one. On every path that reads one, the port and JS either return the same value or both throw.

Shape tests: `result.ts:86`, `:100`, `:102`, `:111-117`; `desc.ts:458` (`isNumber`), `:461` (`length >= 16 && isArray`), `:465` (`isArray && length >= 2`), `:507` (`matrix`).

## `BoolOrGmax`

| Member | Behavior |
|---|---|
| `BoolOrGmax.gmax` | the `'gmax'` value |
| implicit conversion from `bool` | one of two private singletons |
| `truthy` | `true` for `true` and `gmax` |
| `ToString()` | `"true"`, `"false"`, or `"gmax"` |

The three values are singletons, so `==` is reference equality.

| Upstream | C# |
|---|---|
| `x === 'gmax'` | `x == BoolOrGmax.gmax` |
| truthiness | `JS.truthy(x)` |
| `{isDynamaxed: true}` | `isDynamaxed = true` |

## `multihit`

| Upstream | C# |
|---|---|
| `typeof m === 'number'` | `m is double` |
| `m[1]` | `((double[])m)[1]` (`move.ts:100-110`) |
