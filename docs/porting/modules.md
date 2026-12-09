[Contents](README.md)

# Modules

## Module to type

| Upstream | C# |
|---|---|
| module that exports a class or singleton named like the file (`pokemon.ts`, `move.ts`, `result.ts`, `stats.ts`, `field.ts`, `data/*.ts`) | that type; every other module member becomes a static member of it |
| any other module (`util.ts`, `desc.ts`, `items.ts`, `calc.ts`, `index.ts`, `mechanics/*.ts`) | `static class` named for the file; its other exported classes and interfaces are top-level types in the same file |
| `data/index.ts` | `static class Generations` in `Data/Index.cs`, its only export |
| `export const X = new (class {...})()` (`stats.ts:43`, `data/index.ts:10`) | `static class X`; `this.m(...)` inside it becomes `m(...)` |

## Members

| Upstream | C# |
|---|---|
| non-exported class (`Specie`, data `Move`, `Item`, `Ability`, `Type`, `Nature`, `Generation`) | `private sealed class` nested in the module's type |
| non-exported function or constant | `private static` |
| exported function or constant | `public static` |
| top-level statements (the `*_BY_ID` loops) | the type's static constructor, in upstream order |

## Imports and exports

| Upstream | C# |
|---|---|
| `import {a} from './x'` | `using static <type of x>;` at the top of the file, before `namespace` |
| `import type * as I from './data/interface'` | `using I = Smogon.Calc.Data.Interface;` |
| `import type {X}` of a class | nothing; the class is in scope by namespace |
| `export {X} from './y'` (`index.ts:143-156`, `adaptable.ts`) | nothing; C# has no re-exports |

## Namespaces

`Smogon.Calc` for root files, then `Smogon.Calc.Mechanics`, `Smogon.Calc.Data`, `Smogon.Calc.Data.Interface`, and `Smogon.Calc.Tests`. Every file uses a file-scoped `namespace` declaration.

## Static initialization

Static field initializers run in textual order within one file, and in an undefined order across `partial` files. Generated partials therefore hold methods only, never static fields ([Generated code](generated-code.md)).
