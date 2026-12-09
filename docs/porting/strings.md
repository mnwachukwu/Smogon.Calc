[Contents](README.md)

# Strings

## Types

| Upstream | C# | Example |
|---|---|---|
| string literal union (`TypeName`, `Weather`, `StatID`, `'out' \| 'in'`, `'%' \| 'px'`) | `string` | `interface.ts:14-31` |
| branded name (`ID`, `AbilityName`, `ItemName`, `MoveName`, `SpeciesName`) | `string`; `as X` casts disappear | `interface.ts:2`, `:9-12` |
| `I.StatusName \| ''` | `string`, with `""` for none | `pokemon.ts:38` |

## Methods

| Upstream | C# | Example |
|---|---|---|
| `===`, `!==` on strings | `==`, `!=` (ordinal) | |
| `s.includes(t)` | `s.Contains(t, StringComparison.Ordinal)`; the `char` overload for a one-character `t` | `item.includes('ite')`, `pokemon.ts:205` |
| `s.startsWith(t)`, `s.endsWith(t)` | `StartsWith(t, StringComparison.Ordinal)`, `EndsWith(t, StringComparison.Ordinal)` (CA1310) | `mechanics/gen56.ts:915`, `mechanics/gen4.ts:104` |
| `s.indexOf(' ')` | `s.IndexOf(' ')`, the `char` overload | `items.ts:421` |
| `s.substring(a, b)` | `JS.substring(s, a, b)`: JS clamps and swaps, where `Substring` throws on `-1` | `items.ts:421`, `mechanics/util.ts:311`, `gen789.ts:626`, `champions.ts:375` |
| `s.toLowerCase()` | `s.ToLowerInvariant()` | `util.ts:5` |
| `s.split(': ')` | `s.Split(": ")` | `test/helper.ts:182`, `:190` |
| string `.sort()` with no comparator | ordinal: `Array.Sort(a, StringComparer.Ordinal)` or `JS.sort(a)` | `test/data.test.ts:19` |

## `toID`

| Upstream | C# |
|---|---|
| `toID(text: any)` (`util.ts:4-10`) | `toID(string? text)`: `JS.str(text).ToLowerInvariant()`, the `flabébé` case, then `Regex.Replace(lcase, "[^a-z0-9]+", "")` through a `private static readonly Regex` |
| `'' + undefined` | `"undefined"`, from `JS.str((string?)null)` |

## Formatting in `desc.ts`

| Upstream | C# |
|---|---|
| `toDisplay(notation, a, b, f = 1)` | `double` arithmetic; the result goes through `JS.str` when printed |
| `` `${min} - ${max}${notation}` `` | `$"{JS.str(min)} - {JS.str(max)}{notation}"` |
| `text += x` with a number | `text += JS.str(x)` |
| `` desc[`${role}Ability`] = v `` (`mechanics/util.ts:597`, `:602`) | `if (role == "defender") desc.defenderAbility = v; else desc.attackerAbility = v;`, and the same for `Item` |
