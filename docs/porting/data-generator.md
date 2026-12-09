[Contents](README.md)

# Data generator

`tools/generate-data.ts` runs the npm package and writes its tables as C#. The table-building code in `data/*.ts` is executed by Node, never translated.

## Running it

| | |
|---|---|
| Runtime | Node 24, with native type stripping |
| Input | npm `@smogon/calc`, exactly `0.12.0` |
| Output | `src/Smogon.Calc/Data/{Abilities,Items,Moves,Natures,Species,Types}.g.cs` |
| Commands | `npm ci --prefix tools`, then `node tools/generate-data.ts` |
| Paths | resolved from the script's own directory, never the working directory |
| Packages | exact versions in `tools/package.json`, no ranges; `tools/package-lock.json` is committed |

The `Data` workflow (`data.yml`) reruns both generators and fails on any difference from what is committed.

## What it reads

`import calc from '@smogon/calc';`. The package is CommonJS, so the default import is `module.exports`.

| Read | For |
|---|---|
| `calc.ABILITIES`, `calc.ITEMS`, `calc.MEGA_STONES`, `calc.MOVES`, `calc.NATURES`, `calc.SPECIES`, `calc.TYPE_CHART` (re-exported at `index.ts:150-155`) | the tables |
| `calc.Generations` | `BERRIES` |

These are the tables after every upstream patch, `extend`, `delete`, and filter has run, and after the `*_BY_ID` loops have changed them (`data/species.ts:10916` deletes `bs.sl`). The C# static constructors repeat those loops; on generated data, the deletion finds nothing to delete.

## `BERRIES`

`BERRIES` (`data/items.ts:720`) is not exported, so the generator rebuilds it from `calc.Generations.get(g).items` for g = 0..9:

- For each item with `naturalGift`: `t = naturalGift.type`, and `p = naturalGift.basePower + (g < 6 ? 20 : 0)`, inverting `data/items.ts:839`. Generation 0 is below 6.
- Every generation must agree on each berry, or the script fails.
- A berry in no generation's `ITEMS` list cannot be recovered, and changes nothing.

## Checks, all fatal

| Check |
|---|
| the installed `@smogon/calc/package.json` has `version` `0.12.0` |
| `gitHead`, when present, equals `d7a69cf40616057ef40faf7623df7a628e58b535`; the published package carries none, so the script prints a notice |
| every per-generation array has 10 entries, in the order CHAMPIONS, RBY, GSC, ADV, DPP, BW, XY, SM, SS, SV |
| every key of a `MoveData` or `SpeciesData` object is a declared member, and every value has the declared type |
| `SpeciesData` has `types`, `bs`, and `weightkg`; `MoveData` requires no member ([Data classes](data-classes.md)) |
| every number is finite |
| no object key matches `^\d+$`, which JS would iterate first |

## Not translated

Node runs this code; its results are what the generator emits:

- `data/species.ts`: `removeAttr` and every patch, `delete`, the `TOTEM_SIZED` loop (:8714), and the `CHAMPIONS` filter (:10849)
- `data/moves.ts`: patches and the `LGPE_MOVES` loop (:4156)
- `data/items.ts`: list building (`concat`, `filter`, `push`, the TR loop, `GEN_6_MEGA_STONES`, `ZA_MEGA_STONES`, `Object.assign`)
- `data/abilities.ts`: list building
- `data/types.ts`: the `extend` chain
- `data/natures.ts`: the `NATURES` literal
