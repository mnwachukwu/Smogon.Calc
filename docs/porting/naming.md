[Contents](README.md)

# Naming

Every member keeps upstream's camelCase, so a C# file diffs against its TypeScript file line for line.

## Rules

| Upstream | C# |
|---|---|
| class, interface, and type names | unchanged: `Pokemon`, `RawDesc`, `MoveFlags` |
| module file `gen789.ts` | file `Gen789.cs`, class `Gen789` |
| functions, methods, fields, parameters, and locals | unchanged spelling, including `OF16`, `IVToDV`, `HPEVs`, `new_length` |
| identifier that is a C# keyword | `@` prefix: `base` → `@base` (`stats.ts:118-197`, `index.ts:123`) |
| inline object type in an interface | class named `<Owner><Member>`: `MoveZMove`, `MoveMaxMove`, `ItemNaturalGift`, `SpeciesDataBs` |
| C#-only helpers (`JS`, `Damage`, `BoolOrGmax`, the Jest layer) | camelCase members, to match |

## Collisions

These compile, but need care.

| Name | Where | Rule |
|---|---|---|
| `Util` | `Smogon.Calc.Util` and `Smogon.Calc.Mechanics.Util` | never write `Util.x`; import with `using static` and call unqualified |
| `Items` | `Smogon.Calc.Items` (root `items.ts`) and `Smogon.Calc.Data.Items` | same rule |
| `Calc` | type `Smogon.Calc.Calc` inside namespace `Smogon.Calc` | no qualified name starts `Calc.` except `Calc.calculate` |
| `Index` | `Smogon.Calc.Index` against `System.Index` | consumers write `using static Smogon.Calc.Index;` |
| `Move`, `Species`, `Type`, `Data` | interfaces in `Smogon.Calc.Data.Interface` | always reached as `I.Move` through `using I = Smogon.Calc.Data.Interface;` |
| `gen` | instance field and module-level `let gen` in `data/species.ts` (:10861, :10912) | the module one becomes `private static int buildGen` ([Hard constructs](hard-constructs.md)) |
