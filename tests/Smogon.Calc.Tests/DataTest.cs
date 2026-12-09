using NUnit.Framework;
using calc = Smogon.Calc.Data;
using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Tests.Jest;

namespace Smogon.Calc.Tests;

[TestFixture]
public sealed class DataTest
{
    [TestCaseSource(nameof(cases))]
    public void run(Action body) => body();

    private static IEnumerable<TestCaseData> cases() => collect(register);

    private static void register()
    {
        var pkmn = new { Generations = new Generations(Fixture.load()) };

        var gens = new int[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 };

        describe("Generations", () =>
        {
            test.skip("abilities", () =>
            {
                foreach (var gen in gens)
                {
                    var p = pkmn.Generations.get(gen).abilities.ToArray();
                    var c = new OrderedDictionary<string, I.Ability>();
                    foreach (var ability in calc.Generations.get(gen).abilities) c[ability.id] = ability;

                    expect(JS.sort(c.Values.Select(s => s.name).ToArray())).toEqual(JS.sort(p.Select(s => s.name).ToArray()));
                    foreach (var ability in p)
                    {
                        expect(c.GetValueOrDefault(ability.id)).toEqual(ability);
                        c.Remove(ability.id);
                    }
                    expect(c.Count).toBe(0);
                }
            });

            test("items", () =>
            {
                foreach (var gen in gens)
                {
                    var p = pkmn.Generations.get(gen).items.ToArray();
                    var c = new OrderedDictionary<string, I.Item>();
                    foreach (var item in calc.Generations.get(gen).items) c[item.id] = item;

                    expect(JS.sort(c.Values.Select(s => s.name).ToArray())).toEqual(JS.sort(p.Select(s => s.name).ToArray()));
                    foreach (var item in p)
                    {
                        expect(c.GetValueOrDefault(item.id)).toEqual(item);
                        c.Remove(item.id);
                    }
                    expect(c.Count).toBe(0);
                }
            });

            test("moves", () =>
            {
                foreach (var gen in gens)
                {
                    var p = pkmn.Generations.get(gen).moves.ToArray();
                    var c = new OrderedDictionary<string, I.Move>();
                    foreach (var move in calc.Generations.get(gen).moves) c[move.id] = move;

                    expect(JS.sort(c.Values.Select(s => s.name).ToArray())).toEqual(JS.sort(p.Select(s => s.name).ToArray()));
                    foreach (var move in p)
                    {
                        // Formerly toEqual, relax a bit so the calc can have properties aren't in pkmn/dex.
                        expect(c.GetValueOrDefault(move.id)).toMatchObject(move);
                        c.Remove(move.id);
                    }
                    expect(c.Count).toBe(0);
                }
            });

            test.skip("species", () =>
            {
                foreach (var gen in gens)
                {
                    var p = pkmn.Generations.get(gen).species.ToArray();
                    var c = new OrderedDictionary<string, I.Specie>();
                    foreach (var specie in calc.Generations.get(gen).species) c[specie.id] = specie;
                    expect(JS.sort(c.Values.Select(s => s.name).ToArray())).toEqual(JS.sort(p.Select(s => s.name).ToArray()));
                    foreach (var specie in p)
                    {
                        expect(c.GetValueOrDefault(specie.id)).toEqual(specie);
                        c.Remove(specie.id);
                    }
                    expect(c.Count).toBe(0);
                }
            });

            test("types", () =>
            {
                foreach (var gen in gens)
                {
                    var p = pkmn.Generations.get(gen).types.ToArray();
                    var c = new OrderedDictionary<string, I.Type>();
                    foreach (var type in calc.Generations.get(gen).types) c[type.id] = type;

                    expect(JS.sort(c.Values.Select(s => s.name).ToArray())).toEqual(JS.sort(p.Select(s => s.name).ToArray()));
                    foreach (var type in p)
                    {
                        expect(c.GetValueOrDefault(type.id)).toEqual(type);
                        c.Remove(type.id);
                    }
                    expect(c.Count).toBe(0);
                }
            });

            test("natures", () =>
            {
                foreach (var gen in gens)
                {
                    var p = pkmn.Generations.get(gen).natures.ToArray();
                    var c = new OrderedDictionary<string, I.Nature>();
                    foreach (var nature in calc.Generations.get(gen).natures) c[nature.id] = nature;

                    expect(JS.sort(c.Values.Select(s => s.name).ToArray())).toEqual(JS.sort(p.Select(s => s.name).ToArray()));
                    foreach (var nature in p)
                    {
                        expect(c.GetValueOrDefault(nature.id)).toEqual(nature);
                        c.Remove(nature.id);
                    }
                    expect(c.Count).toBe(0);
                }
            });
        });

        describe("Adaptable", () =>
        {
            test("usage", () =>
            {
                var gen = pkmn.Generations.get(5);
                var result = Calc.calculate(
                    gen,
                    new Pokemon(gen, "Gengar", new()
                    {
                        item = "Choice Specs",
                        nature = "Timid",
                        evs = new() { spa = 252 },
                        boosts = new() { spa = 1 },
                    }),
                    new Pokemon(gen, "Chansey", new()
                    {
                        item = "Eviolite",
                        nature = "Calm",
                        evs = new() { hp = 252, spd = 252 },
                    }),
                    new Move(gen, "Focus Blast")
                );
                expect(result.range()).toEqual([274, 324]);
            });
        });
    }
}
