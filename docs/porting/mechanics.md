[Contents](README.md)

# Mechanics

## `Calc`

`calc.ts:14-25`'s array of functions is a `Func<I.Generation, Pokemon, Pokemon, Move, Field, Result>[]` of method groups, indexed by `gen.num`:

| Index | Generation | Method |
|---|---|---|
| 0 | Champions | `calculateChampions` |
| 1, 2 | RBY, GSC | `calculateRBYGSC` |
| 3 | ADV | `calculateADV` |
| 4 | DPP | `calculateDPP` |
| 5, 6 | BW, XY | `calculateBWXY` |
| 7, 8, 9 | SM, SS, SV | `calculateSMSSSV` |

## `Index`

| Upstream | C# |
|---|---|
| functions taking `GenerationNum \| Generation` | two overloads, `int` and `I.Generation` |
| `class Pokemon extends A.Pokemon`, `class Move extends A.Move` (`index.ts:76`, `:90`) | `partial class` members: the `int` constructors, and `getForme(int, ...)` |
| `Acalculate` (`index.ts:58`, `:67`) | none; a browser-bundle workaround |

`Index` calls `Calc.calculate` qualified, because its own `calculate` hides the `using static` import.

## Generation files

| Rule | |
|---|---|
| entry point | `(I.Generation gen, Pokemon attacker, Pokemon defender, Move move, Field field)` returns `Result` |
| `calculateBPMods*`, `calculateAtMods*`, `calculateDfMods*`, `calculateFinalMods*` in `Gen56`, `Gen789`, and `Champions` | return `List<double>` |
| `calculateBPModsADV` (`mechanics/gen3.ts:257`), `calculateFinalModsADV` (`:379`), `calculateBPModsDPP` (`mechanics/gen4.ts:451`), `calculateFinalModsDPP` (`:674`) | return `double` |
| every other helper | returns `double` |
| parameters | upstream order and names; `hasAteAbilityTypeChange` is `bool`, `turnOrder` is `string`, `hit` and `hitCount` are `double` |

## Type effectiveness

Every read of a type chart row is `effectiveness.GetValueOrDefault(type, double.NaN)`. The Stellar row holds only `???`, so JS reads `undefined` there; every use multiplies it or compares it to 0, where `undefined` and NaN behave alike.

## `RawDesc`

`desc.ts:11-56`, member for member and in order.

| Upstream type | C# |
|---|---|
| strings and string unions | `string?` |
| numbers | `double?` |
| booleans | `bool?` |
| `attackerName`, `defenderName`, `moveName` | `required string` |
| `isDefenderDynamaxed` | `BoolOrGmax?` |
