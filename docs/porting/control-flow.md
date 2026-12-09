[Contents](README.md)

# Control flow and errors

## `switch`

| Upstream | C# | Example |
|---|---|---|
| `switch` on strings | `switch` with `case "x":`; stacked empty cases are fine, and no upstream case falls through after a statement | `mechanics/gen3.ts:219-252` |
| `const` declared in a `case` | allowed as written | `mechanics/gen3.ts:222` |
| `break` after `return` | deleted (CS0162 is an error here) | |
| a `switch` with no `default` that falls off the end of a function | `return null;` after the `switch` | `shortForm`, `stats.ts:65-82` |

## Destructuring and tuples

| Upstream | C# | Example |
|---|---|---|
| `const [a, b] = arr` | `var (a, b) = arr;` through `JS.Deconstruct` | `desc.ts:70`, `:91`, `:111`, `:187`, `:972`, `result.ts:41` |
| `[a, b] = [b, a]` | `(a, b) = (b, a);` | `field.ts:49`, `mechanics/util.ts:220`, `:223`, `gen12.ts:80`, `gen3.ts:104`, `gen4.ts:151` |
| `[x, y] = f() as [number[], number[]]` | `(x, y) = f().matrix;` | `desc.ts:115`, `:152` |
| function returning `[A, B]` with `A` ≠ `B` | an `(A, B)` value tuple | `combine`, `desc.ts:457` |
| function returning an object literal | a named value tuple; `.t`, `.text`, and `.chance` read unchanged | `getNaturalGift` `{t, p}`, `items.ts:399-402`; `getRecovery`, `getRecoil`, `getKOChance`, `getHazards`, `getEndOfTurn`, `getHiddenPower` |
| `function f(name, [plus, minus])` | parameter `string[] stats`, then `var (plus, minus) = stats;` | `data/natures.ts:51` |

## Functions and iterators

| Upstream | C# | Example |
|---|---|---|
| nested `function` or arrow function | local function; captures work as in JS, and default parameters are allowed | `desc.ts:315`, `:320`, `:471`, `:483`, `:490`; `move.ts:72`; `stats.ts:214` |
| `*[Symbol.iterator]() { yield ... }` | `public IEnumerator<T> GetEnumerator()` with `yield return`, plus an explicit `IEnumerable.GetEnumerator()` | `data/species.ts:10871-10875` |
| `for (stat in x)` with `let stat` declared before | `foreach (var stat in ...)` | `mechanics/gen789.ts:553-554` |

## Shadowed locals

C# forbids reusing an enclosing local's name (CS0136); TypeScript allows it. The nested declaration takes the suffix `Inner`.

| Location | Nested name | Becomes |
|---|---|---|
| `desc.ts:394` (outer `:383`) | `chance` | `chanceInner` |
| `mechanics/gen12.ts:38`, `:276` (outer `:259`) | `damage` | `damageInner` |
| `mechanics/gen3.ts:55`, `:196` (outer `:164`) | `damage` | `damageInner` |
| `mechanics/gen4.ts:67` (outer `:283`) | `damage` | `damageInner` |
| `mechanics/gen4.ts:317` (outer `:226`) | `baseDamage` | `baseDamageInner` |
| `mechanics/gen56.ts:93` (outer `:365`) | `damage` | `damageInner` |
| `mechanics/gen789.ts:156` (outer `:680`) | `damage` | `damageInner` |
| `mechanics/champions.ts:105` (outer `:424`) | `damage` | `damageInner` |

## Errors and output

| Upstream | C# | Example |
|---|---|---|
| `throw new Error(msg)` | `throw new InvalidOperationException(msg)`; CA2201 forbids `Exception` | `util.ts:14`, `pokemon.ts:233`, `stats.ts:61`, `:127` |
| `console.log(msg)` | `Console.WriteLine(msg)` | `util.ts:16` |
