[Contents](README.md)

# Data classes

`Data/*.cs` holds the hand-ported half of each `data/*.ts`. The tables come from the generated half ([Generated code](generated-code.md)).

## Tables

| Rule | Upstream |
|---|---|
| the static field holding a table is declared in the hand-written file, initialized from the generated `build*()` method, and declared before the `*_BY_ID` field | |
| the `*_BY_ID` table is `private static readonly List<OrderedDictionary<string, X>>`, filled in the static constructor; `Natures` has one `OrderedDictionary<string, Nature>` | `data/species.ts:10910-10922` |
| `get(id)` returns `X_BY_ID[this.gen].GetValueOrDefault(id)` | |
| `GetEnumerator` yields `this.get(id)!` for each key of `X_BY_ID[this.gen]` | |
| `Generations.get(gen)` returns a new `Generation` on every call | `data/index.ts` |

## Nested classes

| Rule | Upstream |
|---|---|
| each nested private class implements the interface's member types exactly | `Specie.baseStats` is `I.StatsTable` |
| `data/species.ts`'s module-level `gen` is `private static int buildGen` | `:10861`, `:10912` |
| `data/items.ts` and `data/moves.ts` use a local `gen` in the static constructor | `:848`, `:5601` |
| `Type`'s constructor copies its row: `new OrderedDictionary<string, double>(typeChart[type])` | `data/types.ts:476` |

## Raw data shapes

| Class | Rule |
|---|---|
| `MoveData` | `data/moves.ts:4-44`; every member settable and nullable, except `bp` (`double`, `NaN` when absent) and `type` (`string`) |
| `SpeciesData` | `types`, `bs`, and `weightkg` required; the rest nullable |
| `SpeciesDataBs` | `hp`, `at`, `df`, `sp` are `double`; `sa`, `sd`, `sl` are `double?`, read with `?? double.NaN` (`data/species.ts:10903`) |

Generation 0's patch (`data/moves.ts`) adds 11 moves that are not on the Champions list, such as Anchor Shot. They carry no `type`, and some no `bp`, as upstream serves them. In C#, `type` reads `null` and `bp` reads `NaN`.
