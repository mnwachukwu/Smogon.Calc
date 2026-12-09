using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Util;

namespace Smogon.Calc;

public static class Stats
{
    private static readonly string[] RBY = ["hp", "atk", "def", "spc", "spe"];
    private static readonly string[] GSC = ["hp", "atk", "def", "spa", "spd", "spe"];
    private static readonly string[] ADV = GSC;
    private static readonly string[] DPP = GSC;
    private static readonly string[] BW = GSC;
    private static readonly string[] XY = GSC;
    private static readonly string[] SM = GSC;
    private static readonly string[] SS = GSC;
    private static readonly string[] SV = GSC;

    public static readonly string[][] STATS =
        [[], RBY, GSC, ADV, DPP, BW, XY, SM, SS, SV];

    private static readonly string[] HP_TYPES =
    [
        "Fighting", "Flying", "Poison", "Ground", "Rock", "Bug", "Ghost", "Steel",
        "Fire", "Water", "Grass", "Electric", "Psychic", "Ice", "Dragon", "Dark",
    ];

    private static readonly OrderedDictionary<string, (I.PartialStatsTable ivs, I.PartialStatsTable dvs)> HP = new()
    {
        ["Bug"] = (new() { atk = 30, def = 30, spd = 30 }, new() { atk = 13, def = 13 }),
        ["Dark"] = (new(), new()),
        ["Dragon"] = (new() { atk = 30 }, new() { def = 14 }),
        ["Electric"] = (new() { spa = 30 }, new() { atk = 14 }),
        ["Fighting"] = (new() { def = 30, spa = 30, spd = 30, spe = 30 }, new() { atk = 12, def = 12 }),
        ["Fire"] = (new() { atk = 30, spa = 30, spe = 30 }, new() { atk = 14, def = 12 }),
        ["Flying"] = (new() { hp = 30, atk = 30, def = 30, spa = 30, spd = 30 }, new() { atk = 12, def = 13 }),
        ["Ghost"] = (new() { def = 30, spd = 30 }, new() { atk = 13, def = 14 }),
        ["Grass"] = (new() { atk = 30, spa = 30 }, new() { atk = 14, def = 14 }),
        ["Ground"] = (new() { spa = 30, spd = 30 }, new() { atk = 12 }),
        ["Ice"] = (new() { atk = 30, def = 30 }, new() { def = 13 }),
        ["Poison"] = (new() { def = 30, spa = 30, spd = 30 }, new() { atk = 12, def = 14 }),
        ["Psychic"] = (new() { atk = 30, spe = 30 }, new() { def = 12 }),
        ["Rock"] = (new() { def = 30, spd = 30, spe = 30 }, new() { atk = 13, def = 12 }),
        ["Steel"] = (new() { spd = 30 }, new() { atk = 13 }),
        ["Water"] = (new() { atk = 30, def = 30, spa = 30 }, new() { atk = 14, def = 13 }),
    };

    public static string displayStat(string stat)
    {
        switch (stat)
        {
            case "hp":
                return "HP";
            case "atk":
                return "Atk";
            case "def":
                return "Def";
            case "spa":
                return "SpA";
            case "spd":
                return "SpD";
            case "spe":
                return "Spe";
            case "spc":
                return "Spc";
            default:
                throw new InvalidOperationException($"unknown stat {stat}");
        }
    }

    public static string? shortForm(string stat)
    {
        switch (stat)
        {
            case "hp":
                return "hp";
            case "atk":
                return "at";
            case "def":
                return "df";
            case "spa":
                return "sa";
            case "spd":
                return "sd";
            case "spe":
                return "sp";
            case "spc":
                return "sl";
        }
        return null;
    }

    public static double getHPDV(I.PartialStatsTable ivs)
    {
        return (
            (IVToDV(ivs.atk!.Value) % 2) * 8 +
            (IVToDV(ivs.def!.Value) % 2) * 4 +
            (IVToDV(ivs.spe!.Value) % 2) * 2 +
            (IVToDV(ivs.spc!.Value) % 2)
        );
    }

    public static double IVToDV(double iv)
    {
        return Math.Floor(iv / 2);
    }

    public static double DVToIV(double dv)
    {
        return dv * 2;
    }

    public static double EVToStatEXP(double ev)
    {
        return (ev - 1) * (ev - 1) + 1;
    }

    public static double StatEXPToEv(double statexp)
    {
        return Math.Floor((Math.Sqrt(statexp - 1) + 1) / 4) * 4;
    }

    public static I.PartialStatsTable DVsToIVs(I.PartialStatsTable dvs)
    {
        var ivs = new I.PartialStatsTable();
        foreach (var dv in dvs.keys())
        {
            ivs[dv] = Stats.DVToIV(dvs[dv]!.Value);
        }
        return ivs;
    }

