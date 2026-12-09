[Contents](README.md)

# `undefined`, `null`, and optional members

C# has one `null` for both of JavaScript's `undefined` and `null`.

## Declarations

| Upstream | C# | Example |
|---|---|---|
| `x?: T` field or property, `T \| undefined` | `T?` | `pokemon.ts:20` `ability?` → `string? ability` |
| field without `?` | non-nullable; a reference type is assigned in the constructor, or initialized `= null!` when TS uses `!:` | `data/species.ts:10882` `types!` |
| optional parameter `p?: T` | `T? p = null` | `getModifiedStat(stat, mod, gen?)`, `mechanics/util.ts` |
| default parameter `p = v` | `p = v` | `fullDesc(notation = '%', err = true)`, `result.ts:45` |
| default parameter before a required one | no default; every caller passes it | `isCritical = false`, `mechanics/gen56.ts:1087`, `gen789.ts:1725`, `champions.ts:1098` |
| `options: X = {}` | `X? options = null`, then `options ??= new();` as the first statement | `field.ts:21`, `field.ts:101` |

## Expressions

| Upstream | C# | Example |
|---|---|---|
| `x!` | `x!` for a reference, `.Value` for a nullable value type | `this.dynamaxLevel!`, `pokemon.ts:106` |
| `a?.b` | `a?.b` | `pokemon.ts:61` |
| `a?.m()` in a condition | `a?.m() == true` | `attacker.item?.endsWith('Berry')`, `mechanics/gen4.ts:104` |
| `x === undefined`, `x !== undefined` | `x == null`, `x != null` | `pokemon.ts:66` |
| `delete obj.p` on a typed object | `obj.p = null;` | `data/moves.ts:5595`, `data/species.ts:10916` |
| `double?` read into a `double` slot where upstream would store `undefined` | `?? double.NaN` | `data/species.ts:10903` `data.bs.sa` |

## Missing keys

`obj[k]!` asserts presence at compile time only. Where the key can be absent at run time, the port reads `GetValueOrDefault` ([Collections](collections.md)).
