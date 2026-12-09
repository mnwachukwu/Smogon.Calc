# Porting reference

How the TypeScript of `@smogon/calc` 0.12.0 maps to this C# port. Reference material, not a task record.

| | |
|---|---|
| Upstream | [smogon/damage-calc](https://github.com/smogon/damage-calc), folder `calc/` |
| Commit | `d7a69cf40616057ef40faf7623df7a628e58b535`, the `gitHead` of npm `@smogon/calc@0.12.0` |
| Scope | every file under `calc/src`, tests included |
| Line references | `calc/src`-relative at that commit, unless a path says otherwise |

The next commit, `f8a2bfb` "v0.12.0", changes only `calc/bundle`, `calc/package-lock.json`, and the version in `calc/package.json`.

## Orientation

- [Principles](principles.md): what the port keeps from upstream
- [File map](files.md): every upstream file and the C# file it became
- [Naming](naming.md): camelCase members, keywords, and name collisions
- [Modules](modules.md): modules, imports, namespaces, and static initialization

## Language mapping

- [Numbers](numbers.md)
- [`undefined`, `null`, and optional members](null.md)
- [Truthiness and logical operators](truthiness.md)
- [Strings](strings.md)
- [Unions of runtime types](unions.md): `Damage`, `BoolOrGmax`, and `multihit`
- [Interfaces](interfaces.md)
- [Classes and option bags](classes.md)
- [Collections](collections.md)
- [`extend` and `assignWithout`](extend.md)
- [Control flow and errors](control-flow.md)
- [The `JS` helpers](js-helpers.md): JavaScript behavior that C# lacks
- [Analyzers](analyzers.md): suppressed rules, and habits that satisfy the rest

## The library

- [Mechanics](mechanics.md): `Calc`, `Index`, the generation files, and `RawDesc`
- [Data classes](data-classes.md): `Data/*.cs` and the `*_BY_ID` tables
- [Data generator](data-generator.md): what `tools/generate-data.ts` reads and checks
- [Generated code](generated-code.md): the shape of `Data/*.g.cs`

## Tests

- [Test port](tests.md): Jest to NUnit, construct by construct
- [The Jest layer](jest-layer.md): how `Jest.cs` and `Helper.cs` behave
- [Data test and fixture](data-test.md): `data.test.ts`, `gen.ts`, and `pkmn.json`

## Reference

- [Hard constructs](hard-constructs.md): every construct that resists a faithful port, and its treatment