    public static double calcStat(
        I.Generation gen,
        string stat,
        double @base,
        double iv,
        double ev,
        double level,
        string? nature = null
    )
    {
        if (gen.num < 0 || gen.num > 9) throw new InvalidOperationException($"Invalid generation {JS.str(gen.num)}");
        if (gen.num == 0) return calcStatChampions(gen.natures, stat, @base, ev, nature);
        if (gen.num < 3) return calcStatRBY(stat, @base, iv, ev, level);
        return calcStatADV(gen.natures, stat, @base, iv, ev, level, nature);
    }

    public static double calcStatChampions(
        I.Natures natures,
        string stat,
        double @base,
        double sp,
        string? nature = null
    )
    {
        if (stat == "hp")
        {
            return @base == 1
                ? @base
                : @base + sp + 75;
        }
        string?[] mods = [null, null];
        if (JS.truthy(nature))
        {
            var nat = natures.get(toID(nature));
            mods = [nat?.plus, nat?.minus];
        }
        var n =
            mods[0] == stat && mods[1] == stat
                ? 1
                : mods[0] == stat
                    ? 1.1
                    : mods[1] == stat
                        ? 0.9
                        : 1;
        return Math.Floor(n * (@base + sp + 20));
    }

    public static double calcStatADV(
        I.Natures natures,
        string stat,
        double @base,
        double iv,
        double ev,
        double level,
        string? nature = null
    )
    {
        if (stat == "hp")
        {
            return @base == 1
                ? @base
                : Math.Floor(((@base * 2 + iv + Math.Floor(ev / 4)) * level) / 100) + level + 10;
        }
        else
        {
            string?[] mods = [null, null];
            if (JS.truthy(nature))
            {
                var nat = natures.get(toID(nature));
                mods = [nat?.plus, nat?.minus];
            }
            var n =
                mods[0] == stat && mods[1] == stat
                    ? 1
                    : mods[0] == stat
                        ? 1.1
                        : mods[1] == stat
                            ? 0.9
                            : 1;

            return Math.Floor((Math.Floor(((@base * 2 + iv + Math.Floor(ev / 4)) * level) / 100) + 5) * n);
        }
    }

    public static double calcStatRBY(string stat, double @base, double iv, double ev, double level)
    {
        return calcStatRBYFromDV(stat, @base, IVToDV(iv), EVToStatEXP(ev), level);
    }

    public static double calcStatRBYFromDV(string stat, double @base, double dv, double statexp, double level)
    {
        if (stat == "hp")
        {
            return Math.Floor((((@base + dv) * 2 + Math.Floor((Math.Sqrt(statexp - 1) + 1) / 4)) *
            level) / 100) + level + 10;
        }
        else
        {
            return Math.Floor((((@base + dv) * 2 + Math.Floor((Math.Sqrt(statexp - 1) + 1) / 4)) *
            level) / 100) + 5;
        }
    }

    public static I.PartialStatsTable? getHiddenPowerIVs(I.Generation gen, string hpType)
    {
        if (!HP.TryGetValue(hpType, out var hp)) return null;
        return gen.num == 2 ? Stats.DVsToIVs(hp.dvs) : hp.ivs;
    }

    public static (string type, double power) getHiddenPower(I.Generation gen, I.StatsTable ivs)
    {
        double tr(double num, double bits = 0)
        {
            if (JS.truthy(bits)) return JS.toUint32(num) % Math.Pow(2, bits);
            return JS.toUint32(num);
        }
        var stats = new OrderedDictionary<string, double>
        {
            ["hp"] = 31,
            ["atk"] = 31,
            ["def"] = 31,
            ["spe"] = 31,
            ["spa"] = 31,
            ["spd"] = 31,
        };
        if (gen.num <= 2)
        {
            // Gen 2 specific Hidden Power check. IVs are still treated 0-31 so we get them 0-15
            var atkDV = tr(ivs.atk / 2);
            var defDV = tr(ivs.def / 2);
            var speDV = tr(ivs.spe / 2);
            var spcDV = tr(ivs.spa / 2);
            return (
                HP_TYPES[(int)(4 * (atkDV % 4) + (defDV % 4))],
                tr(
                    (5 * ((JS.toInt32(spcDV) >> 3) +
                        (2 * (JS.toInt32(speDV) >> 3)) +
                        (4 * (JS.toInt32(defDV) >> 3)) +
                        (8 * (JS.toInt32(atkDV) >> 3))) +
                        (spcDV % 4)) / 2 + 31
                )
            );
        }
        else
        {
            // Hidden Power check for Gen 3 onwards
            double hpTypeX = 0;
            double hpPowerX = 0;
            double i = 1;
            foreach (var s in stats.Keys)
            {
                hpTypeX += i * (ivs[s] % 2);
                hpPowerX += i * (tr(ivs[s] / 2) % 2);
                i *= 2;
            }
            return (
                HP_TYPES[(int)tr(hpTypeX * 15 / 63)],
                // After Gen 6, Hidden Power is always 60 base power
                (JS.truthy(gen.num) && gen.num < 6) ? tr(hpPowerX * 40 / 63) + 30 : 60
            );
        }
    }
}
