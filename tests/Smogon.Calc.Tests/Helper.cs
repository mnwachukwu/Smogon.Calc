using static Smogon.Calc.Tests.Jest;

namespace Smogon.Calc.Tests;

internal delegate Result CalculateFn(Pokemon attacker, Pokemon defender, Move move, Field? field = null);
internal delegate Move MoveFn(string name, State.Move? options = null);
internal delegate Pokemon PokemonFn(string name, State.Pokemon? options = null);
internal delegate Field FieldFn(State.Field? field = null);
internal delegate Side SideFn(State.Side? side = null);
internal delegate void GenFn(int gen, CalculateFn calculate, PokemonFn Pokemon, MoveFn Move, FieldFn Field, SideFn Side);

internal readonly record struct GenOrRange(int from, int to, bool isPair)
{
    public static implicit operator GenOrRange(int gen)
    {
        return new GenOrRange(gen, gen, false);
    }

    public static implicit operator GenOrRange((int, int) range)
    {
        return new GenOrRange(range.Item1, range.Item2, true);
    }
}

internal sealed class ResultBreakdown
{
    public double[]? range { get; set; }
    public string? desc { get; set; }
    public string? result { get; set; }
}

internal sealed class ResultDiff : Dictionary<int, ResultBreakdown>;

internal static class Helper
{
    private static CalculateFn calc(int gen)
    {
        return (attacker, defender, move, field) => global::Smogon.Calc.Index.calculate(gen, attacker, defender, move, field);
    }

    private static MoveFn move(int gen)
    {
        return (name, options) => new Move(gen, name, options);
    }

    private static PokemonFn pokemon(int gen)
    {
        return (name, options) => new Pokemon(gen, name, options);
    }

    private static Field field(State.Field? field = null)
    {
        return new Field(field);
    }

    private static Side side(State.Side? side = null)
    {
        return new Side(side);
    }

    public static void inGen(int gen, GenFn fn)
    {
        fn(gen, calc(gen), pokemon(gen), move(gen), field, side);
    }

    public static void inGens(GenOrRange[] gens, GenFn fn)
    {
        if (gens.Length > 1 && !gens[0].isPair && !gens[1].isPair)
        {
            for (var gen = gens[0].from; gen <= gens[1].from; gen++)
            {
                inGen(gen, fn);
            }
            return;
        }
        foreach (var target in gens)
        {
            if (target.isPair)
            {
                for (var gen = target.from; gen <= target.to; gen++)
                {
                    inGen(gen, fn);
                }
            }
            else
            {
                inGen(target.from, fn);
            }
        }
    }

    public static void tests(string name, GenFn fn, string? type = null)
    {
        tests(name, 1, 9, fn, type);
    }

    public static void tests(string name, int from, GenFn fn, string? type = null)
    {
        tests(name, from, 9, fn, type);
    }

    public static void tests(string name, int from, int to, GenFn fn, string? type = null)
    {
        inGens([from, to], (gen, calculate, Pokemon, Move, Field, Side) =>
        {
            var n = $"{name} (gen {JS.str(gen)})";
            if (type == "skip")
            {
                test.skip(n, () => fn(gen, calculate, Pokemon, Move, Field, Side));
            }
            else if (type == "only")
            {
                test.only(n, () => fn(gen, calculate, Pokemon, Move, Field, Side));
            }
            else
            {
                test(n, () => fn(gen, calculate, Pokemon, Move, Field, Side));
            }
        });
    }

    public static void toMatch(this Expectation<Result> e, int gen, ResultDiff diff)
    {
        toMatch(e, gen, "%", diff);
    }

    public static void toMatch(this Expectation<Result> e, int gen, string notation, ResultDiff diff)
    {
        var received = e.actual;
        if (diff is null)
        {
            throw new InvalidOperationException("toMatch called with no diff!");
        }

        var breakdowns = diff.OrderBy(entry => JS.str(entry.Key), StringComparer.Ordinal).ToList();
        double[]? expectedRange = null;
        var expectedDesc = "";
        var expectedResult = "";
        foreach (var (g, breakdown) in breakdowns)
        {
            if (g > gen) break;
            if (breakdown.range != null) expectedRange = breakdown.range;
            if (JS.truthy(breakdown.desc)) expectedDesc = breakdown.desc;
            if (JS.truthy(breakdown.result)) expectedResult = breakdown.result;
        }

        if (!(expectedRange != null || expectedDesc != "" || expectedResult != ""))
        {
            throw new InvalidOperationException("toMatch called with empty diff: [object Object]");
        }

        if (expectedRange != null)
        {
            if (e.isNot)
            {
                expect(received.range()).not.toEqual(expectedRange);
            }
            else
            {
                expect(received.range()).toEqual(expectedRange);
            }
        }
        if (expectedDesc != "")
        {
            var r = received.fullDesc(notation).Split(": ")[0];
            if (e.isNot)
            {
                expect(r).not.toEqual(expectedDesc);
            }
            else
            {
                expect(r).toEqual(expectedDesc);
            }
        }
        if (expectedResult != "")
        {
            var post = JS.at(received.fullDesc(notation).Split(": "), 1)
                ?? throw new InvalidOperationException("Cannot read properties of undefined (reading 'split')");
            var r = $"({JS.str(JS.at(post.Split('('), 1))}";
            if (e.isNot)
            {
                expect(r).not.toEqual(expectedResult);
            }
            else
            {
                expect(r).toEqual(expectedResult);
            }
        }
    }
}
