using NUnit.Framework;
using calc = Smogon.Calc.Data;
using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Mechanics.Util;
using static Smogon.Calc.Tests.Jest;

namespace Smogon.Calc.Tests;

[TestFixture]
public sealed class StatsTest
{
    [TestCaseSource(nameof(cases))]
    public void run(Action body) => body();

    private static IEnumerable<TestCaseData> cases() => collect(register);

    private static void register()
    {
        describe("Stats", () =>
        {
            test("displayStat", () =>
            {
                expect(Stats.displayStat("hp")).toBe("HP");
                expect(Stats.displayStat("atk")).toBe("Atk");
                expect(Stats.displayStat("def")).toBe("Def");
                expect(Stats.displayStat("spa")).toBe("SpA");
                expect(Stats.displayStat("spd")).toBe("SpD");
                expect(Stats.displayStat("spe")).toBe("Spe");
                expect(Stats.displayStat("spc")).toBe("Spc");
            });

            test("calcStat", () =>
            {
                I.StatsTable RBY = new()
                {
                    hp = 403,
                    atk = 298,
                    def = 298,
                    spa = 298,
                    spd = 298,
                    spe = 298,
                };
                I.StatsTable ADV = new() { hp = 404, atk = 328, def = 299, spa = 269, spd = 299, spe = 299 };
                for (var gen = 1; gen <= 9; gen++)
                {
                    foreach (var s in ADV.keys())
                    {
                        var stat = s;
                        var val = Stats.calcStat(
                            calc.Generations.get(gen),
                            stat,
                            100,
                            31,
                            252,
                            100,
                            "Adamant"
                        );
                        expect(val).toBe(gen < 3 ? RBY[stat] : ADV[stat]);
                    }
                }

                // Shedinja
                expect(Stats.calcStat(calc.Generations.get(8), "hp", 1, 31, 252, 100, "Jolly")).toBe(1);
                // no nature
                expect(Stats.calcStat(calc.Generations.get(8), "atk", 100, 31, 252, 100)).toBe(299);
            });

            test("dvs", () =>
            {
                for (var dv = 0; dv <= 15; dv++)
                {
                    expect(Stats.IVToDV(Stats.DVToIV(dv))).toBe(dv);
                }

                expect(
                    Stats.getHPDV(new()
                    {
                        atk = Stats.DVToIV(15),
                        def = Stats.DVToIV(15),
                        spc = Stats.DVToIV(15),
                        spe = Stats.DVToIV(15),
                    })
                ).toBe(15);
                expect(
                    Stats.getHPDV(new()
                    {
                        atk = Stats.DVToIV(5),
                        def = Stats.DVToIV(15),
                        spc = Stats.DVToIV(13),
                        spe = Stats.DVToIV(13),
                    })
                ).toBe(15);
                expect(
                    Stats.getHPDV(new()
                    {
                        atk = Stats.DVToIV(15),
                        def = Stats.DVToIV(3),
                        spc = Stats.DVToIV(11),
                        spe = Stats.DVToIV(10),
                    })
                ).toBe(13);
            });

            test("gen 2 modifications", () =>
            {
                expect(getModifiedStat(158, -1, calc.Generations.get(2))).toBe(104); // Snorlax after Curse
                expect(getModifiedStat(238, -1, calc.Generations.get(2))).toBe(157); // Skarmory after Curse
            });
        });
    }
}
