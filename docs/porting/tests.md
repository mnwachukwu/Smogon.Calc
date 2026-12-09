[Contents](README.md)

# Test port

Upstream's Jest files keep their shape. A thin layer over NUnit 4 ([The Jest layer](jest-layer.md)) lets `describe`, `test`, and `expect(...).toBe(...)` read as they do upstream.

## Structure

| Jest | C# |
|---|---|
| `describe(name, fn)` | `describe(name, () => { ... })` |
| `test(name, fn)`, `it(name, fn)` | the same |
| `test.skip(name, fn)` | `test.skip(name, () => { ... })`; NUnit reports it ignored (`test/data.test.ts:13`, `:64`) |
| `inGen(n, ({gen, calculate, Pokemon, Move}) => ...)` | `inGen(n, (gen, calculate, Pokemon, Move, _, _) => ...)`; names not destructured upstream become `_` |
| `inGens([4, 7], fn)` | `inGens([4, 7], fn)` |
| `inGens([0, [8, 9]], fn)` | `inGens([0, (8, 9)], fn)` (`test/calc.test.ts:901`, `:936`) |
| `tests('Comet Punch', fn)` | `tests("Comet Punch", fn)` (`test/calc.test.ts:45`) |
| `Pokemon('Snorlax', {...})` inside a callback | `Pokemon("Snorlax", new() { ... })`, the delegate parameter |
| `new Pokemon(7, 'Gengar')` outside a callback | `new Pokemon(7, "Gengar")` |
| a local `function testBP(...)` | a local function |

A callback parameter named `Pokemon`, `Move`, or `Field` hides the class inside that lambda. Reach the class there as `global::Smogon.Calc.Pokemon`.

## Assertions

| Jest | C# |
|---|---|
| `expect(x).toBe(v)` | the same |
| `expect(x).toEqual(v)` | the same; `[a, b]` becomes a collection expression, `{hp: 261, ...}` becomes `new() { hp = 261, ... }` |
| `expect(x).not.toEqual(v)` | the same |
| `toBeUndefined()`, `toBeDefined()` | the same |
| `toBeGreaterThan`, `toBeLessThan`, `toBeGreaterThanOrEqual` | the same |
| `toMatchObject(v)` | the same (`test/data.test.ts:57`) |
| `toMatch(gen, {1: {...}})` | `toMatch(gen, new() { [1] = new() { range = [108, 129], desc = "...", result = "..." } })` (`test/calc.test.ts:46`) |
| `expect(result.damage).toBe(50)` | `expect(result.damage.number).toBe(50)` |
| `expect(recoil.recoil).toEqual([24, 28.3])` | `expect(recoil.recoil.array).toEqual([24, 28.3])` (`test/calc.test.ts:1284`) |

## Values

| Jest | C# |
|---|---|
| `{...kyogre, overrides: {...}}` | `((State.Pokemon)kyogre) with { overrides = new() { ... } }` (`test/calc.test.ts:1414`) |
| `for (stat in p.ivs)` | `foreach (var stat in p.ivs.keys())` (`test/pokemon.test.ts:23`) |
| `` `Immunity (gen ${gen})` `` | `$"Immunity (gen {JS.str(gen)})"` |
| `.map(s => s.name).sort()` | `JS.sort(x.Select(s => s.name).ToArray())` |
| `weather: undefined` | `weather = null` |
| deleting `undefined` members before `toMatchObject` (`test/data.test.ts:52-56`) | nothing; the layer ignores null expected members |

## A test class

```csharp
using static Smogon.Calc.Tests.Jest;
using static Smogon.Calc.Tests.Helper;

namespace Smogon.Calc.Tests;

[TestFixture]
public sealed class MoveTest
{
    [TestCaseSource(nameof(cases))]
    public void run(Action body) => body();

    private static IEnumerable<TestCaseData> cases() => collect(register);

    private static void register()
    {
        describe("Move", () =>
        {
            test("clone", () =>
            {
                var m = new Move(7, "Blizzard", new() { useZ = true });
                expect(m.name).toBe("Subzero Slammer");
                expect(m.bp).toBe(185);
            });
        });
    }
}
```

`CalcTest` is one `partial` class in two files:

| File | Holds |
|---|---|
| `CalcTest.cs` | `run`, `cases`, `register() => describe("calc", () => { multiGen(); gens(); })`, and `multiGen()` with `test/calc.test.ts:7-952` |
| `CalcTest.Gens.cs` | `gens()` with `test/calc.test.ts:953-1969` |

## `utils.test.ts`

Objects are `OrderedDictionary<string, object?>` with `double` values. `extend(true, new OrderedDictionary<string, object?>(), obj1)` calls the literal `extend` ([`extend`](extend.md)).
