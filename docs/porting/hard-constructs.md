[Contents](README.md)

# Hard constructs

Every construct that resists a structure-faithful port, and its treatment.

## Types and unions

| Location | Construct | C# |
|---|---|---|
| `result.ts:7`, `:86-117`; `desc.ts:458-465` | `Damage` union and `typeof` dispatch | `Damage` class ([Unions](unions.md)) |
| `desc.ts:189` | `recoil: [number, number] \| number` | `Damage` |
| `state.ts:9`, `:30`; `desc.ts:56`, `:1066` | `boolean \| 'gmax'`, compared with `=== 'gmax'` | `BoolOrGmax` |
| `interface.ts:126`, `:130`, `:110`; `move.ts:26` | `isZ: boolean \| string`, `isMax: boolean \| 'gmax'`, `secondaries: any` | `bool?` |
| `interface.ts:134`; `move.ts:100-110` | `multihit: number \| number[]` | `object?` |
| `interface.ts:150` | `abilities: {0: AbilityName}` | one-element `string[]` |
| `data/index.ts:10`, `stats.ts:43` | anonymous-class singletons typed as interfaces | static classes; `Generations` does not implement `I.Generations` |

## Missing values

| Location | Construct | C# |
|---|---|---|
| `mechanics/util.ts:156`, `:162` | `effectiveness[type]!` on the Stellar row, which holds only `???` | `GetValueOrDefault(type, double.NaN)` ([Collections](collections.md)) |
| `move.ts:226` | `ZMOVES_TYPING[moveType]!` for a type outside the table | `GetValueOrDefault(moveType)!`, `null` |
| `stats.ts:65-82` | `shortForm`'s `switch` with no `default` falls off the end | `return null;` after the `switch` |
| [Collections](collections.md), `types[1]` rows | an out-of-range read returns `undefined` | `JS.at` |
| `data/moves.ts`, generation 0's patch | 11 moves with no `type`, and some with no `bp` | emitted as-is; `type` reads `null`, `bp` reads `NaN` |

## Objects

| Location | Construct | C# |
|---|---|---|
| `util.ts:106-157`; `pokemon.ts:53`, `move.ts:58` | jQuery deep `extend` over untyped objects, arrays merged by index | literal `object?` port, plus typed overloads ([`extend`](extend.md)) |
| `test/calc.test.ts:1414` | spreading a class instance into an option bag | implicit conversion to `State.Pokemon`, then `with` |
| `field.ts:61-62`, `:130` | `new Side(this)` and `attackerSide: this.attackerSide` pass a `Side` where `State.Side` is expected (structural typing) | implicit conversion `Side` → `State.Side` |
| `data/moves.ts:5588`, `data/species.ts:10907` | `assignWithout(this, ...)` writes arbitrary keys onto `this` | typed copies beside the private classes |
| `mechanics/util.ts:597`, `:602` | computed member name `` desc[`${role}Ability`] `` | `if`/`else` on `role` |

## Modules

| Location | Construct | C# |
|---|---|---|
| `data/species.ts:10903-10904`, `:10912` | `Specie`'s constructor reads the module-level `let gen` that the `SPECIES_BY_ID` loop increments, which collides with the instance field `gen` (:10861) | `private static int buildGen` |
| `data/items.ts:848`, `data/moves.ts:5601` | module-level `let gen` used only by the loop | a local in the static constructor |
| `index.ts:76`, `:90` | subclasses named like their base classes | `partial` classes |
| `index.ts:58`, `:67` | `Acalculate`, a browser-bundle workaround | dropped |
| `adaptable.ts`, `index.ts:143-156` | re-exports | none |
| `calc.ts:14-25` | array of functions indexed by generation | `Func<...>[]` of method groups |
| `data/*.ts` table-building code | computed at module load | generated ([Data generator](data-generator.md)) |

## Functions and syntax

| Location | Construct | C# |
|---|---|---|
| `desc.ts:315`, `:320`, `:471`, `:483`, `:490`; `move.ts:72`; `stats.ts:214` | nested functions | local functions |
| [Control flow](control-flow.md), shadowed locals | block-scoped redeclaration (CS0136) | `Inner` suffix |
| `mechanics/gen56.ts:1087`, `gen789.ts:1725`, `champions.ts:1098` | default parameter before a required one | default dropped |
| `mechanics/gen789.ts:250`, `:1693`, `:1700`, `:1706`; `champions.ts:151`, `:1074`, `:1080` | conditional expression as a statement | `if`/`else` |
| `data/natures.ts:51` | destructured parameter | array parameter, then deconstruct |
| `items.ts:378` | `gen: GenerationNum = 9` | `int gen = 9` |

## Arithmetic and iteration

| Location | Construct | C# |
|---|---|---|
| `items.ts:421`, `mechanics/util.ts:311`, `gen789.ts:626`, `champions.ts:375` | `substring(0, indexOf(' '))` with `-1` | `JS.substring` |
| `desc.ts:160` | `for...in` over an array | index loop |
| `stats.ts:218`, `:240` | `for...in` over an object literal whose order (hp, atk, def, spe, spa, spd) differs from `StatsTable` | ordered dictionary literal |
| `mechanics/gen3.ts:394`, `gen4.ts:684`, `gen789.ts:1139` | integer literal divided by integer literal | one `double` operand |
| `desc.ts:471-479` | `reduce` writes `reduced[new_length - 1]` into an empty array, where `new_length = dist.length / scaleValue` is a `double` | `new double[(int)new_length]`; `dist` indexed with `(int)JS.round(...)` |

## Upstream quirks, ported as written

| Location | Quirk |
|---|---|
| `data/items.ts:839` | `gen < 6` also subtracts 20 for generation 0 |
| `move.ts:151` | the Gen 1 high-crit list holds `'karate chop'` with a space, which never matches an ID |
| `move.ts:252-258` | `getMaxMoveName`'s sixth parameter is named `isGmax` and typed `MoveName`; `move.ts:69` passes `options.overrideMove`. Ported as `string? isGmax` |
| `desc.ts:863` | `squashMultihit` is never called; ported as a private method |

## Tests

| Location | Construct | C# |
|---|---|---|
| `test/gen.ts` | adapter over the npm package `@pkmn/dex` | run in Node to make a JSON fixture, which `Gen.cs` reads ([Data test](data-test.md)) |
| `test/helper.ts:148-201` | `expect.extend` custom matcher using `this.isNot` | extension method on `Expectation<Result>` |
| `test/data.test.ts:52-56` | `delete` on an object's own keys | none; the layer ignores null members |
