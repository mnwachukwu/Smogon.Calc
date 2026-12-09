[Contents](README.md)

# File map

## Library, `src/Smogon.Calc/`

| Upstream | Lines | C# file | C# types |
|---|---|---|---|
| `adaptable.ts` | 12 | none | re-exports only |
| `calc.ts` | 41 | `Calc.cs` | `static class Calc` |
| `desc.ts` | 1144 | `Desc.cs` | `sealed class RawDesc`, `static class Desc` |
| `field.ts` | 132 | `Field.cs` | `class Field`, `class Side` |
| `index.ts` | 156 | `Index.cs` | `static class Index`, `partial class Pokemon`, `partial class Move` |
| `items.ts` | 424 | `Items.cs` | `static class Items` |
| `move.ts` | 295 | `Move.cs` | `partial class Move` |
| `pokemon.ts` | 238 | `Pokemon.cs` | `partial class Pokemon` |
| `result.ts` | 118 | `Result.cs` | `sealed class Damage`, `class Result` |
| `state.ts` | 84 | `State.cs` | `static class State` with four nested records |
| `stats.ts` | 252 | `Stats.cs` | `static class Stats` |
| `util.ts` | 157 | `Util.cs` | `static class Util` |
| none | | `JS.cs` | `internal static class JS` ([JS helpers](js-helpers.md)) |
| none | | `BoolOrGmax.cs` | `sealed class BoolOrGmax` ([Unions](unions.md)) |

## Mechanics, `src/Smogon.Calc/Mechanics/`

| Upstream | Lines | C# file | C# type |
|---|---|---|---|
| `mechanics/champions.ts` | 1194 | `Champions.cs` | `static class Champions` |
| `mechanics/gen12.ts` | 298 | `Gen12.cs` | `static class Gen12` |
| `mechanics/gen3.ts` | 456 | `Gen3.cs` | `static class Gen3` |
| `mechanics/gen4.ts` | 742 | `Gen4.cs` | `static class Gen4` |
| `mechanics/gen56.ts` | 1156 | `Gen56.cs` | `static class Gen56` |
| `mechanics/gen789.ts` | 1834 | `Gen789.cs` | `static class Gen789` |
| `mechanics/util.ts` | 712 | `Util.cs` | `static class Util` in `Smogon.Calc.Mechanics` |

## Data, `src/Smogon.Calc/Data/`

| Upstream | Lines | C# file | C# types |
|---|---|---|---|
| `data/interface.ts` | 177 | `Interface.cs` | namespace `Smogon.Calc.Data.Interface` ([Interfaces](interfaces.md)) |
| `data/index.ts` | 36 | `Index.cs` | `static class Generations`, nested `Generation` |
| `data/abilities.ts` | 609 | `Abilities.cs` (:568-609), `Abilities.g.cs` | `partial class Abilities`, nested `Ability` |
| `data/items.ts` | 857 | `Items.cs` (:800-857), `Items.g.cs` | `partial class Items`, nested `Item` |
| `data/moves.ts` | 5611 | `Moves.cs` (:4-44, :5501-5611), `Moves.g.cs` | `sealed class MoveData`, `partial class Moves`, nested `Move` |
| `data/natures.ts` | 65 | `Natures.cs` (:32-65), `Natures.g.cs` | `partial class Natures`, nested `Nature` |
| `data/species.ts` | 10922 | `Species.cs` (:4-23, :10858-10922), `Species.g.cs` | `sealed class SpeciesData`, `sealed class SpeciesDataBs`, `partial class Species`, nested `Specie` |
| `data/types.ts` | 480 | `Types.cs` (:436-480), `Types.g.cs` | `partial class Types`, nested `Type` |

The line ranges are the hand-ported parts. The rest of each data file is table literals and table-building code, which Node runs and the generator emits as `*.g.cs` ([Data generator](data-generator.md)).

## Tests, `tests/Smogon.Calc.Tests/`

| Upstream | Lines | C# file |
|---|---|---|
| `test/helper.ts` | 201 | `Helper.cs` |
| none | | `Jest.cs` ([The Jest layer](jest-layer.md)) |
| `test/calc.test.ts` :1-952 (`calc`, `Multi-Gen`) | 952 | `CalcTest.cs` |
| `test/calc.test.ts` :953-1970 (`Gen 1` to `Champions`) | 1018 | `CalcTest.Gens.cs` |
| `test/move.test.ts` | 13 | `MoveTest.cs` |
| `test/pokemon.test.ts` | 115 | `PokemonTest.cs` |
| `test/stats.test.ts` | 84 | `StatsTest.cs` |
| `test/utils.test.ts` | 22 | `UtilsTest.cs` |
| `test/data.test.ts` | 129 | `DataTest.cs` |
| `test/gen.ts` | 500 | `tools/gen.ts`, a verbatim copy run by Node; `Gen.cs`, the fixture reader |
| none | | `Fixtures/pkmn.json`, generated |

## Repository

```
Smogon.Calc/
  .github/workflows/          ci.yml (Build and test), data.yml (Data)
  docs/porting/               this reference
  src/Smogon.Calc/            Smogon.Calc.csproj, *.cs, Mechanics/, Data/
  tests/Directory.Build.props
  tests/Smogon.Calc.Tests/    Smogon.Calc.Tests.csproj, *.cs, Fixtures/pkmn.json
  tools/                      package.json, package-lock.json, generate-data.ts, generate-fixtures.ts, gen.ts
  Directory.Build.props, Directory.Packages.props, global.json, LICENSE, README.md, Smogon.Calc.slnx
```

Upstream's `calc/src/test/` becomes `tests/Smogon.Calc.Tests/`. Every other upstream folder keeps its shape under `src/Smogon.Calc/`.
