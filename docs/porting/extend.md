[Contents](README.md)

# `extend` and `assignWithout`

`util.ts:106-157` is jQuery's deep `extend` over untyped objects. The port keeps a literal copy for untyped data, and adds typed overloads for the call sites that merge typed objects.

## Call sites

| Upstream | C# | Example |
|---|---|---|
| `extend(true, {}, gen.species.get(id), options.overrides)` | the typed overload over `PartialSpecie` | `pokemon.ts:53` |
| `extend(true, {name}, gen.moves.get(id), options.overrides)` | `extend(true, new I.PartialMove { name = name }, ...)` | `move.ts:58` |
| `extend(true, {}, maxMove, {name, basePower, category})` | `extend(true, new I.PartialMove(), maxMove, new I.PartialMove { ... })` | `move.ts:83`, `:93` |
| `extend(true, {}, this.ivs)` | `extend(true, new I.PartialStatsTable(), this.ivs)` | `pokemon.ts:167-169` |
| `overrides: this.species` | `overrides = extend(true, new I.PartialSpecie(), this.species)`: a deep copy where upstream passes the reference; the constructor deep-copies again, so the result is the same | `pokemon.ts:175` |
| `extend` on arbitrary objects | the literal `extend(params object?[] args)` over `IDictionary<string, object?>` and `IList<object?>` | `test/utils.test.ts:8-16` |
| `assignWithout(cur, current, SPC)` | the typed overload over `PartialStatsTable` | `pokemon.ts:227` |
| `assignWithout(this, data, EXCLUDE)` | a typed `private static` overload beside the private class it fills | `data/species.ts:10907`, `data/moves.ts:5588` |
| `Object.assign({}, A, B)` | generated | `MEGA_STONES`, `data/items.ts:800` |

## Semantics

Every overload follows jQuery's deep extend:

- Sources apply left to right.
- A `null` source, or a `null` member of a source, is skipped. C# `null` stands for both `undefined` and `null` ([`undefined`, `null`](null.md)), so this is `copy !== undefined`.
- A nested object merges key by key into a fresh object.
- An array merges index by index into a fresh array as long as the longer of the two: `['Grass','Poison']` extended with `['Fire']` is `['Fire','Poison']`.
- Value types and strings copy.

Nested results never alias a source, so `move.flags.contact = 0` cannot reach the data tables. Every upstream call passes a fresh target, so a fresh nested object gives the same result as JS merging into the target's own.

## Overloads

| Overload | Rule |
|---|---|
| `extend(params object?[])` | literal port: a leading `bool` is `deep`; a plain object is an `IDictionary<string, object?>`, an array an `IList<object?>`; new objects are `OrderedDictionary<string, object?>`, new arrays `List<object?>`; returns the target |
| `extend(bool, PartialSpecie, Specie?, PartialSpecie?)` | deep-merges `baseStats`, `types`, `abilities`, and `otherFormes` |
| `extend(bool, PartialMove, Move?, PartialMove?)` | deep-merges `flags`, `self` (and its `boosts`), `zMove`, `maxMove`, `recoil`, `drain`, and `multihit` when both sides are `double[]` |
| `extend(bool, PartialStatsTable, StatsTable)` | copies the six stats |
| any typed overload with `deep == false` | assigns references |
| `assignWithout(PartialStatsTable, PartialStatsTable, ISet<string>)` | copies each non-null member of `b` whose name is not in `exclude` |
| `isFunction`, `isWindow`, `getType`, `isPlainObject` | ported as `private static` over `object?`; `getType` returns `"null"` for both `undefined` and `null`, and no caller compares against either |
