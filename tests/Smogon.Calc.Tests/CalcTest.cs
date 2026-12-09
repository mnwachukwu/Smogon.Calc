using NUnit.Framework;
using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Tests.Helper;
using static Smogon.Calc.Tests.Jest;

namespace Smogon.Calc.Tests;

[TestFixture]
public sealed partial class CalcTest
{
    [TestCaseSource(nameof(cases))]
    public void run(Action body) => body();

    private static IEnumerable<TestCaseData> cases() => collect(register);

    private static void register() => describe("calc", () =>
    {
        multiGen();
        gens();
    });

    private static void multiGen()
    {
        describe("Multi-Gen", () =>
        {
            inGens([4, 7], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Grass Knot (gen {JS.str(gen)})", () =>
                {
                    var result = calculate(Pokemon("Groudon"), Pokemon("Groudon"), Move("Grass Knot"));
                    expect(result.range()).toEqual([190, 224]);
                });
            });

            inGens([4, 7], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Arceus Plate (gen {JS.str(gen)})", () =>
                {
                    var result = calculate(
                        Pokemon("Arceus", new() { item = "Meadow Plate" }),
                        Pokemon("Blastoise"),
                        Move("Judgment")
                    );
                    expect(result.range()).toEqual([194, 230]);
                    expect(result.desc()).toBe(
                        "0 SpA Meadow Plate Arceus Judgment vs. 0 HP / 0 SpD Blastoise: 194-230 (64.8 - 76.9%) -- guaranteed 2HKO"
                    );
                });
            });

            inGens([1, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Night Shade / Seismic Toss (gen {JS.str(gen)})", () =>
                {
                    var mew = Pokemon("Mew", new() { level = 50 });
                    var vulpix = Pokemon("Vulpix");
                    foreach (var move in new[] { Move("Seismic Toss"), Move("Night Shade") })
                    {
                        var result = calculate(mew, vulpix, move);
                        expect(result.damage.number).toBe(50);
                        expect(result.desc()).toBe(
                            gen < 3
                                ? $"Lvl 50 Mew {move.name} vs. Vulpix: 50-50 (17.9 - 17.9%) -- guaranteed 6HKO"
                                : $"Lvl 50 Mew {move.name} vs. 0 HP Vulpix: 50-50 (23 - 23%) -- guaranteed 5HKO"
                        );
                    }
                });
            });

            tests("Comet Punch", (gen, calculate, Pokemon, Move, _, _) =>
            {
                expect(calculate(Pokemon("Snorlax"), Pokemon("Vulpix"), Move("Comet Punch"))).toMatch(gen, new()
                {
                    [1] = new() { range = [108, 129], desc = "Snorlax Comet Punch (3 hits) vs. Vulpix", result = "(38.7 - 46.2%) -- guaranteed 3HKO" },
                    [3] = new() { range = [132, 156], desc = "0 Atk Snorlax Comet Punch (3 hits) vs. 0 HP / 0 Def Vulpix", result = "(60.8 - 71.8%) -- guaranteed 2HKO" },
                    [4] = new() { range = [129, 156], result = "(59.4 - 71.8%) -- guaranteed 2HKO" },
                });
            });

            inGens([0, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Immunity (gen {JS.str(gen)})", () =>
                {
                    expect(calculate(Pokemon("Snorlax"), Pokemon("Gengar"), Move("Hyper Beam")).damage.number).toBe(0);
                });
            });

            inGens([1, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Non-damaging (gen {JS.str(gen)})", () =>
                {
                    var result = calculate(Pokemon("Snorlax"), Pokemon("Dragonite"), Move("Amnesia"));
                    expect(result.damage.number).toBe(0);
                    expect(result.desc()).toBe("Snorlax Amnesia vs. Dragonite: 0-0 (0 - 0%)");
                });
            });

            inGens([1, 9], (gen, calculate, Pokemon, Move, Field, _) =>
            {
                test($"Protect (gen {JS.str(gen)})", () =>
                {
                    var field = Field(new() { defenderSide = new() { isProtected = true } });
                    var snorlax = Pokemon("Snorlax");
                    var chansey = Pokemon("Chansey");
                    expect(calculate(snorlax, chansey, Move("Hyper Beam"), field).damage.number).toBe(0);
                });
            });

            inGens([1, 9], (gen, calculate, Pokemon, Move, Field, _) =>
            {
                test($"Critical hits ignore attack decreases (gen {JS.str(gen)})", () =>
                {
                    var field = Field(new() { defenderSide = new() { isReflect = true } });

                    var mew = Pokemon("Mew", new() { status = "brn" });
                    var vulpix = Pokemon("Vulpix");
                    var explosion = Move("Explosion", new() { isCrit = true });
                    var result = calculate(mew, vulpix, explosion, field);
                    mew.boosts.atk = 2;
                    vulpix.boosts.def = 2;
                    if (gen < 2)
                    {
                        expect(result.range()).toEqual([799, 939]);
                        expect(result.desc()).toBe(
                            "Mew Explosion vs. Vulpix on a critical hit: 799-939 (286.3 - 336.5%) -- guaranteed OHKO"
                        );
                    }
                    else if (gen < 5 && gen > 2)
                    {
                        expect(result.range()).toEqual([729, 858]);
                        expect(result.desc()).toBe(
                            "0 Atk burned Mew Explosion vs. 0 HP / 0 Def Vulpix on a critical hit: 729-858 (335.9 - 395.3%) -- guaranteed OHKO"
                        );
                    }
                    else if (gen == 5)
                    {
                        expect(result.range()).toEqual([364, 429]);
                        expect(result.desc()).toBe(
                            "0 Atk burned Mew Explosion vs. 0 HP / 0 Def Vulpix on a critical hit: 364-429 (167.7 - 197.6%) -- guaranteed OHKO"
                        );
                    }
                    else if (gen >= 6)
                    {
                        expect(result.range()).toEqual([273, 321]);
                        expect(result.desc()).toBe(
                            "0 Atk burned Mew Explosion vs. 0 HP / 0 Def Vulpix on a critical hit: 273-321 (125.8 - 147.9%) -- guaranteed OHKO"
                        );
                    }
                    explosion.isCrit = false;
                    result = calculate(mew, vulpix, explosion, field);
                    if (gen == 1)
                    {
                        expect(result.range()).toEqual([102, 120]);
                    }
                    else if (gen == 2)
                    {
                        expect(result.range()).toEqual([149, 176]);
                    }
                    else if (gen > 2 && gen < 5)
                    {
                        expect(result.range()).toEqual([182, 215]);
                    }
                    else
                    {
                        expect(result.range()).toEqual([91, 107]);
                    }
                });
            });

            inGens([0, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Struggle vs. Ghost (gen {JS.str(gen)})", () =>
                {
                    var result = calculate(Pokemon("Dragonite"), Pokemon("Gengar"), Move("Struggle"));
                    if (gen > 0 && gen < 2)
                    {
                        expect(result.range()[1]).toBe(0);
                    }
                    else
                    {
                        expect(result.range()[1]).toBeGreaterThan(0);
                    }
                });
            });

            inGens([3, 9], (gen, calculate, Pokemon, Move, Field, _) =>
            {
                test($"Weather Ball should change type depending on the weather (gen {JS.str(gen)})", () =>
                {
                    var weathers = new[]
                    {
                        new
                        {
                            weather = "Sun", type = "Fire", damage = new
                            {
                                adv = new { range = new double[] { 346, 408 }, desc = "(149.7 - 176.6%) -- guaranteed OHKO" },
                                dpp = new { range = new double[] { 342, 404 }, desc = "(148 - 174.8%) -- guaranteed OHKO" },
                                modern = new { range = new double[] { 344, 408 }, desc = "(148.9 - 176.6%) -- guaranteed OHKO" },
                            },
                        },
                        new
                        {
                            weather = "Rain", type = "Water", damage = new
                            {
                                adv = new { range = new double[] { 86, 102 }, desc = "(37.2 - 44.1%) -- guaranteed 3HKO" },
                                dpp = new { range = new double[] { 85, 101 }, desc = "(36.7 - 43.7%) -- guaranteed 3HKO" },
                                modern = new { range = new double[] { 86, 102 }, desc = "(37.2 - 44.1%) -- guaranteed 3HKO" },
                            },
                        },
                        new
                        {
                            weather = "Sand", type = "Rock", damage = new
                            {
                                adv = new
                                {
                                    range = new double[] { 96, 114 },
                                    desc = "(41.5 - 49.3%) -- 82.4% chance to 2HKO after sandstorm damage",
                                },
                                dpp = new
                                {
                                    range = new double[] { 77, 91 },
                                    desc = "(33.3 - 39.3%) -- guaranteed 3HKO after sandstorm damage",
                                },
                                modern = new
                                {
                                    range = new double[] { 77, 91 },
                                    desc = "(33.3 - 39.3%) -- guaranteed 3HKO after sandstorm damage",
                                },
                            },
                        },
                        new
                        {
                            weather = "Hail", type = "Ice", damage = new
                            {
                                adv = new
                                {
                                    range = new double[] { 234, 276 },
                                    desc = "(101.2 - 119.4%) -- guaranteed OHKO",
                                },
                                dpp = new
                                {
                                    range = new double[] { 230, 272 },
                                    desc = "(99.5 - 117.7%) -- 93.8% chance to OHKO (guaranteed OHKO after hail damage)",
                                },
                                modern = new
                                {
                                    range = new double[] { 230, 272 },
                                    desc = "(99.5 - 117.7%) -- 93.8% chance to OHKO (guaranteed OHKO after hail damage)",
                                },
                            },
                        },
                    };

                    foreach (var entry in weathers)
                    {
                        var (weather, type, damage) = (entry.weather, entry.type, entry.damage);
                        var dmg = gen == 3 ? damage.adv : gen == 4 ? damage.dpp : damage.modern;
                        var (atk, def) = gen == 3 && type == "Rock" ? ("Atk", "Def") : ("SpA", "SpD");

                        var result = calculate(
                            Pokemon("Castform"),
                            Pokemon("Bulbasaur"),
                            Move("Weather Ball"),
                            Field(new() { weather = weather })
                        );
                        expect(result.range()).toEqual(dmg.range);
                        expect(result.desc()).toBe(
                            $"0 {atk} Castform Weather Ball (100 BP {type}) vs. 0 HP / 0 {def} Bulbasaur in {weather}: {JS.str(dmg.range[0])}-{JS.str(dmg.range[1])} {dmg.desc}"
                        );
                    }
                });
            });

            inGens([6, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Flying Press (gen {JS.str(gen)})", () =>
                {
                    var attacker = Pokemon("Hawlucha");
                    var flyingPress = Move("Flying Press");
                    // Test it is 4x dmg if weak to flying and fighting
                    var result = calculate(attacker, Pokemon("Cacturne"), flyingPress);
                    if (gen == 6)
                    {
                        expect(result.range()).toEqual([484, 576]);
                        expect(result.desc()).toBe(
                            "0 Atk Hawlucha Flying Press vs. 0 HP / 0 Def Cacturne: 484-576 (172.2 - 204.9%) -- guaranteed OHKO"
                        );
                    }
                    else
                    {
                        expect(result.range()).toEqual([612, 720]);
                        expect(result.desc()).toBe(
                            "0 Atk Hawlucha Flying Press vs. 0 HP / 0 Def Cacturne: 612-720 (217.7 - 256.2%) -- guaranteed OHKO"
                        );
                    }

                    // Test still maintains fighting immunities
                    var result2 = calculate(attacker, Pokemon("Spiritomb"), flyingPress);
                    expect(result2.range()).toEqual([0, 0]);

                    // Test fighting immunities can be overridden
                    var scrappyAttacker = Pokemon("Hawlucha", new() { ability = "Scrappy" });
                    var ringTargetSpiritomb = Pokemon("Spiritomb", new() { item = "Ring Target" });
                    var result3 = calculate(attacker, ringTargetSpiritomb, flyingPress);
                    var result4 = calculate(scrappyAttacker, Pokemon("Spiritomb"), flyingPress);
                    if (gen == 6)
                    {
                        expect(result3.range()).toEqual([152, 180]);
                        expect(result4.range()).toEqual([152, 180]);
                    }
                    else
                    {
                        expect(result3.range()).toEqual([188, 224]);
                        expect(result4.range()).toEqual([188, 224]);
                    }
                });
            });

            inGens([6, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Thousand Arrows and Ring Target Should negate damage nullfiers (gen {JS.str(gen)})", () =>
                {
                    var result = calculate(Pokemon("Zygarde"), Pokemon("Swellow"), Move("Thousand Arrows"));
                    expect(result.range()).toEqual([147, 174]);
                    expect(result.desc()).toBe(
                        "0 Atk Zygarde Thousand Arrows vs. 0 HP / 0 Def Swellow: 147-174 (56.3 - 66.6%) -- guaranteed 2HKO"
                    );
                });
            });

            inGens([5, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Ring Target should negate type nullfiers (gen {JS.str(gen)})", () =>
                {
                    var attacker = Pokemon("Mew");
                    var defender = Pokemon("Skarmory", new() { item = "Ring Target" });
                    var result = calculate(attacker, defender, Move("Sludge Bomb"));
                    expect(result.range()).toEqual([87, 103]);
                    expect(result.desc()).toBe(
                        "0 SpA Mew Sludge Bomb vs. 0 HP / 0 SpD Skarmory: 87-103 (32.1 - 38%) -- 94.6% chance to 3HKO"
                    );
                    var result2 = calculate(attacker, defender, Move("Earth Power"));
                    expect(result2.range()).toEqual([174, 206]);
                    expect(result2.desc()).toBe(
                        "0 SpA Mew Earth Power vs. 0 HP / 0 SpD Skarmory: 174-206 (64.2 - 76%) -- guaranteed 2HKO"
                    );
                });
            });

            describe("IVs are shown if applicable", () =>
            {
                inGens([3, 9], (gen, calculate, Pokemon, Move, _, _) =>
                {
                    test($"Gen {JS.str(gen)}", () =>
                    {
                        var ivs = new I.PartialStatsTable { spa = 9, spd = 9, hp = 9 };
                        var evs = new I.PartialStatsTable { spa = 9, spd = 9, hp = 9 };
                        var result = calculate(Pokemon("Mew", new() { ivs = ivs }), Pokemon("Mew", new() { evs = evs }), Move("Psychic"));
                        expect(result.desc()).toBe("0 SpA 9 IVs Mew Psychic vs. 9 HP / 9 SpD Mew: 43-51 (12.5 - 14.8%) -- possible 7HKO");
                        result = calculate(Pokemon("Mew", new() { evs = evs }), Pokemon("Mew", new() { ivs = ivs }), Move("Psychic"));
                        expect(result.desc()).toBe("9 SpA Mew Psychic vs. 0 HP 9 IVs / 0 SpD 9 IVs Mew: 54-64 (16.9 - 20%) -- possible 5HKO");
                    });
                });
            });

            inGens([4, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                var zapdos = Pokemon("Zapdos", new() { item = "Iron Ball" });
                if (gen == 4)
                {
                    test($"Iron Ball negates ground immunities (gen {JS.str(gen)})", () =>
                    {
                        var result = calculate(Pokemon("Vibrava"), zapdos, Move("Earthquake"));
                        expect(result.range()).toEqual([186, 218]);
                        expect(result.desc()).toBe(
                            "0 Atk Vibrava Earthquake vs. 0 HP / 0 Def Zapdos: 186-218 (57.9 - 67.9%) -- guaranteed 2HKO"
                        );
                    });
                }
                else
                {
                    test($"Iron Ball Should negate damage nullifiers (gen {JS.str(gen)})", () =>
                    {
                        var result = calculate(Pokemon("Vibrava"), zapdos, Move("Earthquake"));
                        expect(result.range()).toEqual([93, 109]);
                        expect(result.desc()).toBe(
                            "0 Atk Vibrava Earthquake vs. 0 HP / 0 Def Zapdos: 93-109 (28.9 - 33.9%) -- 1.2% chance to 3HKO"
                        );
                    });
                }
                test($"Iron Ball negates levitate (gen {JS.str(gen)})", () =>
                {
                    var result = calculate(Pokemon("Poliwrath"), Pokemon("Mismagius", new() { item = "Iron Ball" }), Move("Mud Shot"));
                    expect(result.range()).toEqual([29, 35]);
                    expect(result.desc()).toBe(
                        "0 SpA Poliwrath Mud Shot vs. 0 HP / 0 SpD Mismagius: 29-35 (11.1 - 13.4%) -- possible 8HKO"
                    );
                });
            });

            inGens([5, 9], (gen, calculate, Pokemon, Move, Field, _) =>
            {
                var dragonite = Pokemon("Dragonite", new() { ability = "Multiscale" });
                var dragonite1 = Pokemon("Dragonite", new() { ability = "Multiscale", curHP = 69 });
                var dragonite2 = Pokemon("Dragonite", new() { ability = "Shadow Shield", item = "Heavy-Duty Boots" });
                if (gen > 7)
                {
                    test($"Multiscale and Shadow Shield halves damage even if there are hazzards if holding Heavy-Duty Boots (gen {JS.str(gen)})", () =>
                    {
                        var field = Field(new() { defenderSide = new() { isSR = true } });
                        var result = calculate(Pokemon("Abomasnow"), dragonite2, Move("Blizzard"), field);
                        expect(result.range()).toEqual([222, 264]);
                        expect(result.desc()).toBe(
                            "0 SpA Abomasnow Blizzard vs. 0 HP / 0 SpD Shadow Shield Dragonite: 222-264 (68.7 - 81.7%) -- guaranteed 2HKO"
                        );
                    });
                }
                test($"Multiscale and Shadow Shield should not halve damage if less than 100% HP (gen {JS.str(gen)})", () =>
                {
                    var result = calculate(Pokemon("Abomasnow"), dragonite1, Move("Ice Shard"));
                    expect(result.range()).toEqual([168, 204]);
                    expect(result.desc()).toBe(
                        "0 Atk Abomasnow Ice Shard vs. 0 HP / 0 Def Dragonite: 168-204 (52 - 63.1%) -- guaranteed OHKO"
                    );
                });
                test($"Multiscale and Shadow Shield Should halve damage taken (gen {JS.str(gen)})", () =>
                {
                    var result = calculate(Pokemon("Abomasnow"), dragonite, Move("Ice Shard"));
                    expect(result.range()).toEqual([84, 102]);
                    expect(result.desc()).toBe(
                        "0 Atk Abomasnow Ice Shard vs. 0 HP / 0 Def Multiscale Dragonite: 84-102 (26 - 31.5%) -- guaranteed 4HKO"
                    );
                });
                describe("Weight", () =>
                {
                    describe("Heavy Metal", () =>
                    {
                        double? testBP(string ability)
                        {
                            return calculate(
                                Pokemon("Simisage", new() { ability = ability }),
                                Pokemon("Simisear", new() { ability = "Heavy Metal" }),
                                Move("Grass Knot")
                            ).rawDesc.moveBP;
                        }
                        it("should double the weight of a Pokemon", () => expect(testBP("Gluttony")).toBe(80));
                        it("should be negated by Mold Breaker", () => expect(testBP("Mold Breaker")).toBe(60));
                    });
                    describe("Light Metal", () =>
                    {
                        double? testBP(string ability)
                        {
                            return calculate(
                                Pokemon("Simisage", new() { ability = ability }),
                                Pokemon("Registeel", new() { ability = "Light Metal" }),
                                Move("Grass Knot")
                            ).rawDesc.moveBP;
                        }
                        it("should halve the weight of a Pokemon", () => expect(testBP("Gluttony")).toBe(100));
                        it("should be negated by Mold Breaker", () => expect(testBP("Mold Breaker")).toBe(120));
                    });
                    describe("Float Stone", () =>
                    {
                        double? testBP(string? ability = null)
                        {
                            return calculate(
                                Pokemon("Simisage", new() { ability = "Gluttony" }),
                                Pokemon("Registeel", new() { ability = ability, item = "Float Stone" }),
                                Move("Grass Knot")
                            ).rawDesc.moveBP;
                        }
                        it("should halve the weight of a Pokemon", () => expect(testBP()).toBe(100));
                        it("should stack with Light Metal", () => expect(testBP("Light Metal")).toBe(80));
                    });
                });
            });

            inGen(8, (gen, _, Pokemon, _, _, _) =>
            {
                test($"Pokemon should double their HP stat when dynamaxing (gen {JS.str(gen)})", () =>
                {
                    var munchlax = Pokemon("Munchlax", new() { isDynamaxed = true });
                    expect(munchlax.curHP()).toBe(822);
                });
            });

            inGens([7, 9], (gen, calculate, Pokemon, Move, Field, _) =>
            {
                test($"Psychic Terrain (gen {JS.str(gen)})", () =>
                {
                    var field = Field(new() { terrain = "Psychic" });
                    var Mewtwo = Pokemon("Mewtwo", new()
                    {
                        nature = "Timid",
                        evs = new() { spa = 252 },
                        boosts = new() { spa = 2 },
                    });
                    var Milotic = Pokemon("Milotic", new()
                    {
                        item = "Flame Orb",
                        nature = "Bold",
                        ability = "Marvel Scale",
                        evs = new() { hp = 248, def = 184 },
                        status = "brn",
                        boosts = new() { spd = 1 },
                    });
                    var Psystrike = Move("Psystrike");
                    var sPunch = Move("Sucker Punch");
                    var result = calculate(Mewtwo, Milotic, Psystrike, field);
                    if (gen < 8)
                    {
                        expect(result.range()).toEqual([331, 391]);
                        expect(result.desc()).toBe(
                            "+2 252 SpA Mewtwo Psystrike vs. 248 HP / 184+ Def Marvel Scale Milotic in Psychic Terrain: 331-391 (84.2 - 99.4%) -- 37.5% chance to OHKO after burn damage"
                        );
                    }
                    else
                    {
                        expect(result.range()).toEqual([288, 339]);
                        expect(result.desc()).toBe(
                            "+2 252 SpA Mewtwo Psystrike vs. 248 HP / 184+ Def Marvel Scale Milotic in Psychic Terrain: 288-339 (73.2 - 86.2%) -- guaranteed 2HKO after burn damage"
                        );
                    }
                    result = calculate(Mewtwo, Milotic, sPunch, field);
                    expect(result.range()).toEqual([0, 0]);
                });
            });

            inGens([6, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Parental Bond (gen {JS.str(gen)})", () =>
                {
                    var result = calculate(
                        Pokemon("Kangaskhan-Mega", new() { evs = new() { atk = 152 } }),
                        Pokemon("Amoonguss", new() { nature = "Bold", evs = new() { hp = 252, def = 152 } }),
                        Move("Frustration")
                    );

                    if (gen == 6)
                    {
                        expect(result.damage.matrix).toEqual([
                            [153, 154, 156, 157, 159, 162, 163, 165, 166, 168, 171, 172, 174, 175, 177, 180],
                            [76, 76, 78, 78, 79, 81, 81, 82, 82, 84, 85, 85, 87, 87, 88, 90],
                        ]);
                        expect(result.desc()).toBe(
                            "152 Atk Parental Bond Kangaskhan-Mega Frustration vs. 252 HP / 152+ Def Amoonguss: 229-270 (53 - 62.5%) -- guaranteed 2HKO"
                        );
                    }
                    else
                    {
                        expect(result.damage.matrix).toEqual([
                            [153, 154, 156, 157, 159, 162, 163, 165, 166, 168, 171, 172, 174, 175, 177, 180],
                            [37, 37, 39, 39, 39, 40, 40, 40, 40, 42, 42, 42, 43, 43, 43, 45],
                        ]);
                        expect(result.desc()).toBe(
                            "152 Atk Parental Bond Kangaskhan-Mega Frustration vs. 252 HP / 152+ Def Amoonguss: 190-225 (43.9 - 52%) -- 6.6% chance to 2HKO"
                        );
                    }

                    result = calculate(
                        Pokemon("Kangaskhan-Mega", new() { level = 88 }),
                        Pokemon("Amoonguss"),
                        Move("Seismic Toss")
                    );
                    expect(result.damage.array).toEqual([88, 88]);
                    expect(result.desc()).toBe(
                        "Lvl 88 Parental Bond Kangaskhan-Mega Seismic Toss vs. 0 HP Amoonguss: 176-176 (47.6 - 47.6%) -- guaranteed 3HKO"
                    );

                    result = calculate(
                        Pokemon("Kangaskhan-Mega", new() { evs = new() { atk = 252 } }),
                        Pokemon("Aggron", new() { level = 72 }),
                        Move("Power-Up Punch")
                    );
                    if (gen == 6)
                    {
                        expect(result.desc()).toBe(
                            "252 Atk Parental Bond Kangaskhan-Mega Power-Up Punch vs. Lvl 72 0 HP / 0 Def Aggron: 248-296 (120.9 - 144.3%) -- guaranteed OHKO"
                        );
                    }
                    else
                    {
                        expect(result.desc()).toBe(
                            "252 Atk Parental Bond Kangaskhan-Mega Power-Up Punch vs. Lvl 72 0 HP / 0 Def Aggron: 196-236 (95.6 - 115.1%) -- 78.9% chance to OHKO"
                        );
                    }

                    if (gen == 6) return;

                    result = calculate(
                        Pokemon("Kangaskhan-Mega", new() { evs = new() { atk = 252 } }),
                        Pokemon("Lunala"),
                        Move("Crunch")
                    );

                    expect(result.damage.matrix).toEqual([
                        [188, 190, 192, 194, 196, 198, 202, 204, 206, 208, 210, 212, 214, 216, 218, 222],
                        [92, 96, 96, 96, 96, 100, 100, 100, 104, 104, 104, 104, 108, 108, 108, 112],
                    ]);
                    expect(result.desc()).toBe(
                        "252 Atk Parental Bond Kangaskhan-Mega Crunch vs. 0 HP / 0 Def Shadow Shield Lunala: 280-334 (67.4 - 80.4%) -- guaranteed 2HKO"
                    );
                });
            });

            inGens([6, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test("Knock Off vs. Klutz", () =>
                {
                    var weavile = Pokemon("Weavile");
                    var audino = Pokemon("Audino", new() { ability = "Klutz", item = "Leftovers" });
                    var audinoMega = Pokemon("Audino", new() { ability = "Klutz", item = "Audinite" });
                    var knockoff = Move("Knock Off");
                    var result = calculate(weavile, audino, knockoff);
                    expect(result.desc()).toBe(
                        "0 Atk Weavile Knock Off (97.5 BP) vs. 0 HP / 0 Def Audino: 139-165 (40 - 47.5%) -- guaranteed 3HKO"
                    );
                    var result2 = calculate(weavile, audinoMega, knockoff);
                    expect(result2.desc()).toBe(
                        "0 Atk Weavile Knock Off vs. 0 HP / 0 Def Audino: 93-111 (26.8 - 31.9%) -- guaranteed 4HKO"
                    );
                });
            });

            inGens([1, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Multi-hit percentage kill (gen {JS.str(gen)})", () =>
                {
                    if (gen < 3)
                    {
                        var result = calculate(
                            Pokemon("Persian", new() { boosts = new() { atk = 4 } }),
                            Pokemon("Abra"),
                            Move("Fury Swipes", new() { hits = 2 })
                        );
                        expect(result.range()).toEqual([218, 258]);
                        expect(result.desc()).toBe(
                            "+4 Persian Fury Swipes (2 hits) vs. Abra: 218-258 (86.1 - 101.9%) -- 2.9% chance to OHKO"
                        );
                    }
                    else if (gen == 3)
                    {
                        var result = calculate(
                            Pokemon("Persian", new() { boosts = new() { atk = 3 } }),
                            Pokemon("Abra", new() { boosts = new() { def = 1 } }),
                            Move("Fury Swipes", new() { hits = 2 })
                        );
                        expect(result.range()).toEqual([174, 206]);
                        expect(result.desc()).toBe(
                            "+3 0 Atk Persian Fury Swipes (2 hits) vs. +1 0 HP / 0 Def Abra: 174-206 (91 - 107.8%) -- 41.8% chance to OHKO"
                        );
                    }
                    else
                    {
                        var result = calculate(
                            Pokemon("Persian", new() { boosts = new() { atk = 3 } }),
                            Pokemon("Abra", new() { boosts = new() { def = 1 } }),
                            Move("Fury Swipes", new() { hits = 2 })
                        );
                        expect(result.range()).toEqual([174, 206]);
                        expect(result.desc()).toBe(
                            "+3 0 Atk Persian Fury Swipes (2 hits) vs. +1 0 HP / 0 Def Abra: 174-206 (91 - 107.8%) -- 43.8% chance to OHKO"
                        );
                    }
                });
            });
            inGens([8, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test("Knock Off vs. Zacian Crowned", () =>
                {
                    var weavile = Pokemon("Weavile");
                    var zacian = Pokemon("Zacian-Crowned", new() { ability = "Intrepid Sword", item = "Rusted Sword" });
                    var knockoff = Move("Knock Off");
                    var result = calculate(weavile, zacian, knockoff);
                    expect(result.desc()).toBe(
                        "0 Atk Weavile Knock Off vs. 0 HP / 0 Def Zacian-Crowned: 36-43 (11 - 13.2%) -- possible 8HKO"
                    );
                });
            });

            inGens([5, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Multi-hit interaction with Multiscale (gen {JS.str(gen)})", () =>
                {
                    var result = calculate(
                        Pokemon("Mamoswine"),
                        Pokemon("Dragonite", new()
                        {
                            ability = "Multiscale",
                        }),
                        Move("Icicle Spear")
                    );
                    expect(result.range()).toEqual([360, 430]);
                    expect(result.desc()).toBe(
                        "0 Atk Mamoswine Icicle Spear (3 hits) vs. 0 HP / 0 Def Multiscale Dragonite: 360-430 (111.4 - 133.1%) -- guaranteed OHKO"
                    );
                });
            });

            inGens([5, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Multi-hit interaction with Weak Armor (gen {JS.str(gen)})", () =>
                {
                    var result = calculate(
                        Pokemon("Mamoswine"),
                        Pokemon("Skarmory", new()
                        {
                            ability = "Weak Armor",
                        }),
                        Move("Icicle Spear")
                    );
                    expect(result.range()).toEqual([115, 138]);

                    result = calculate(
                        Pokemon("Mamoswine"),
                        Pokemon("Skarmory", new()
                        {
                            ability = "Weak Armor",
                            item = "White Herb",
                        }),
                        Move("Icicle Spear")
                    );
                    expect(result.range()).toEqual([89, 108]);

                    result = calculate(
                        Pokemon("Mamoswine"),
                        Pokemon("Skarmory", new()
                        {
                            ability = "Weak Armor",
                            item = "White Herb",
                            boosts = new() { def = 2 },
                        }),
                        Move("Icicle Spear")
                    );
                    expect(result.range()).toEqual([56, 69]);

                    result = calculate(
                        Pokemon("Mamoswine", new()
                        {
                            ability = "Unaware",
                        }),
                        Pokemon("Skarmory", new()
                        {
                            ability = "Weak Armor",
                            item = "White Herb",
                            boosts = new() { def = 2 },
                        }),
                        Move("Icicle Spear")
                    );
                    expect(result.range()).toEqual([75, 93]);
                });
            });

            inGens([6, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Multi-hit interaction with Mummy (gen {JS.str(gen)})", () =>
                {
                    var result = calculate(
                        Pokemon("Pinsir-Mega"),
                        Pokemon("Cofagrigus", new()
                        {
                            ability = "Mummy",
                        }),
                        Move("Double Hit")
                    );
                    if (gen == 6)
                    {
                        expect(result.range()).toEqual([96, 113]);
                        expect(result.desc()).toBe(
                            "0 Atk Aerilate Pinsir-Mega Double Hit (2 hits) vs. 0 HP / 0 Def Mummy Cofagrigus: 96-113 (37.3 - 43.9%) -- guaranteed 3HKO"
                        );
                    }
                    else
                    {
                        expect(result.range()).toEqual([91, 107]);
                        expect(result.desc()).toBe(
                            "0 Atk Aerilate Pinsir-Mega Double Hit (2 hits) vs. 0 HP / 0 Def Mummy Cofagrigus: 91-107 (35.4 - 41.6%) -- guaranteed 3HKO"
                        );
                    }
                });
            });

            inGens([7, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Multi-hit interaction with Items (gen {JS.str(gen)})", () =>
                {
                    var result = calculate(
                        Pokemon("Greninja"),
                        Pokemon("Gliscor", new()
                        {
                            item = "Luminous Moss",
                        }),
                        Move("Water Shuriken")
                    );
                    expect(result.range()).toEqual([104, 126]);
                    expect(result.desc()).toBe(
                        "0 SpA Greninja Water Shuriken (15 BP) (3 hits) vs. 0 HP / 0 SpD Luminous Moss Gliscor: 104-126 (35.7 - 43.2%) -- guaranteed 3HKO"
                    );

                    result = calculate(
                        Pokemon("Greninja"),
                        Pokemon("Gliscor", new()
                        {
                            ability = "Simple",
                            item = "Luminous Moss",
                        }),
                        Move("Water Shuriken")
                    );
                    expect(result.range()).toEqual([92, 114]);

                    result = calculate(
                        Pokemon("Greninja"),
                        Pokemon("Gliscor", new()
                        {
                            ability = "Contrary",
                            item = "Luminous Moss",
                        }),
                        Move("Water Shuriken")
                    );
                    expect(result.range()).toEqual([176, 210]);
                    expect(result.desc()).toBe(
                        "0 SpA Greninja Water Shuriken (15 BP) (3 hits) vs. 0 HP / 0 SpD Luminous Moss Contrary Gliscor: 176-210 (60.4 - 72.1%) -- guaranteed 2HKO"
                    );
                });
            });
            // For the EoT tests, 5+ turns is tested separately because it uses the predictTotal instead of computeKOChance, and the code is different for each function
            inGens([3, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                // Mew has 100 Max Health, and Seismic Toss does 25 damage. Leftovers heals 6 HP
                // On turn 5, Mew should be at -1 HP after the Seismic Toss. If Leftovers recovery is applied, the calc will think mew is at 5 HP, and return a 6HKO
                test($"KOed Pokemon don't receive HP recovery after 5+ turns (gen {JS.str(gen)})", () =>
                {
                    var chansey = Pokemon("Chansey", new()
                    {
                        level = 25,
                    });
                    var mew = Pokemon("Mew", new()
                    {
                        level = 30,
                        item = "Leftovers",
                        ivs = new() { hp = 0 },
                    });
                    var seismicToss = Move("Seismic Toss");
                    var result = calculate(chansey, mew, seismicToss);
                    expect(result.damage.number).toBe(25);
                    expect(result.desc()).toBe(
                        "Lvl 25 Chansey Seismic Toss vs. Lvl 30 0 HP 0 IVs Mew: 25-25 (25 - 25%) -- guaranteed 5HKO after Leftovers recovery"
                    );
                });
            });
            // Similar to the last test, but for the computerKOChance function instead of predictTotal
            inGens([3, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"KOed Pokemon don't receive HP recovery after 1-4 turns (gen {JS.str(gen)})", () =>
                {
                    var chansey = Pokemon("Chansey", new()
                    {
                        level = 55,
                    });
                    var mew = Pokemon("Mew", new()
                    {
                        level = 30,
                        item = "Leftovers",
                        ivs = new() { hp = 0 },
                    });
                    var seismicToss = Move("Seismic Toss");
                    var result = calculate(chansey, mew, seismicToss);
                    expect(result.damage.number).toBe(55);
                    expect(result.desc()).toBe(
                        "Lvl 55 Chansey Seismic Toss vs. Lvl 30 0 HP 0 IVs Mew: 55-55 (55 - 55%) -- guaranteed 2HKO after Leftovers recovery"
                    );
                });
            });
            inGens([3, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"End of turn damage is calculated correctly after 5+ turns (gen {JS.str(gen)})", () =>
                {
                    var chansey = Pokemon("Chansey", new()
                    {
                        level = 1,
                    });
                    var mew = Pokemon("Mew", new()
                    {
                        level = 30,
                        status = "tox",
                        toxicCounter = 1,
                        ivs = new() { hp = 0 },
                    });
                    var seismicToss = Move("Seismic Toss");
                    var result = calculate(chansey, mew, seismicToss);
                    expect(result.damage.number).toBe(1);
                    expect(result.desc()).toBe(
                        "Lvl 1 Chansey Seismic Toss vs. Lvl 30 0 HP 0 IVs Mew: 1-1 (1 - 1%) -- guaranteed 6HKO after toxic damage"
                    );
                });
            });
            inGens([3, 9], (gen, calculate, Pokemon, Move, Field, _) =>
            {
                test($"End of turn damage is calculated correctly after 1-4 turns (gen {JS.str(gen)})", () =>
                {
                    var field = Field(new()
                    {
                        weather = "Sand",
                        defenderSide = new()
                        {
                            isSeeded = true,
                        },
                    });
                    var chansey = Pokemon("Chansey", new()
                    {
                        level = 1,
                    });
                    var mew = Pokemon("Mew", new()
                    {
                        level = 30,
                        status = "tox",
                        toxicCounter = 1,
                        ivs = new() { hp = 0 },
                    });
                    var seismicToss = Move("Seismic Toss");
                    var result = calculate(chansey, mew, seismicToss, field);
                    expect(result.damage.number).toBe(1);
                    expect(result.desc()).toBe(
                        "Lvl 1 Chansey Seismic Toss vs. Lvl 30 0 HP 0 IVs Mew: 1-1 (1 - 1%) -- guaranteed 4HKO after sandstorm damage, Leech Seed damage, and toxic damage"
                    );
                });
            });
            inGens([3, 9], (gen, calculate, Pokemon, Move, Field, _) =>
            {
                test($"End of turn damage is calculated correctly on the first turn (gen {JS.str(gen)})", () =>
                {
                    var field = Field(new()
                    {
                        weather = "Sand",
                    });
                    var chansey = Pokemon("Chansey", new()
                    {
                        level = 90,
                    });
                    var mew = Pokemon("Mew", new()
                    {
                        level = 30,
                        status = "brn",
                        ivs = new() { hp = 0 },
                    });
                    var seismicToss = Move("Seismic Toss");
                    var result = calculate(chansey, mew, seismicToss, field);
                    expect(result.damage.number).toBe(90);
                    expect(result.desc()).toBe(
                        "Lvl 90 Chansey Seismic Toss vs. Lvl 30 0 HP 0 IVs Mew: 90-90 (90 - 90%) -- guaranteed OHKO after sandstorm damage and burn damage"
                    );
                });
            });
            inGens([4, 9], (gen, calculate, Pokemon, Move, Field, _) =>
            {
                test($"Mold Breaker does not disable abilities that don't affect direct damage (gen {JS.str(gen)})", () =>
                {
                    var attacker = Pokemon("Rampardos", new()
                    {
                        ability = "Mold Breaker",
                    });

                    var defender = Pokemon("Blastoise", new()
                    {
                        ability = "Rain Dish",
                    });

                    var field = Field(new()
                    {
                        weather = "Rain",
                    });

                    var move = Move("Stone Edge");

                    var result = calculate(attacker, defender, move, field);

                    expect(result.defender.ability).toBe("Rain Dish");

                    expect(result.desc()).toBe(
                        "0 Atk Rampardos Stone Edge vs. 0 HP / 0 Def Blastoise: 168-198 (56.1 - 66.2%) -- guaranteed 2HKO after Rain Dish recovery"
                    );
                });
            });
            inGens([8, 9], (gen, calculate, Pokemon, Move, Field, _) =>
            {
                test("Steely Spirit should boost Steel-type moves as a field effect.", () =>
                {
                    var pokemon = Pokemon("Perrserker", new()
                    {
                        ability = "Battle Armor",
                    });

                    var move = Move("Iron Head");

                    var result = calculate(pokemon, pokemon, move);

                    expect(result.desc()).toBe(
                        "0 Atk Perrserker Iron Head vs. 0 HP / 0 Def Perrserker: 46-55 (16.3 - 19.5%) -- possible 6HKO"
                    );

                    var field = Field(new() { attackerSide = new() { isSteelySpirit = true } });

                    result = calculate(pokemon, pokemon, move, field);

                    expect(result.desc()).toBe(
                        "0 Atk Perrserker with an ally's Steely Spirit Iron Head vs. 0 HP / 0 Def Perrserker: 70-83 (24.9 - 29.5%) -- 99.9% chance to 4HKO"
                    );

                    pokemon.ability = "Steely Spirit";

                    result = calculate(pokemon, pokemon, move, field);

                    expect(result.desc()).toBe(
                        "0 Atk Steely Spirit Perrserker with an ally's Steely Spirit Iron Head vs. 0 HP / 0 Def Perrserker: 105-124 (37.3 - 44.1%) -- guaranteed 3HKO"
                    );
                });
            });
            inGens([8, 9], (gen, calculate, Pokemon, Move, _, _) =>
            {
                test($"Body Press should use the Def stat (gen {JS.str(gen)})", () =>
                {
                    var attacker = Pokemon("Bronzong");
                    var defender = Pokemon("Glalie");
                    var result = calculate(attacker, defender, Move("Body Press"));
                    expect(result.range()).toEqual([158, 186]);
                    expect(result.desc()).toBe(
                        "0 Def Bronzong Body Press vs. 0 HP / 0 Def Glalie: 158-186 (52.4 - 61.7%) -- guaranteed 2HKO"
                    );
                });
            });
            inGens([4, 9], (gen, calculate, Pokemon, Move, Field, _) =>
            {
                test($"Power Trick should swap Atk and Def raw stats (gen {JS.str(gen)})", () =>
                {
                    var attacker = Pokemon("Bastiodon");
                    var defender = Pokemon("Glaceon");
                    var result = calculate(attacker, defender, Move("Iron Head"), Field(new() { attackerSide = new() { isPowerTrick = true } }));
                    expect(result.range()).toEqual([252, 296]);
                    expect(result.desc()).toBe(
                        "0 Atk (Def) Bastiodon with Power Trick Iron Head vs. 0 HP / 0 Def Glaceon: 252-296 (92.9 - 109.2%) -- 56.3% chance to OHKO"
                    );
                    var result2 = calculate(attacker, defender, Move("Iron Head"), Field(new() { defenderSide = new() { isPowerTrick = true } }));
                    expect(result2.range()).toEqual([156, 186]);
                    expect(result2.desc()).toBe(
                        "0 Atk Bastiodon Iron Head vs. 0 HP / 0 Def (Atk) Glaceon with Power Trick: 156-186 (57.5 - 68.6%) -- guaranteed 2HKO"
                    );
                });
            });
            describe("Wonder Room", () =>
            {
                inGens([5, 9], (gen, calculate, Pokemon, Move, Field, _) =>
                {
                    test($"Wonder Room should switch Def and SpD (gen {JS.str(gen)})", () =>
                    {
                        var attacker = Pokemon("Golduck");
                        var defender = Pokemon("Forretress");
                        var result = calculate(attacker, defender, Move("Cross Chop"), Field(new() { isWonderRoom = true }));
                        expect(result.range()).toEqual([92, 109]);
                        expect(result.desc()).toBe(
                            "0 Atk Golduck Cross Chop vs. 0 HP / 0 Def (SpD) Forretress in Wonder Room: 92-109 (31.6 - 37.4%) -- 87.7% chance to 3HKO"
                        );
                    });
                    test($"Power Trick should act before other stat effects (gen {JS.str(gen)})", () =>
                    {
                        var attacker = Pokemon("Empoleon");
                        var defender = Pokemon("Cloyster");
                        var result = calculate(attacker, defender, Move("Flash Cannon"), Field(new() { isWonderRoom = true, defenderSide = new() { isPowerTrick = true } }));
                        expect(result.range()).toEqual([99, 117]);
                        expect(result.desc()).toBe(
                            "0 SpA Empoleon Flash Cannon vs. 0 HP / 0 SpD (Atk) Cloyster with Power Trick in Wonder Room: 99-117 (41 - 48.5%) -- guaranteed 3HKO"
                        );
                    });
                });
                inGens([8, 9], (gen, calculate, Pokemon, Move, Field, _) =>
                {
                    test($"Body Press in Wonder Room uses natural Def but is boosted by SpD modifiers (gen {JS.str(gen)})", () =>
                    {
                        var attacker = Pokemon("Kommo-o", new() { boosts = new() { spd = 1 } });
                        var defender = Pokemon("Jirachi");
                        var result = calculate(attacker, defender, Move("Body Press"), Field(new() { isWonderRoom = true }));
                        expect(result.range()).toEqual([157, 186]);
                        expect(result.desc()).toBe(
                            "+1 0 SpD (Def) Kommo-o Body Press vs. 0 HP / 0 Def (SpD) Jirachi in Wonder Room: 157-186 (46 - 54.5%) -- 54.3% chance to 2HKO"
                        );
                    });
                    test("Shell Side Arm category check should ignore Wonder Room", () =>
                    {
                        var attacker = Pokemon("Slowbro-Galar");
                        var defender = Pokemon("Mew", new() { boosts = new() { spd = 1 } });
                        var result = calculate(attacker, defender, Move("Shell Side Arm"), Field(new() { isWonderRoom = true }));
                        expect(result.move.category).toBe("Special");
                        expect(result.desc()).toBe(
                            "0 SpA Slowbro-Galar Shell Side Arm vs. +1 0 HP / 0 SpD (Def) Mew in Wonder Room: 66-78 (19.3 - 22.8%) -- possible 5HKO"
                        );
                    });
                });
            });
            describe("Shell Side Arm", () =>
            {
                inGens([0, (8, 9)], (gen, calculate, Pokemon, Move, Field, _) =>
                {
                    test("Special Shell Side Arm should not factor in Fur Coat or Fluffy", () =>
                    {
                        var attacker = Pokemon("Slowbro-Galar");
                        var defender = Pokemon("Avalugg", new() { ability = "Fur Coat" });

                        var result = calculate(attacker, defender, Move("Shell Side Arm"));
                        expect(result.move.category).toBe("Special");
                        expect(result.rawDesc.defenderAbility).toBeUndefined();
                        if (gen == 0) return;

                        defender.ability = "Fluffy";
                        result = calculate(attacker, defender, Move("Shell Side Arm"));
                        expect(result.move.category).toBe("Special");
                        expect(result.rawDesc.defenderAbility).toBeUndefined();
                    });
                    test("Physical Shell Side Arm should not factor in Ice Scales", () =>
                    {
                        if (gen == 0) return;
                        var attacker = Pokemon("Slowbro-Galar");
                        var defender = Pokemon("Mew", new() { ability = "Ice Scales", evs = new() { spd = 4 } });

                        var result = calculate(attacker, defender, Move("Shell Side Arm"));
                        expect(result.move.category).toBe("Physical");
                        expect(result.rawDesc.defenderAbility).toBeUndefined();
                    });
                    test("Physical Shell Side Arm should make contact", () =>
                    {
                        var attacker = Pokemon("Slowbro-Galar");
                        var defender = Pokemon("Volcarona");

                        var result = calculate(attacker, defender, Move("Shell Side Arm"));
                        expect(result.move.flags.contact).toBe(1);
                    });
                });
            });

            describe("Charge", () =>
            {
                inGens([0, (3, 9)], (gen, calculate, Pokemon, Move, Field, _) =>
                {
                    test("Charge should double the Base Power of Electric-type moves", () =>
                    {
                        var attacker = Pokemon("Pikachu");
                        var defender = Pokemon("Pikachu");
                        var move = Move("Thunderbolt");
                        var field = Field(new() { attackerSide = new() { isCharge = true } });

                        var noCharge = calculate(attacker, defender, move);
                        var charge = calculate(attacker, defender, move, field);

                        expect(charge.range()[0]).toBeGreaterThan(noCharge.range()[0]);
                        expect(charge.range()[1]).toBeGreaterThan(noCharge.range()[1]);
                    });
                });
            });
        });
    }
}
