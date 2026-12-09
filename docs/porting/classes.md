[Contents](README.md)

# Classes and option bags

## Fields and constructors

| Upstream | C# | Example |
|---|---|---|
| public field | auto-property `{ get; set; }` (CA1051) | `pokemon.ts:11-41` |
| `readonly` field | `{ get; }`, or `{ get; set; }` on private nested data classes that a typed `assignWithout` fills | `data/species.ts:10879-10890` |
| `private readonly gen` | `private readonly int gen;` field | `data/species.ts:10861` |
| `private static readonly X = new Set(...)` | `private static readonly HashSet<string> X = [...]` | `data/moves.ts:5558` |
| constructor option bag `Partial<State.X> & {extra}` | `State.X?`, with the extras folded into `State.X` | `pokemon.ts:46-51`, `move.ts:50-54` |
| `this.p = v` in a constructor | `this.p = v;` | |
| reassigning a parameter | allowed | `name = options.name \|\| name`, `move.ts:56` |
| `class Move extends A.Move` with a wider constructor (`index.ts:76`, `:90`) | `partial class` members in `Index.cs` ([Mechanics](mechanics.md)) | |
| JS getter | none exist; `/* get */ desc()` (`result.ts:36`) is a method | |
| overloads by signature (`test/helper.ts:84-96`) | C# overloads | |

## Calls and literals

| Upstream | C# | Example |
|---|---|---|
| rest parameter `...xs: T[]` | `params T[] xs` | `hasAbility(...abilities)`, `pokemon.ts:121` |
| spread into a rest parameter `f(...arr)` | `f(arr)` | `move.hasType(...attacker.types)`, `mechanics/gen3.ts:452` |
| `f('x', ...arr)` | `f(["x", .. arr])` | `pokemon.hasItem('Iron Ball', ...EV_ITEMS)`, `mechanics/util.ts:122` |
| object spread of an instance into options `{...kyogre, overrides}` | `((State.Pokemon)kyogre) with { overrides = ... }` | `test/calc.test.ts:1414` |
| `{hp: val, ..., ...cur}`, defaults then a partial | `cur.hp ?? val` per member | `pokemon.ts:236` |
| object literal | object initializer; target-typed `new()` where the type is known | `{boosts: {atk: 2}}` → `new() { boosts = new() { atk = 2 } }` |

## `State` option bags

`State.Pokemon`, `State.Move`, `State.Field`, and `State.Side` are `sealed record`s, so `with` works on them.

Every member is nullable. That includes `State.Field.gameType`, `attackerSide`, and `defenderSide`, which TypeScript requires: every constructor takes `Partial<State.X>`.

| Record | Extra members folded in |
|---|---|
| `State.Pokemon` | `curHP` (`pokemon.ts:47`, `index.ts:99`) |
| `State.Move` | `ability`, `item` (`move.ts:51-52`); `overrideMove` (`move.ts:53`); `species` (`index.ts:83`, unused) |

## Conversions to `State`

TypeScript passes a class instance where a `State` shape is expected (structural typing). C# uses implicit conversions instead.

| Conversion | Copies |
|---|---|
| `Pokemon` → `State.Pokemon` | `name`, `level`, `ability`, `abilityOn`, `isDynamaxed`, `dynamaxLevel`, `alliesFainted`, `boostedStat`, `item`, `gender`, `nature`, `ivs`, `evs`, `boosts` (each through the typed `extend`), `originalCurHP`, `status`, `teraType`, `toxicCounter`, and `moves`. It leaves `overrides` and `curHP` null, as a JS spread of the instance does |
| `Side` → `State.Side` | all 25 members; `Side.clone()` is `new Side(this)` through it (`field.ts:61-62`, `:130`) |

`Side.isPowerTrick` is `bool?`; every other `Side` flag is `bool`, as `field.ts:76-98` declares them.
