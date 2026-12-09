[Contents](README.md)

# Data test and fixture

`test/data.test.ts` compares the calculator's data with Showdown's, read through `@pkmn/dex` by `test/gen.ts`. C# cannot run `@pkmn/dex`, so Node runs `gen.ts` once and writes what it returns as a JSON fixture, which C# reads.

## Pieces

| File | Role |
|---|---|
| `tools/gen.ts` | upstream `test/gen.ts`, byte for byte; its imports are type-only, so Node's type stripping runs it as is |
| `tools/generate-fixtures.ts` | writes the fixture through `gen.ts` and `@pkmn/dex` |
| `tests/Smogon.Calc.Tests/Fixtures/pkmn.json` | the fixture, copied beside the test assembly |
| `Gen.cs` | `Fixture.load()`, and a fixture-backed `I.Generations` |
| `DataTest.cs` | `data.test.ts` |

Regenerate with `node tools/generate-fixtures.ts` after `npm ci --prefix tools`.

## Fixture scope

| Generations | Kinds |
|---|---|
| 1-9 | `items`, `moves`, `types`, `natures` |
| 5 | `species` too |

Upstream skips its `abilities` and `species` tests (`test.skip`, `data.test.ts:13`, `:64`), and the Adaptable test reads generation 5. Generation 1 has no items.

## The script

- Checks that the installed `@pkmn/dex` is `0.10.5`.
- For each generation and kind: `Array.from(gens.get(n)[kind])`, mapped through `JSON.parse(JSON.stringify(x))`.
- Writes one array element per line, to a temp file beside the target, then renames it over the target.

Format: `{"source": {"@pkmn/dex": "0.10.5", "gen.ts": "calc/src/test/gen.ts at d7a69cf"}, "gens": {"1": {"items": [...], ...}, ..., "5": {..., "species": [...]}, ...}}`.

## The reader

| Rule |
|---|
| classes implementing `I.Ability`, `I.Item`, `I.Move`, `I.Specie`, `I.Type`, and `I.Nature` are built from `JsonNode` by hand, without reflection |
| numbers are `double`; a JSON number for `multihit` becomes a boxed `double`, an array a `double[]` |
| `abilities` `{"0": x}` becomes `[x]` |
| `get(id)` looks up by each object's `id` field; iteration follows fixture order |
| `Move.self` carries only `boosts`, the one member `I.SelfOrSecondaryEffect` has |
| enumerating a kind the fixture lacks throws `NotSupportedException`; only the two skipped tests would |

## `DataTest.cs`

| Upstream | C# |
|---|---|
| `const pkmn = {Generations: new Generations(Dex)}` | `var pkmn = new { Generations = new Generations(Fixture.load()) };` |
| `calc.Generations` | through `using calc = Smogon.Calc.Data;` |
| `calculate` from `../adaptable` | `Calc.calculate`, with the `I.Generation` constructors |

`calc` reads `gen.species`, `gen.moves`, `gen.items`, `gen.types`, and `gen.natures` (`desc.ts:524`, `items.ts:400`, `stats.ts:128-130`, `mechanics/gen789.ts:462`, `:1079`). It never reads `gen.abilities`.
