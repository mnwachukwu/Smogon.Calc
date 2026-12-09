using static Smogon.Calc.Tests.Jest;
using static Smogon.Calc.Tests.Helper;

namespace Smogon.Calc.Tests;

public sealed partial class CalcTest
{
    private static void gens()
    {
        describe("Gen 1", () => {
            inGen(1, (_, calculate, Pokemon, Move, Field, _) => {
                test("Basic: Gengar vs. Chansey", () => {
                    var result = calculate(Pokemon("Gengar"), Pokemon("Chansey"), Move("Thunderbolt"));
                    expect(result.range()).toEqual([79, 94]);
                    expect(result.desc()).toBe(
                        "Gengar Thunderbolt vs. Chansey: 79-94 (11.2 - 13.3%) -- possible 8HKO"
                    );
                });

                test("Light Screen", () => {
                    var field = Field(new() { defenderSide = new() { isLightScreen = true } });
                    var result = calculate(Pokemon("Gengar"), Pokemon("Vulpix"), Move("Surf"), field);
                    expect(result.desc()).toBe(
                        "Gengar Surf vs. Vulpix through Light Screen: 108-128 (38.7 - 45.8%) -- guaranteed 3HKO"
                    );
                });
            });
        });

        describe("Gen 2", () => {
            inGen(2, (_, calculate, Pokemon, Move, Field, _) => {
                test("Basic: Gengar vs. Chansey", () => {
                    var result = calculate(
                        Pokemon("Gengar"),
                        Pokemon("Chansey", new() { item = "Leftovers" }),
                        Move("Dynamic Punch")
                    );
                    expect(result.range()).toEqual([304, 358]);
                    expect(result.desc()).toBe(
                        "Gengar Dynamic Punch vs. Chansey: 304-358 (43.2 - 50.9%) -- guaranteed 3HKO after Leftovers recovery"
                    );
                });

                test("Struggle", () => {
                    var attacker = Pokemon("Skarmory", new() { boosts = new() { atk = 6, def = 6 } });
                    var defender = Pokemon("Skarmory", new() { boosts = new() { atk = 6, def = 6 } });
                    var move = Move("Struggle");
                    var result = calculate(attacker, defender, move);
                    expect(result.range()).toEqual([37, 44]);
                    expect(result.desc()).toBe(
                        "+6 Skarmory Struggle vs. +6 Skarmory: 37-44 (11.1 - 13.2%) -- possible 8HKO"
                    );
                });

                test("Present", () => {
                    var attacker = Pokemon("Togepi", new() { level = 5, boosts = new() { atk = -6 }, status = "brn" });
                    var defender = Pokemon("Umbreon", new() { boosts = new() { def = 6 } });
                    var move = Move("Present");
                    var field = Field(new() { defenderSide = new() { isReflect = true } });
                    var result = calculate(attacker, defender, move, field);
                    expect(result.range()).toEqual([125, 147]);
                    expect(result.desc()).toBe(
                        "-6 Lvl 5 burned Togepi Present vs. +6 Umbreon through Reflect: 125-147 (31.8 - 37.4%) -- 89.1% chance to 3HKO"
                    );
                });

                test("DVs", () => {
                    var aerodactyl = Pokemon("Aerodactyl");
                    var zapdos = Pokemon("Zapdos", new() { ivs = new() { atk = 29, def = 27 }, item = "Leftovers" });
                    expect(zapdos.ivs.hp).toBe(14);

                    var move = Move("Ancient Power");
                    var result = calculate(aerodactyl, zapdos, move);
                    expect(result.range()).toEqual([153, 180]);
                    expect(result.desc()).toBe(
                        "Aerodactyl Ancient Power vs. Zapdos: 153-180 (41.6 - 49%) -- guaranteed 3HKO after Leftovers recovery"
                    );
                });
            });
        });

        describe("Gen 3", () => {
            inGen(3, (_, calculate, Pokemon, Move, Field, _) => {
                test("Basic: Gengar vs. Chansey", () => {
                    var result = calculate(
                        Pokemon("Gengar", new() {
                            nature = "Mild",
                            evs = new() { atk = 100 },
                        }),
                        Pokemon("Chansey", new() {
                            item = "Leftovers",
                            nature = "Bold",
                            evs = new() { hp = 252, def = 252 },
                        }),
                        Move("Focus Punch")
                    );
                    expect(result.range()).toEqual([346, 408]);
                    expect(result.desc()).toBe(
                        "100 Atk Gengar Focus Punch vs. 252 HP / 252+ Def Chansey: 346-408 (49.1 - 57.9%) -- 59% chance to 2HKO after Leftovers recovery"
                    );
                });
                test("Water Absorb", () => {
                    var cacturne = Pokemon("Cacturne", new() {
                        ability = "Sand Veil",
                    });
                    var blastoise = Pokemon("Blastoise", new() {
                        evs = new() { spa = 252 },
                    });
                    var surf = Move("Surf");

                    var result = calculate(blastoise, cacturne, surf);
                    expect(result.range()).toEqual([88, 104]);
                    expect(result.desc()).toBe(
                        "252 SpA Blastoise Surf vs. 0 HP / 0 SpD Cacturne: 88-104 (31.3 - 37%) -- 76.6% chance to 3HKO"
                    );

                    cacturne.ability = "Water Absorb";
                    result = calculate(blastoise, cacturne, surf);
                    expect(result.damage.number).toBe(0);
                });

                describe("Spread Moves", () => {
                    test("allAdjacent", () => {
                        var gengar = Pokemon("Gengar", new() { nature = "Mild", evs = new() { atk = 100 } });
                        var blissey = Pokemon("Chansey", new() {
                            item = "Leftovers",
                            nature = "Bold",
                            evs = new() { hp = 252, def = 252 },
                        });
                        var field = Field(new() { gameType = "Doubles" });
                        var result = calculate(gengar, blissey, Move("Explosion"), field);
                        expect(result.range()).toEqual([578, 681]);
                        expect(result.desc()).toBe(
                            "100 Atk Gengar Explosion vs. 252 HP / 252+ Def Chansey: 578-681 (82.1 - 96.7%) -- guaranteed 2HKO after Leftovers recovery"
                        );
                    });
                    test("allAdjacentFoes", () => {
                        var gengar = Pokemon("Gengar", new() { nature = "Modest", evs = new() { spa = 252 } });
                        var blissey = Pokemon("Chansey", new() {
                            item = "Leftovers",
                            nature = "Bold",
                            evs = new() { hp = 252, def = 252 },
                        });
                        var field = Field(new() { gameType = "Doubles" });
                        var result = calculate(gengar, blissey, Move("Blizzard"), field);
                        expect(result.range()).toEqual([69, 82]);
                        expect(result.desc()).toBe(
                            "252+ SpA Gengar Blizzard vs. 252 HP / 0 SpD Chansey: 69-82 (9.8 - 11.6%)"
                        );
                    });
                });
            });
        });

        describe("Gen 4", () => {
            inGen(4, (_, calculate, Pokemon, Move, _, _) => {
                test("Basic: Gengar vs. Chansey", () => {
                    var result = calculate(
                        Pokemon("Gengar", new() {
                            item = "Choice Specs",
                            nature = "Timid",
                            evs = new() { spa = 252 },
                            boosts = new() { spa = 1 },
                        }),
                        Pokemon("Chansey", new() {
                            item = "Leftovers",
                            nature = "Calm",
                            evs = new() { hp = 252, spd = 252 },
                        }),
                        Move("Focus Blast")
                    );
                    expect(result.range()).toEqual([408, 482]);
                    expect(result.desc()).toBe(
                        "+1 252 SpA Choice Specs Gengar Focus Blast vs. 252 HP / 252+ SpD Chansey: 408-482 (57.9 - 68.4%) -- guaranteed 2HKO after Leftovers recovery"
                    );
                });
                test("Mold Breaker", () => {
                    var pinsir = Pokemon("Pinsir", new() {
                        item = "Choice Band",
                        nature = "Adamant",
                        ability = "Hyper Cutter",
                        evs = new() { atk = 252 },
                    });
                    var gengar = Pokemon("Gengar", new() {
                        item = "Choice Specs",
                        nature = "Timid",
                        evs = new() { spa = 252 },
                        boosts = new() { spa = 1 },
                    });
                    var earthquake = Move("Earthquake");

                    var result = calculate(pinsir, gengar, earthquake);
                    expect(result.damage.number).toBe(0);

                    pinsir.ability = "Mold Breaker";
                    result = calculate(pinsir, gengar, earthquake);
                    expect(result.range()).toEqual([528, 622]);
                    expect(result.desc()).toBe(
                        "252+ Atk Choice Band Mold Breaker Pinsir Earthquake vs. 0 HP / 0 Def Gengar: 528-622 (202.2 - 238.3%) -- guaranteed OHKO"
                    );

                    pinsir.boosts.atk = 2;
                    gengar.ability = "Unaware";
                    result = calculate(pinsir, gengar, earthquake);
                    expect(result.range()).toEqual([1054, 1240]);
                });
                test("Technicain boost should happen before boosting items", () => {
                    var scizor = Pokemon("Scizor", new() {
                        item = "Insect Plate",
                        ability = "Technician",
                    });
                    var chansey = Pokemon("Chansey");
                    var bugbite = Move("Bug Bite");
                    var result = calculate(scizor, chansey, bugbite);
                    expect(result.desc()).toBe(
                        "0 Atk Insect Plate Technician Scizor Bug Bite vs. 0 HP / 0 Def Chansey: 745-877 (116.2 - 136.8%) -- guaranteed OHKO"
                    );
                });
            });
        });

        describe("Gen 5", () => {
            inGen(5, (_, calculate, Pokemon, Move, _, _) => {
                test("Basic: Gengar vs. Chansey", () => {
                    var result = calculate(
                        Pokemon("Gengar", new() {
                            item = "Choice Specs",
                            nature = "Timid",
                            evs = new() { spa = 252 },
                            boosts = new() { spa = 1 },
                        }),
                        Pokemon("Chansey", new() {
                            item = "Eviolite",
                            nature = "Calm",
                            evs = new() { hp = 252, spd = 252 },
                        }),
                        Move("Focus Blast")
                    );
                    expect(result.range()).toEqual([274, 324]);
                    expect(result.fullDesc("px")).toBe(
                        "+1 252 SpA Choice Specs Gengar Focus Blast vs. 252 HP / 252+ SpD Eviolite Chansey: 274-324 (18 - 22px) -- guaranteed 3HKO"
                    );
                });
                test("Technician with Low Kick", () => {
                    var ambipom = Pokemon("Ambipom", new() { level = 50, ability = "Technician" });
                    var blissey = Pokemon("Blissey", new() { level = 50, evs = new() { hp = 252 } });
                    var result = calculate(ambipom, blissey, Move("Low Kick"));
                    expect(result.range()).toEqual([272, 320]);
                    expect(result.desc()).toBe(
                        "0 Atk Technician Ambipom Low Kick (60 BP) vs. 252 HP / 0 Def Blissey: 272-320 (75.1 - 88.3%) -- guaranteed 2HKO"
                    );

                    var aggron = Pokemon("Aggron", new() { level = 50, evs = new() { hp = 252 } });
                    result = calculate(ambipom, aggron, Move("Low Kick"));
                    expect(result.range()).toEqual([112, 132]);
                    expect(result.desc()).toBe(
                        "0 Atk Ambipom Low Kick (120 BP) vs. 252 HP / 0 Def Aggron: 112-132 (63.2 - 74.5%) -- guaranteed 2HKO"
                    );
                });
            });
        });

        describe("Gen 6", () => {
            inGen(6, (_, calculate, Pokemon, Move, _, _) => {
                test("Basic: Gengar vs. Chansey", () => {
                    var result = calculate(
                        Pokemon("Gengar", new() {
                            item = "Life Orb",
                            nature = "Modest",
                            evs = new() { spa = 252 },
                        }),
                        Pokemon("Chansey", new() {
                            item = "Eviolite",
                            nature = "Bold",
                            evs = new() { hp = 252, def = 252 },
                        }),
                        Move("Sludge Bomb")
                    );
                    expect(result.range()).toEqual([134, 160]);
                    expect(result.desc()).toBe(
                        "252+ SpA Life Orb Gengar Sludge Bomb vs. 252 HP / 0 SpD Eviolite Chansey: 134-160 (19 - 22.7%) -- possible 5HKO"
                    );
                });
            });
        });

        describe("Gen 7", () => {
            inGen(7, (_, calculate, Pokemon, Move, Field, _) => {
                var abomasnow = Pokemon("Abomasnow", new() {
                    item = "Icy Rock",
                    ability = "Snow Warning",
                    nature = "Hasty",
                    evs = new() { atk = 252, spd = 4, spe = 252 },
                });

                var hoopa = Pokemon("Hoopa-Unbound", new() {
                    item = "Choice Band",
                    ability = "Magician",
                    nature = "Jolly",
                    evs = new() { hp = 32, atk = 224, spe = 252 },
                });

                test("Basic: Gengar vs. Chansey", () => {
                    var result = calculate(
                        Pokemon("Gengar", new() {
                            item = "Life Orb",
                            nature = "Modest",
                            evs = new() { spa = 252 },
                            boosts = new() { spa = 3 },
                        }),
                        Pokemon("Chansey", new() {
                            item = "Eviolite",
                            nature = "Bold",
                            evs = new() { hp = 100, spd = 100 },
                            boosts = new() { spd = 1 },
                        }),
                        Move("Sludge Bomb")
                    );
                    expect(result.range()).toEqual([204, 242]);
                    expect(result.desc()).toBe(
                        "+3 252+ SpA Life Orb Gengar Sludge Bomb vs. +1 100 HP / 100 SpD Eviolite Chansey: 204-242 (30.6 - 36.3%) -- 52.9% chance to 3HKO"
                    );
                });

                test("Z-Move critical hits", () => {
                    var zMove = Move("Wood Hammer", new() { useZ = true, isCrit = true });
                    var result = calculate(abomasnow, hoopa, zMove);
                    expect(result.range()).toEqual([555, 654]);
                    expect(result.desc()).toBe(
                        "252 Atk Abomasnow Bloom Doom (190 BP) vs. 32 HP / 0 Def Hoopa-Unbound on a critical hit: 555-654 (179.6 - 211.6%) -- guaranteed OHKO"
                    );
                });

                test("Recoil & Recovery", () => {
                    var result = calculate(abomasnow, hoopa, Move("Wood Hammer"));
                    expect(result.range()).toEqual([234, 276]);
                    expect(result.desc()).toBe(
                        "252 Atk Abomasnow Wood Hammer vs. 32 HP / 0 Def Hoopa-Unbound: 234-276 (75.7 - 89.3%) -- guaranteed 2HKO"
                    );
                    var recoil = result.recoil();
                    expect(recoil.recoil.array).toEqual([24, 28.3]);
                    expect(recoil.text).toBe("24 - 28.3% recoil damage");

                    result = calculate(hoopa, abomasnow, Move("Drain Punch"));
                    expect(result.range()).toEqual([398, 470]);
                    expect(result.desc()).toBe(
                        "224 Atk Choice Band Hoopa-Unbound Drain Punch vs. 0 HP / 0- Def Abomasnow: 398-470 (123.9 - 146.4%) -- guaranteed OHKO"
                    );
                    var recovery = result.recovery();
                    expect(recovery.recovery).toEqual([161, 161]);
                    expect(recovery.text).toBe("52.1 - 52.1% recovered");
                });
                test("Big Root", () => {
                    var bigRoot = Pokemon("Blissey", new() { item = "Big Root" });
                    var result = calculate(bigRoot, abomasnow, Move("Drain Punch"));
                    expect(result.range()).toEqual([38, 46]);
                    expect(result.recovery().recovery).toEqual([24, 29]);
                });
                test("Big Root applies to OHKO", () => {
                    var bigRoot = Pokemon("Blissey", new() { item = "Big Root" });
                    // 100 HP
                    var weak = Pokemon("Abomasnow", new() {
                        item = "Icy Rock",
                        ability = "Snow Warning",
                        nature = "Hasty",
                        evs = new() { atk = 252, spd = 4, spe = 252 },
                        level = 29,
                    });
                    // Guaranteed OHKO
                    var result = calculate(bigRoot, weak, Move("Drain Punch"));
                    expect(result.range()).toEqual([120, 142]);
                    // 100 damage * (50% heal * ~1.3 big root boost = ~64.99% heal) truncates to 64 HP recovered
                    expect(result.recovery().recovery).toEqual([64, 64]);
                });
                test("Loaded Field", () => {
                    var field = Field(new() {
                        gameType = "Doubles",
                        terrain = "Grassy",
                        weather = "Hail",
                        defenderSide = new() {
                            isSR = true,
                            spikes = 1,
                            isLightScreen = true,
                            isSeeded = true,
                            isFriendGuard = true,
                        },
                        attackerSide = new() {
                            isHelpingHand = true,
                            isTailwind = true,
                        },
                    });
                    var result = calculate(abomasnow, hoopa, Move("Blizzard"), field);
                    expect(result.range()).toEqual([50, 59]);
                    expect(result.desc()).toBe(
                        "0 SpA Abomasnow Helping Hand Blizzard vs. 32 HP / 0 SpD Hoopa-Unbound through Light Screen with an ally's Friend Guard: 50-59 (16.1 - 19%)" +
                            " -- guaranteed 3HKO after Stealth Rock, 1 layer of Spikes, hail damage, Leech Seed damage, and Grassy Terrain recovery"
                    );
                });

                test("Wring Out", () => {
                    var smeargle = Pokemon("Smeargle", new() { level = 50, ability = "Technician" });
                    var blissey = Pokemon("Blissey", new() { level = 50, evs = new() { hp = 252 }, curHP = 184 });
                    var result = calculate(smeargle, blissey, Move("Wring Out"));
                    expect(result.range()).toEqual([15, 18]);
                    expect(result.desc()).toBe(
                        "0 SpA Technician Smeargle Wring Out (60 BP) vs. 252 HP / 0 SpD Blissey: 15-18 (4.1 - 4.9%)"
                    );
                });

                test("Mold Breaker", () => {
                    var pinsir = Pokemon("Pinsir", new() {
                        item = "Choice Band",
                        nature = "Adamant",
                        ability = "Hyper Cutter",
                        evs = new() { atk = 252 },
                    });
                    var gengar = Pokemon("Gengar", new() {
                        item = "Choice Specs",
                        nature = "Timid",
                        ability = "Levitate",
                        evs = new() { spa = 252 },
                        boosts = new() { spa = 1 },
                    });
                    var earthquake = Move("Earthquake");

                    var result = calculate(pinsir, gengar, earthquake);
                    expect(result.damage.number).toBe(0);

                    pinsir.ability = "Mold Breaker";
                    result = calculate(pinsir, gengar, earthquake);
                    expect(result.range()).toEqual([528, 622]);
                    expect(result.desc()).toBe(
                        "252+ Atk Choice Band Mold Breaker Pinsir Earthquake vs. 0 HP / 0 Def Gengar: 528-622 (202.2 - 238.3%) -- guaranteed OHKO"
                    );

                    pinsir.boosts.atk = 2;
                    gengar.ability = "Unaware";
                    result = calculate(pinsir, gengar, earthquake);
                    expect(result.range()).toEqual([1054, 1240]);
                });

                test("16-bit Overflow", () => {
                    var result = calculate(
                        Pokemon("Mewtwo-Mega-Y", new() { evs = new() { spa = 196 } }),
                        Pokemon("Wynaut", new() { level = 1, boosts = new() { spd = -6 } }),
                        Move("Fire Blast"),
                        Field(new() { attackerSide = new() { isHelpingHand = true } })
                    );
                    expect(result.damage.array).toEqual([
                        55725, 56380, 57036, 57691,
                        58347, 59003, 59658, 60314,
                        60969, 61625, 62281, 62936,
                        63592, 64247, 64903, 23, // <- overflow: 65559 & 0xFFFF
                    ]);
                });

                test("32-bit Overflow", () => {
                    var kyogre = Pokemon("Kyogre", new() {
                        ability = "Water Bubble",
                        item = "Choice Specs",
                        curHP = 340, // we need 149 base power Water Spout
                        ivs = new() { spa = 6 }, // we need 311 Spa
                        boosts = new() { spa = 6 },
                    });
                    var wynaut = Pokemon("Wynaut", new() { level = 1, boosts = new() { spd = -6 } });
                    var waterSpout = Move("Water Spout");
                    var field = Field(new() { weather = "Rain", attackerSide = new() { isHelpingHand = true } });

                    expect(calculate(kyogre, wynaut, waterSpout, field).range()).toEqual([55, 66]);

                    kyogre = Pokemon("Kyogre", ((State.Pokemon)kyogre) with { overrides = new() { types = ["Normal"] } });
                    expect(calculate(kyogre, wynaut, waterSpout, field).range()).toEqual([37, 44]);
                });
            });
        });

        describe("Gen 8", () => {
            inGen(8, (_, calculate, Pokemon, Move, Field, _) => {
                test("Basic: Gengar vs. Chansey", () => {
                    var result = calculate(
                        Pokemon("Gengar", new() {
                            item = "Life Orb",
                            nature = "Modest",
                            evs = new() { spa = 252 },
                            boosts = new() { spa = 3 },
                        }),
                        Pokemon("Chansey", new() {
                            item = "Eviolite",
                            nature = "Bold",
                            evs = new() { hp = 100, spd = 100 },
                            boosts = new() { spd = 1 },
                        }),
                        Move("Sludge Bomb")
                    );
                    expect(result.range()).toEqual([204, 242]);
                    expect(result.desc()).toBe(
                        "+3 252+ SpA Life Orb Gengar Sludge Bomb vs. +1 100 HP / 100 SpD Eviolite Chansey: 204-242 (30.6 - 36.3%) -- 52.9% chance to 3HKO"
                    );
                });

                test("Knock Off vs. Silvally", () => {
                    var sawk = Pokemon("Sawk", new() { ability = "Mold Breaker", evs = new() { atk = 252 } });
                    var silvally = Pokemon("Silvally-Dark", new() { item = "Dark Memory" });
                    var knockoff = Move("Knock Off");
                    var result = calculate(sawk, silvally, knockoff);
                    expect(result.desc()).toBe(
                        "252 Atk Sawk Knock Off vs. 0 HP / 0 Def Silvally-Dark: 36-43 (10.8 - 12.9%) -- possible 8HKO"
                    );
                });

                test("-ate Abilities", () => {
                    var sylveon = Pokemon("Sylveon", new() { ability = "Pixilate", evs = new() { spa = 252 } });
                    var silvally = Pokemon("Silvally");
                    var hypervoice = Move("Hyper Voice");
                    var result = calculate(sylveon, silvally, hypervoice);
                    expect(result.desc()).toBe(
                        "252 SpA Pixilate Sylveon Hyper Voice vs. 0 HP / 0 SpD Silvally: 165-195 (49.8 - 58.9%) -- 99.6% chance to 2HKO"
                    );
                });

                test("% chance to OHKO", () => {
                    var abomasnow = Pokemon("Abomasnow", new() {
                        level = 55,
                        item = "Choice Specs",
                        evs = new() { spa = 252 },
                    });
                    var deerling = Pokemon("Deerling", new() { evs = new() { hp = 36 } });
                    var blizzard = Move("Blizzard");
                    var hail = Field(new() { weather = "Hail" });
                    var result = calculate(abomasnow, deerling, blizzard, hail);
                    expect(result.desc()).toBe(
                        "Lvl 55 252 SpA Choice Specs Abomasnow Blizzard vs. 36 HP / 0 SpD Deerling: 236-278 (87.4 - 102.9%) -- 25% chance to OHKO (56.3% chance to OHKO after hail damage)"
                    );
                });

                test("% chance to OHKO with Leftovers", () => {
                    var kyurem = Pokemon("Kyurem", new() {
                        level = 100,
                        item = "Choice Specs",
                        evs = new() { spa = 252 },
                    });
                    var jirachi = Pokemon("Jirachi", new() { item = "Leftovers" });
                    var earthpower = Move("Earth Power");
                    var result = calculate(kyurem, jirachi, earthpower);
                    expect(result.desc()).toBe(
                        "252 SpA Choice Specs Kyurem Earth Power vs. 0 HP / 0 SpD Jirachi: 294-348 (86.2 - 102%) -- 12.5% chance to OHKO"
                    );
                });

                test("Technician with Low Kick", () => {
                    var ambipom = Pokemon("Ambipom", new() { level = 50, ability = "Technician" });
                    var blissey = Pokemon("Blissey", new() { level = 50, evs = new() { hp = 252 } });
                    var result = calculate(ambipom, blissey, Move("Low Kick"));
                    expect(result.range()).toEqual([272, 320]);
                    expect(result.desc()).toBe(
                        "0 Atk Technician Ambipom Low Kick (60 BP) vs. 252 HP / 0 Def Blissey: 272-320 (75.1 - 88.3%) -- guaranteed 2HKO"
                    );

                    var aggron = Pokemon("Aggron", new() { level = 50, evs = new() { hp = 252 } });
                    result = calculate(ambipom, aggron, Move("Low Kick"));
                    expect(result.range()).toEqual([112, 132]);
                    expect(result.desc()).toBe(
                        "0 Atk Ambipom Low Kick (120 BP) vs. 252 HP / 0 Def Aggron: 112-132 (63.2 - 74.5%) -- guaranteed 2HKO"
                    );
                });
            });
        });

        describe("Gen 9", () => {
            inGen(9, (_, calculate, Pokemon, Move, Field, _) => {
                test("Supreme Overlord", () => {
                    var kingambit = Pokemon("Kingambit", new() { level = 100, ability = "Supreme Overlord", alliesFainted = 0 });
                    var aggron = Pokemon("Aggron", new() { level = 100 });
                    var result = calculate(kingambit, aggron, Move("Iron Head"));
                    expect(result.range()).toEqual([67, 79]);
                    expect(result.desc()).toBe(
                        "0 Atk Kingambit Iron Head vs. 0 HP / 0 Def Aggron: 67-79 (23.8 - 28.1%) -- 91.2% chance to 4HKO"
                    );
                    kingambit.alliesFainted = 5;
                    result = calculate(kingambit, aggron, Move("Iron Head"));
                    expect(result.range()).toEqual([100, 118]);
                    expect(result.desc()).toBe(
                        "0 Atk Supreme Overlord 5 allies fainted Kingambit Iron Head vs. 0 HP / 0 Def Aggron: 100-118 (35.5 - 41.9%) -- guaranteed 3HKO"
                    );
                    kingambit.alliesFainted = 10;
                    result = calculate(kingambit, aggron, Move("Iron Head"));
                    expect(result.range()).toEqual([100, 118]);
                    expect(result.desc()).toBe(
                        "0 Atk Supreme Overlord 5 allies fainted Kingambit Iron Head vs. 0 HP / 0 Def Aggron: 100-118 (35.5 - 41.9%) -- guaranteed 3HKO"
                    );
                });
                test("Electro Drift/Collision Course boost on Super Effective hits", () => {
                    var attacker = Pokemon("Arceus"); // same stats in each offense, does not get stab on fighting or electric
                    var defender = Pokemon("Mew"); // neutral to both
                    double[] calc(global::Smogon.Calc.Move? move = null) => calculate(attacker, defender, move ?? Move("Electro Drift")).range();
                    // 1x effectiveness should be identical to just using a 100 BP move
                    var neutral = calc();
                    var fusionBolt = Move("Fusion Bolt");
                    expect(calc(fusionBolt)).toEqual(neutral);
                    // 2x effectiveness
                    defender = Pokemon("Manaphy");
                    var se = calc();
                    // expect some sort of boost compared to the control
                    expect(calc(fusionBolt)).not.toEqual(se);
                    // tera should be able to revoke the boost
                    defender.teraType = "Normal";
                    expect(calc()).toEqual(neutral);
                    // check if secondary type resist is handled
                    var cc = Move("Collision Course"); // Fighting type
                    defender = Pokemon("Jirachi"); // Steel / Psychic is neutral to fighting, so no boost
                    expect(calc(cc)).toEqual(neutral);
                    // tera should cause the boost to be applied
                    defender.teraType = "Normal";
                    expect(calc(cc)).toEqual(se);
                });
                void testQP(string ability, State.Field? field = null) {
                    test($"{ability} should take into account boosted stats by default", () => {
                        var attacker = Pokemon("Iron Leaves", new() { ability = ability, boostedStat = "auto", boosts = new() { spa = 6 } });
                        // highest stat = defense
                        var defender = Pokemon("Iron Treads", new() { ability = ability, boostedStat = "auto", boosts = new() { spd = 6 } });

                        var result = calculate(attacker, defender, Move("Leaf Storm"), Field(field)).rawDesc;
                        expect(result.attackerAbility).toBe(ability);
                        expect(result.defenderAbility).toBe(ability);

                        result = calculate(attacker, defender, Move("Psyblade"), Field(field)).rawDesc;
                        expect(result.attackerAbility).toBeUndefined();
                        expect(result.defenderAbility).toBeUndefined();
                    });
                }
                void testQPOverride(string ability, State.Field? field = null) {
                    test($"{ability} should be able to be overridden with boostedStat", () => {
                        var attacker = Pokemon("Flutter Mane", new() { ability = ability, boostedStat = "atk", boosts = new() { spa = 6 } });
                        // highest stat = defense
                        var defender = Pokemon("Walking Wake", new() { ability = ability, boostedStat = "def", boosts = new() { spd = 6 } });

                        var result = calculate(attacker, defender, Move("Leaf Storm"), Field(field)).rawDesc;
                        expect(result.attackerAbility).toBeUndefined();
                        expect(result.defenderAbility).toBeUndefined();

                        result = calculate(attacker, defender, Move("Psyblade"), Field(field)).rawDesc;
                        expect(result.attackerAbility).toBe(ability);
                        expect(result.defenderAbility).toBe(ability);
                    });
                }
                testQP("Quark Drive", new() { terrain = "Electric" });
                testQP("Protosynthesis", new() { weather = "Sun" });
                testQPOverride("Quark Drive", new() { terrain = "Electric" });
                testQPOverride("Protosynthesis", new() { weather = "Sun" });
                test("Meteor Beam/Electro Shot", () => {
                    var defender = Pokemon("Arceus");
                    var testCase = (State.Pokemon options, double expected) => {
                        var result = calculate(Pokemon("Archaludon", options), defender, Move("Meteor Beam"));
                        expect(result.attacker.boosts.spa).toBe(expected);
                        result = calculate(Pokemon("Archaludon", options), defender, Move("Electro Shot"));
                        expect(result.attacker.boosts.spa).toBe(expected);
                    };
                    testCase(new(), 1); // raises by 1
                    testCase(new() { boosts = new() { spa = 6 } }, 6); // caps at +6
                    testCase(new() { ability = "Simple" }, 2);
                    testCase(new() { ability = "Contrary" }, -1);
                });
                test("Activating Protosynthesis with sun should not affect damage of Poltergeist and Knock Off", () => {
                    var attacker = Pokemon("Smeargle");
                    var defender = Pokemon("Gouging Fire", new() { ability = "Protosynthesis", item = "Blunder Policy" });
                    var field = Field(new() {
                        weather = "Sun",
                    });

                    var knockOff = calculate(attacker, defender, Move("Knock Off"), field);
                    expect(knockOff.rawDesc.moveBP).toBe(97.5);

                    var poltergeist = calculate(attacker, defender, Move("Poltergeist"), field);
                    expect(poltergeist.move.bp).toBe(110);
                });
                test("Activating Quark Drive with Electric Terrain should not affect damage of Poltergeist and Knock Off", () => {
                    var attacker = Pokemon("Smeargle");
                    var defender = Pokemon("Iron Valiant", new() { ability = "Quark Drive", item = "Blunder Policy" });
                    var field = Field(new() {
                        weather = "Sun",
                    });

                    var knockOff = calculate(attacker, defender, Move("Knock Off"), field);
                    expect(knockOff.rawDesc.moveBP).toBe(97.5);

                    var poltergeist = calculate(attacker, defender, Move("Poltergeist"), field);
                    expect(poltergeist.move.bp).toBe(110);
                });
                test("Revelation Dance should change type if Pokemon Terastallized", () => {
                    var attacker = Pokemon("Oricorio-Pom-Pom");
                    var defender = Pokemon("Sandaconda");
                    var result = calculate(attacker, defender, Move("Revelation Dance"));
                    expect(result.move.type).toBe("Electric");

                    attacker.teraType = "Water";
                    result = calculate(attacker, defender, Move("Revelation Dance"));
                    expect(result.move.type).toBe("Water");
                });
                test("Psychic Noise should disable healing effects", () => {
                    var attacker = Pokemon("Mewtwo");
                    var defender = Pokemon("Regigigas", new() { ability = "Poison Heal", item = "Leftovers", status = "tox" });
                    var result = calculate(attacker, defender, Move("Psychic Noise"), Field(new() { terrain = "Grassy", attackerSide = new() { isSeeded = true } }));
                    expect(result.desc()).toBe("0 SpA Mewtwo Psychic Noise vs. 0 HP / 0 SpD Regigigas: 109-129 (30.1 - 35.7%) -- 31.2% chance to 3HKO");
                });

                test("Flower Gift, Power Spot, Battery, and switching boosts shouldn't have double spaces", () => {
                    var attacker = Pokemon("Weavile");
                    var defender = Pokemon("Vulpix");
                    var field = Field(new() {
                        weather = "Sun",
                        attackerSide = new() {
                            isFlowerGift = true,
                            isPowerSpot = true,
                        },
                        defenderSide = new() {
                            isSwitching = "out",
                        },
                    });
                    var result = calculate(attacker, defender, Move("Pursuit"), field);

                    expect(result.desc()).toBe(
                        "0 Atk Weavile with an ally's Flower Gift Power Spot boosted switching boosted Pursuit (80 BP) vs. 0 HP / 0 Def Vulpix in Sun: 399-469 (183.8 - 216.1%) -- guaranteed OHKO"
                    );
                });

                test("Wind Rider should give an Attack boost in Tailwind", () => {
                    var attacker = Pokemon("Brambleghast", new() { ability = "Wind Rider" });
                    var defender = Pokemon("Brambleghast", new() { ability = "Wind Rider" });
                    var field = Field(new() {
                        attackerSide = new() {
                            isTailwind = true,
                        },
                    });

                    var result = calculate(attacker, defender, Move("Power Whip"), field);

                    expect(attacker.boosts.atk).toBe(0);
                    expect(result.attacker.boosts.atk).toBe(1);
                });
                describe("Terastallization", () => {
                    describe("Terastallization Base Power boost", () => {
                        var pokemon = Pokemon("Arceus", new() { teraType = "Normal" });
                        test("Moves under 40 Base Power should be boosted to 60 Base Power", () => {
                            expect(calculate(pokemon, pokemon, Move("Scratch")).rawDesc.moveBP).toBe(60);
                        });
                        test("Multihit moves don't get their Base Power boosted", () => {
                            expect(calculate(pokemon, pokemon, Move("Spike Cannon")).rawDesc.moveBP).toBeUndefined();
                        });
                        test("Priority moves don't get their Base Power boosted", () => {
                            expect(calculate(pokemon, pokemon, Move("Quick Attack")).rawDesc.moveBP).toBeUndefined();
                        });
                    });
                    test("Pokemon with moves affected by Triage should still have their BP boosted", () => {
                        var pokemon = Pokemon("Comfey", new() { ability = "Triage", teraType = "Fairy" });
                        expect(calculate(pokemon, pokemon, Move("Draining Kiss")).rawDesc.moveBP).toBe(60);

                        pokemon.teraType = "Grass";
                        expect(calculate(pokemon, pokemon, Move("Absorb")).rawDesc.moveBP).toBe(60);

                        pokemon.teraType = "Stellar";
                        expect(calculate(pokemon, pokemon, Move("Draining Kiss", new() { isStellarFirstUse = true })).rawDesc.moveBP).toBe(60);
                        expect(calculate(pokemon, pokemon, Move("Absorb", new() { isStellarFirstUse = true })).rawDesc.moveBP).toBe(60);
                    });
                    test("Pokemon with moves affected by Gale Wings should still have their BP boosted", () => {
                        var pokemon = Pokemon("Talonflame", new() { ability = "Gale Wings", teraType = "Flying" });
                        expect(calculate(pokemon, pokemon, Move("Peck")).rawDesc.moveBP).toBe(60);

                        pokemon.teraType = "Stellar";
                        expect(calculate(pokemon, pokemon, Move("Peck", new() { isStellarFirstUse = true })).rawDesc.moveBP).toBe(60);
                    });
                });
                describe("Tera Stellar", () => {
                    var terastal = Pokemon("Arceus", new() { teraType = "Stellar" });
                    var control = Pokemon("Arceus");
                    test("should only be displayed on defender for Stellar attacks", () => {
                        expect(calculate(control, terastal, Move("Tera Blast"))
                            .rawDesc
                            .defenderTera).toBeUndefined();
                        expect(calculate(terastal, terastal, Move("Tera Blast"))
                            .rawDesc
                            .defenderTera).toBeDefined();
                        // make sure that it isn't caring about stellar first use
                        expect(calculate(terastal, terastal, Move("Tera Blast", new() { isStellarFirstUse = true }))
                            .rawDesc
                            .defenderTera).toBeDefined();
                        expect(calculate(control, terastal, Move("Tera Blast", new() { isStellarFirstUse = true }))
                            .rawDesc
                            .defenderTera).toBeUndefined();
                    });
                    test("should not be displayed for non-boosted attacks", () => expect(
                        calculate(terastal, control, Move("Judgment", new() { isStellarFirstUse = false }))
                            .rawDesc
                            .attackerTera
                    ).toBeUndefined());
                    test("should distinguish between first use for Tera Blast", () => {
                        // I don't exactly care what the difference is
                        var result = new[] { true, false }.Select(isStellarFirstUse =>
                            calculate(terastal, control, Move("Tera Blast", new() { isStellarFirstUse = isStellarFirstUse }))
                                .rawDesc
                                .isStellarFirstUse).ToArray();
                        expect(result[0]).not.toEqual(result[1]);
                    });
                    test("should boost the Base Power of moves under 60 Base Power if it's the first use of the move", () => {
                        expect(calculate(terastal, control, Move("Water Gun", new() { isStellarFirstUse = true })).rawDesc.moveBP).toBe(60);
                        expect(calculate(terastal, control, Move("Water Gun", new() { isStellarFirstUse = false })).rawDesc.moveBP).toBeUndefined();
                        expect(calculate(terastal, control, Move("Scratch", new() { isStellarFirstUse = true })).rawDesc.moveBP).toBe(60);
                        expect(calculate(terastal, control, Move("Scratch", new() { isStellarFirstUse = false })).rawDesc.moveBP).toBeUndefined();
                    });
                    describe("should boost the base Power of moves weakened in Terrain", () => {
                        test("Dragon-type moves in Misty Terrain", () => {
                            var pokemon = Pokemon("Dracovish", new() { teraType = "Stellar" });
                            expect(calculate(pokemon, pokemon, Move("Dragon Rush", new() { isStellarFirstUse = true }), Field(new() { terrain = "Misty" })).rawDesc.moveBP).toBe(60);
                        });
                        test("Earthquake in Grassy Terrain", () => {
                            var pokemon = Pokemon("Dracovish", new() { teraType = "Stellar" });
                            expect(calculate(pokemon, pokemon, Move("Earthquake", new() { isStellarFirstUse = true }), Field(new() { terrain = "Grassy" })).rawDesc.moveBP).toBe(60);
                        });
                    });
                });
                describe("Nihil Light is neutral to Fairy-types", () => {
                    var attacker = Pokemon("Zygarde-Mega", new() { teraType = "Electric" });
                    var nihilLight = Move("Nihil Light");
                    var otherMove = Move("Electro Drift");

                    test("On a Pokemon otherwise neutral to Dragon", () => {
                        var defender = Pokemon("Arceus-Fairy");

                        var nihilResult = calculate(attacker, defender, nihilLight);
                        var otherResult = calculate(attacker, defender, otherMove);

                        var nihilRange = nihilResult.range();
                        var otherRange = otherResult.range();
                        expect(nihilRange[0]).toBe(otherRange[0]);
                        expect(nihilRange[1]).toBe(otherRange[1]);
                    });

                    test("On a Pokemon otherwise resistant to Dragon", () => {
                        var defender = Pokemon("Mawile");

                        var nihilResult = calculate(attacker, defender, nihilLight);
                        var otherResult = calculate(attacker, defender, otherMove);

                        var nihilRange = nihilResult.range();
                        var otherRange = otherResult.range();
                        expect(nihilRange[0]).toBeLessThan(otherRange[0]);
                        expect(nihilRange[1]).toBeLessThan(otherRange[1]);
                    });

                    test("On a Pokemon otherwise weak to Dragon", () => {
                        var defender = Pokemon("Altaria-Mega");

                        var nihilResult = calculate(attacker, defender, nihilLight);
                        var otherResult = calculate(attacker, defender, otherMove);

                        var nihilRange = nihilResult.range();
                        var otherRange = otherResult.range();
                        expect(nihilRange[0]).toBeGreaterThan(otherRange[0]);
                        expect(nihilRange[1]).toBeGreaterThan(otherRange[1]);
                    });
                });
            });
            describe("Descriptions", () => {
                inGen(9, (gen, calculate, Pokemon, Move, _, _) => {
                    test("displayed chances should not round to 100%", () => {
                        var result = calculate(
                            Pokemon("Xerneas", new() { item = "Choice Band", nature = "Adamant", evs = new() { atk = 252 } }),
                            Pokemon("Necrozma-Dusk-Mane", new() { nature = "Impish", evs = new() { hp = 252, def = 252 } }),
                            Move("Close Combat")
                        );
                        expect(result.kochance().chance).toBeGreaterThanOrEqual(0.9995);
                        expect(result.kochance().text).toBe("99.9% chance to 3HKO");
                    });
                    test("displayed chances should not round to 0%", () => {
                        var result = calculate(
                            Pokemon("Deoxys-Attack", new() { evs = new() { spa = 44 } }),
                            Pokemon("Blissey", new() { nature = "Calm", evs = new() { hp = 252, spd = 252 } }),
                            Move("Psycho Boost")
                        );
                        expect(result.kochance().chance).toBeLessThan(0.005); // it would round down.
                        expect(result.kochance().text).toBe("0.1% chance to 4HKO");
                    });
                });
            });
            describe("Some moves should break screens before doing damage", () => {
                inGens([3, 9], (_, calculate, Pokemon, Move, Field, _) => {
                    test("Brick Break should break screens", () => {
                        var pokemon = Pokemon("Mew");

                        var brickBreak = Move("Brick Break");
                        var otherMove = Move("Vital Throw", new() { overrides = new() { basePower = 75 } });

                        var field = Field(new() { defenderSide = new() { isReflect = true } });

                        var brickBreakResult = calculate(pokemon, pokemon, brickBreak, field);
                        expect(brickBreakResult.field.defenderSide.isReflect).toBe(false);

                        var otherMoveResult = calculate(pokemon, pokemon, otherMove, field);
                        expect(otherMoveResult.field.defenderSide.isReflect).toBe(true);

                        expect(brickBreakResult.range()[0]).toBeGreaterThan(otherMoveResult.range()[0]);
                        expect(brickBreakResult.range()[1]).toBeGreaterThan(otherMoveResult.range()[1]);
                    });
                });
                inGens([7, 9], (_, calculate, Pokemon, Move, Field, _) => {
                    test("Psychic Fangs should break screens", () => {
                        var pokemon = Pokemon("Mew");

                        var psychicFangs = Move("Psychic Fangs");
                        var otherMove = Move("Zen Headbutt", new() { overrides = new() { basePower = 75 } });

                        var field = Field(new() { defenderSide = new() { isReflect = true } });

                        var psychicFangsResult = calculate(pokemon, pokemon, psychicFangs, field);
                        expect(psychicFangsResult.field.defenderSide.isReflect).toBe(false);

                        var otherMoveResult = calculate(pokemon, pokemon, otherMove, field);
                        expect(otherMoveResult.field.defenderSide.isReflect).toBe(true);

                        expect(psychicFangsResult.range()[0]).toBeGreaterThan(otherMoveResult.range()[0]);
                        expect(psychicFangsResult.range()[1]).toBeGreaterThan(otherMoveResult.range()[1]);
                    });
                });
                inGen(9, (_, calculate, Pokemon, Move, Field, _) => {
                    test("Raging Bull should break screens", () => {
                        var pokemon = Pokemon("Tauros-Paldea-Aqua");

                        var ragingBull = Move("Raging Bull");
                        var otherMove = Move("Waterfall", new() { overrides = new() { basePower = 90 } });

                        var field = Field(new() { defenderSide = new() { isReflect = true } });

                        var ragingBullResult = calculate(pokemon, pokemon, ragingBull, field);
                        expect(ragingBullResult.field.defenderSide.isReflect).toBe(false);

                        var otherMoveResult = calculate(pokemon, pokemon, otherMove, field);
                        expect(otherMoveResult.field.defenderSide.isReflect).toBe(true);

                        expect(ragingBullResult.range()[0]).toBeGreaterThan(otherMoveResult.range()[0]);
                        expect(ragingBullResult.range()[1]).toBeGreaterThan(otherMoveResult.range()[1]);
                    });
                });
            });
        });

        describe("Champions", () => {
            inGen(0, (_, calculate, Pokemon, Move, Field, _) => {
                describe("Mega Sol", () => {
                    var attacker = Pokemon("Meganium-Mega", new() { ability = "Mega Sol", item = "Meganiumite" });

                    describe("Should use Fire-type Weather Ball in any weather", () => {
                        var move = Move("Weather Ball");

                        var defender = Pokemon("Tyranitar", new() { ability = "Sand Stream" });
                        var sandField = Field(new() { weather = "Sand" });

                        var result = calculate(attacker, defender, move, sandField);

                        expect(result.move.type).toBe("Fire");
                    });

                    describe("Should make Solar Beam full-power in any weather", () => {
                        var move = Move("Solar Beam");

                        var sandDefender = Pokemon("Tyranitar", new() { ability = "Sand Stream" });
                        var sandField = Field(new() { weather = "Sand" });
                        var sandResult = calculate(attacker, sandDefender, move, sandField);

                        expect(sandResult.move.bp).toBe(move.bp);
                    });

                    describe("Should reduce the damage of Water-type attacks", () => {
                        var move = Move("Hydro Pump");

                        var defender = Pokemon("Tyranitar", new() { ability = "Unnerve" });
                        var megaSolResult = calculate(attacker, defender, move);

                        var noMegaSol = Pokemon("Meganium-Mega", new() { ability = "Leaf Guard" });
                        var noMegaSolResult = calculate(noMegaSol, defender, move);

                        expect(megaSolResult.range()[0]).toBeLessThan(noMegaSolResult.range()[0]);
                        expect(megaSolResult.range()[1]).toBeLessThan(noMegaSolResult.range()[1]);
                    });

                    describe("Should neutralize Sp. Def boost from sand", () => {
                        var move = Move("Giga Drain");

                        var sandDefender = Pokemon("Tyranitar", new() { ability = "Sand Stream" });
                        var sandField = Field(new() { weather = "Sand" });
                        var sandResult = calculate(attacker, sandDefender, move, sandField);

                        var noSandDefender = Pokemon("Tyranitar", new() { ability = "Unnerve" });
                        var noSandField = Field(new() { weather = null });
                        var noSandResult = calculate(attacker, noSandDefender, move, noSandField);

                        expect(sandResult.range()[0]).toEqual(noSandResult.range()[0]);
                        expect(sandResult.range()[1]).toEqual(noSandResult.range()[1]);
                    });

                    describe("Should neutralize Def boost from snow", () => {
                        var move = Move("Body Slam");

                        var snowDefender = Pokemon("Abomasnow", new() { ability = "Snow Warning" });
                        var snowField = Field(new() { weather = "Snow" });
                        var snowResult = calculate(attacker, snowDefender, move, snowField);

                        var noSnowDefender = Pokemon("Abomasnow", new() { ability = "Soundproof" });
                        var noSnowField = Field(new() { weather = null });
                        var noSnowResult = calculate(attacker, noSnowDefender, move, noSnowField);

                        expect(snowResult.range()[0]).toEqual(noSnowResult.range()[0]);
                        expect(snowResult.range()[1]).toEqual(noSnowResult.range()[1]);
                    });
                });

                test("items absent from the format should not crash the calc", () => {
                    var attacker = Pokemon("Kingambit", new() { nature = "Adamant" });
                    var holder = Pokemon("Incineroar", new() { nature = "Impish", item = "Black Sludge" });
                    var result = calculate(attacker, holder, Move("Iron Head"));
                    expect(result.range()[1]).toBeGreaterThan(0);

                    var vsHolder = calculate(attacker, holder, Move("Knock Off"));
                    var vsItemless = calculate(attacker, Pokemon("Incineroar", new() { nature = "Impish" }), Move("Knock Off"));
                    expect(vsHolder.range()[1]).toBeGreaterThan(vsItemless.range()[1]);
                });
            });
        });
    }
}
