[Contents](README.md)

# The Jest layer

`Jest.cs` and `Helper.cs` in `tests/Smogon.Calc.Tests/`.

## Registration

A fixture's `register()` runs once, inside `collect`. `describe` and `test` record cases rather than run them; NUnit runs each case through `[TestCaseSource]`.

| Member | Behavior |
|---|---|
| `describe(name, fn)` | runs `fn` immediately, nesting the name |
| `test`, `it` | register a case |
| `test.skip` | registers the case with `.Ignore("test.skip upstream")` |
| `test.only` | registers normally |
| `collect(register)` | runs `register`; joins `describe` names with single spaces, as Jest's full test name does; returns `new TestCaseData(fn).SetName(fullName)`; a repeated name gets ` #2`, ` #3` |

A `describe` body runs during `collect`, so an `expect` placed directly in it runs at test discovery, as Jest runs it at collection. Upstream has such blocks under Champions Mega Sol (`test/calc.test.ts:1857-1918`).

## Matchers

| Matcher | Behavior |
|---|---|
| `toBe` | numbers and `bool` by `Object.is` (NaN equals NaN; +0 differs from -0); strings ordinal; anything else by reference |
| `toEqual` | recursive, as Jest's `toEqual`: numbers by `Object.is`; strings ordinal; `IList` element by element; dictionaries by key, ignoring null values; `Damage` by its active shape; other objects by the public non-indexer properties of the declared type (for an interface, of it and every interface it extends), ignoring a null on both sides |
| `toMatchObject` | as `toEqual`, but only the expected side's non-null members are checked, recursively; arrays must match in length |
| `not` | negates the next matcher |
| `toBeUndefined`, `toBeDefined` | `actual is null`, and its negation |
| failure | `Assert.Fail` with the matcher, the expected value, and the received value |

## Helpers from `test/helper.ts`

| Member | Behavior |
|---|---|
| `inGen(gen, fn)` | calls `fn` with `gen`; `calculate`, `Pokemon`, and `Move` bound to `gen`; and the `Field` and `Side` factories |
| `inGens(gens, fn)` | `test/helper.ts:62-82`: when `gens[0]` and `gens[1]` are both plain numbers, the range `gens[0]..gens[1]`; otherwise each element, with a pair as a range |
| `GenOrRange` | an `int` or an `(int, int)` pair, by implicit conversion |
| `tests(name, fn)`, `tests(name, from, fn)`, `tests(name, from, to, fn)` | the overloads of `tests(...args)`; `from` defaults to 1, `to` to 9 |
| `toMatch(gen, diff)`, `toMatch(gen, notation, diff)` | `test/helper.ts:148-201`; entries in ascending generation order; under `.not`, each inner `expect` is negated (`:175-196`); a missing `post.split('(')[1]` reads as `undefined`, so the result string is `(undefined` |
