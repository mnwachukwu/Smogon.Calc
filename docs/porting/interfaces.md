[Contents](README.md)

# Interfaces

`data/interface.ts` becomes namespace `Smogon.Calc.Data.Interface`, reached everywhere as `I`.

## The mapping

| Upstream | C# |
|---|---|
| interface implemented by classes (`Generations`, `Generation`, `Data`, `Abilities`, `Ability`, `Items`, `Item`, `Moves`, `Move`, `Species`, `Specie`, `Types`, `Type`, `Natures`, `Nature`) | C# interface, same name, read-only properties |
| `Data<NameT>` | non-generic `Data`, with `id`, `name`, and `kind` all `string` |
| collection interface with `get(id)` and `[Symbol.iterator]` | `interface X : IEnumerable<Y> { Y? get(string id); }` |
| interface used only as an object-literal shape (`MoveFlags`, `SelfOrSecondaryEffect`) | `sealed class` with `{ get; set; }` properties |
| `StatsTable<T = number>` | `sealed record StatsTable`; only `T = number` is used |
| `Partial<StatsTable> & {spc?: number}` | `sealed record PartialStatsTable`, which includes `spc` |
| `Partial<I.Specie>`, `Partial<I.Move>` | `PartialSpecie`, `PartialMove` |
| `[TypeName] \| [TypeName, TypeName]` | `string[]` |
| `{0: AbilityName \| ''}` (`interface.ts:150`) | `string[]?` of length 1; `abilities?.[0]` → `abilities?[0]`. All 1429 species entries use only key `0` |
| `Readonly<{[k: string]: V}>` | `IReadOnlyDictionary<string, V>` in the interface, `OrderedDictionary<string, V>` in the implementation |
| `[number, number]` | `double[]` of length 2 |
| a class property implementing an interface property | declared with the interface's exact type; C# has no covariant interface implementation |

## Inline object types

| Class | Members |
|---|---|
| `MoveFlags` | `contact`, `bite`, `sound`, `punch`, `bullet`, `pulse`, `slicing`, `wind`, each `double?` |
| `SelfOrSecondaryEffect` | `PartialStatsTable? boosts` |
| `MoveZMove` | `double? basePower` |
| `MoveMaxMove` | `double basePower` |
| `ItemNaturalGift` | `double basePower`, `string type` |

## Stat tables

| Type | Indexer | `keys()` |
|---|---|---|
| `StatsTable` | by stat name; `KeyNotFoundException` for any other key | `hp`, `atk`, `def`, `spa`, `spd`, `spe` |
| `PartialStatsTable` | also accepts `spc` | the non-null members, in the order `hp`, `atk`, `def`, `spa`, `spd`, `spe`, `spc` |

## Partial types

`PartialSpecie` and `PartialMove` declare every member settable and nullable. Through the interface:

| Member | Reads as |
|---|---|
| `kind`, `id`, `name`; `types`, `baseStats` (species); `type`, `flags` (moves) | the value, with `!` |
| `weightkg` (species), `basePower` (moves) | the value, or `NaN` when absent |

`Partial<T>` is shallow. `Partial<I.Specie>`'s `baseStats` is a complete `Readonly<StatsTable>` (`data/interface.ts:146`), so `PartialSpecie.baseStats` is `StatsTable?`.
