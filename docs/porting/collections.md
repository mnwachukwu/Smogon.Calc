[Contents](README.md)

# Collections

## Maps and sets

| Upstream | C# | Example |
|---|---|---|
| object used as a map, read in iteration order | `OrderedDictionary<string, V>` | `SPECIES_BY_ID`, `data/species.ts:10910` |
| `Map<K, V>` | `OrderedDictionary<K, V>`; `set` → indexer, `get` → `GetValueOrDefault`, `delete` → `Remove`, `size` → `Count` | `test/data.test.ts:16-24` |
| `Set<string>` used for membership | `HashSet<string>`; `has` → `Contains` | `items.ts:121-292` |

## Reading a key

| Upstream | C# | Example |
|---|---|---|
| `obj[k]` that may be missing | `GetValueOrDefault(k)` | `MEGA_STONES[name]`, `data/items.ts:834` |
| `obj[k]` known present | indexer | |
| `obj[k]!` where the key can be absent at run time | `GetValueOrDefault(k, <what JS's undefined becomes at the use>)`; `!` is a compile-time assertion only | `effectiveness[type]!` → `GetValueOrDefault(type, double.NaN)`, because the Stellar row holds only `???` (`mechanics/util.ts:156`); `ZMOVES_TYPING[moveType]!` → `GetValueOrDefault(moveType)!` (`move.ts:226`) |
| `const x = map[k]; if (x)` | `if (map.TryGetValue(k, out var x))` | `BERRIES[name]`, `data/items.ts:835-836` |

## Iteration

| Upstream | C# | Example |
|---|---|---|
| `for (const k in obj)` on a map | `foreach (var k in obj.Keys)` | `data/natures.ts:62` |
| `for (stat in table)` on a `StatsTable` | `foreach (var stat in table.keys())`, in the order hp, atk, def, spa, spd, spe | `mechanics/gen789.ts:554`, `test/pokemon.test.ts:23` |
| `for (const s in {hp, atk, def, spe, spa, spd})` | an `OrderedDictionary<string, double>` literal in that order, not `StatsTable` order | `stats.ts:218`, `:240` |
| `for (const j in array)` | `for (var j = 0; j < array.Length; j++)` | `desc.ts:160` |
| `for (const x of arr)` | `foreach (var x in arr)` | |
| `for (const [a, b] of pairs)` | `foreach (var (a, b) in pairs)` over `(A, B)[]` | `mechanics/util.ts:79-81` |
| `Object.keys`, `Object.values`, `Object.entries` | `.Keys`, `.Values`, `foreach (var (k, v) in d)` | `mechanics/gen789.ts:1081` |

## Arrays

| Upstream | C# | Example |
|---|---|---|
| `const a = []`, then `a[i] = x` over a loop of known count | `var a = new double[count];` | `mechanics/gen12.ts:259-270`, `gen789.ts:680-684` |
| `const a = []`, then `a.push(x)` | `var a = new List<double>();`, with `.ToArray()` where an array is stored | `calculateFinalModsSMSSSV`, `gen789.ts:1729` |
| `[...]` literal | collection expression `[...]` with a target type | |
| `a.slice()` | `[.. a]` | `pokemon.ts:174` |
| `a.concat(b)` | `[.. a, .. b]` | |
| `a.map(f)`, `a.filter(f)`, `a.flatMap(f)` | `.Select(f).ToArray()`, `.Where(f).ToArray()`, `.SelectMany(f).ToArray()` | `desc.ts:484` |
| `a.sort((x, y) => x - y)` on numbers | `Array.Sort(a)` as a statement | `desc.ts:484` |
| `a.length` | `.Length` on arrays, `.Count` on lists, never LINQ `Count()` | |
| `a[a.length - 1]` | the same, never `Last()` (CA1826) | `result.ts:117` |
| `a.join(s)` | `string.Join(s, a)` | `desc.ts` `serializeText` |
| `types[1]` past the end | `JS.at(types, 1)`, which returns `null` where JS returns `undefined` | `defender.types[1]`: `mechanics/gen12.ts:73`, `:192-193`; `gen3.ts:97`; `gen4.ts:144`, `:168`; `gen56.ts:198-199`, `:218`; `gen789.ts:293-294`, `:403`, `:407`, `:443`, `:1129`, `:1132`; `champions.ts:244`, `:248`; `desc.ts:529`, `:539` |

## `includes` and `indexOf`

| Upstream | C# | Example |
|---|---|---|
| `[...literal].includes(x)` | `JS.includes(["a", "b"], x)`; the array may hold `null` | `['allAdjacent', 'allAdjacentFoes'].includes(move.target)`, `mechanics/gen789.ts:1676-1677`; `[attacker.gender, defender.gender].includes('N')` |
| `arr.includes(x)` on a variable | `arr.Contains(x)` | `abilities.includes(this.ability)`, `pokemon.ts:122` |
| `arr.indexOf(x)` | `Array.IndexOf(arr, x)` | `mechanics/gen12.ts:76-77` |
| `s.includes(t)` on a string | [Strings](strings.md) | |
