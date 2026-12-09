using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Items;
using static Smogon.Calc.Mechanics.Util;

namespace Smogon.Calc.Mechanics;

public static class Gen12
{
    public static Result calculateRBYGSC(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field
    )
    {
        computeFinalStats(gen, attacker, defender, field, "atk", "def", "spa", "spd", "spe");

        var desc = new RawDesc
        {
            attackerName = attacker.name,
            moveName = move.name,
            defenderName = defender.name,
        };

        var result = new Result(gen, attacker, defender, move, field, 0, desc);

        if (move.category == "Status")
        {
            return result;
        }

        if (field.defenderSide.isProtected)
        {
            desc.isProtected = true;
            return result;
        }

        if (move.name == "Pain Split")
        {
            var average = Math.Floor((attacker.curHP() + defender.curHP()) / 2);
            var damageInner = Math.Max(0, defender.curHP() - average);
            result.damage = damageInner;
            return result;
        }

        // Fixed damage moves (eg. Night Shade) ignore type effectiveness in Gen 1
        if (gen.num == 1)
        {
            var fixedDamage = handleFixedDamageMoves(attacker, move);
            if (JS.truthy(fixedDamage))
            {
                result.damage = fixedDamage;
                return result;
            }
        }

        string[] typeEffectivenessPrecedenceRules =
        [
            "Normal",
            "Fire",
            "Water",
            "Electric",
            "Grass",
            "Ice",
            "Fighting",
            "Poison",
            "Ground",
            "Flying",
            "Psychic",
            "Bug",
            "Rock",
            "Ghost",
            "Dragon",
            "Dark",
            "Steel",
        ];

        var firstDefenderType = defender.types[0];
        var secondDefenderType = JS.at(defender.types, 1);

        if (JS.truthy(secondDefenderType) && firstDefenderType != secondDefenderType && gen.num == 2)
        {
            var firstTypePrecedence = Array.IndexOf(typeEffectivenessPrecedenceRules, firstDefenderType);
            var secondTypePrecedence = Array.IndexOf(typeEffectivenessPrecedenceRules, secondDefenderType);

            if (firstTypePrecedence > secondTypePrecedence)
            {
                (firstDefenderType, secondDefenderType) = (secondDefenderType, firstDefenderType);
            }
        }

        var type1Effectiveness =
            getMoveEffectiveness(gen, move, firstDefenderType, field.defenderSide.isForesight);
        var type2Effectiveness = JS.truthy(secondDefenderType)
            ? getMoveEffectiveness(gen, move, secondDefenderType, field.defenderSide.isForesight)
            : 1;
        var typeEffectiveness = type1Effectiveness * type2Effectiveness;

        if (typeEffectiveness == 0)
        {
            return result;
        }

        if (gen.num == 2)
        {
            var fixedDamage = handleFixedDamageMoves(attacker, move);
            if (JS.truthy(fixedDamage))
            {
                result.damage = fixedDamage;
                return result;
            }
        }

        if (move.hits > 1)
        {
            desc.hits = move.hits;
        }
        // Triple Kick's damage increases by 10 after each consecutive hit (10, 20, 30), this is a hack
        if (move.name == "Triple Kick")
        {
            move.bp = move.hits == 2 ? 15 : move.hits == 3 ? 20 : 10;
            desc.moveBP = move.bp;
        }

        // Flail and Reversal are variable BP and never crit
        if (move.named("Flail", "Reversal"))
        {
            move.isCrit = false;
            var p = Math.Floor((48 * attacker.curHP()) / attacker.maxHP());
            move.bp = p <= 1 ? 200 : p <= 4 ? 150 : p <= 9 ? 100 : p <= 16 ? 80 : p <= 32 ? 40 : 20;
            desc.moveBP = move.bp;
        }
        else if (move.named("Present") && !JS.truthy(move.bp))
        {
            // Present is technically 0 BP so we default to 40 in that case, but the UI may override the
            // base power in order to simulate the scenarios where it is 80 or 120 BP.
            move.bp = 40;
        }

        if (move.bp == 0)
        {
            return result;
        }

        var isPhysical = move.category == "Physical";
        var attackStat = isPhysical ? "atk" : "spa";
        var defenseStat = isPhysical ? "def" : "spd";
        var at = attacker.stats[attackStat];
        var df = defender.stats[defenseStat];

        // Whether we ignore Reflect, Light Screen, stat stages, and burns if attack is a crit differs
        // by gen - in gen 2 we also need to check that the attacker does not have stat stage advantage
        var ignoreMods = move.isCrit &&
            (gen.num == 1 ||
            (gen.num == 2 && attacker.boosts[attackStat] <= defender.boosts[defenseStat]));

        var lv = attacker.level;
        if (ignoreMods)
        {
            at = attacker.rawStats[attackStat];
            df = defender.rawStats[defenseStat];
            if (gen.num == 1)
            {
                lv *= 2;
                desc.isCritical = true;
            }
        }
        else
        {
            if (attacker.boosts[attackStat] != 0) desc.attackBoost = attacker.boosts[attackStat];
            if (defender.boosts[defenseStat] != 0) desc.defenseBoost = defender.boosts[defenseStat];
            if (isPhysical && attacker.hasStatus("brn"))
            {
                at = Math.Floor(at / 2);
                desc.isBurned = true;
            }
        }

        if (move.named("Explosion", "Self-Destruct"))
        {
            df = Math.Floor(df / 2);
        }

        if (!ignoreMods)
        {
            if (isPhysical && field.defenderSide.isReflect)
            {
                df *= 2;
                desc.isReflect = true;
            }
            else if (!isPhysical && field.defenderSide.isLightScreen)
            {
                df *= 2;
                desc.isLightScreen = true;
            }
        }

        if ((attacker.named("Pikachu") && attacker.hasItem("Light Ball") && !isPhysical) ||
            (attacker.named("Cubone", "Marowak") && attacker.hasItem("Thick Club") && isPhysical))
        {
            at *= 2;
            desc.attackerItem = attacker.item;
        }

        if (at > 255 || df > 255)
        {
            at = Math.Floor(at / 4) % 256;
            df = Math.Floor(df / 4) % 256;
        }

        // Gen 2 Present has a glitched damage calculation using the secondary types of the Pokemon
        // for the Attacker's Level and Defender's Defense.
        if (move.named("Present"))
        {
            var lookup = new Dictionary<string, double>
            {
                ["Normal"] = 0, ["Fighting"] = 1, ["Flying"] = 2, ["Poison"] = 3, ["Ground"] = 4, ["Rock"] = 5, ["Bug"] = 7,
                ["Ghost"] = 8, ["Steel"] = 9, ["???"] = 19, ["Fire"] = 20, ["Water"] = 21, ["Grass"] = 22, ["Electric"] = 23,
                ["Psychic"] = 24, ["Ice"] = 25, ["Dragon"] = 26, ["Dark"] = 27,
            };

            at = 10;
            df = Math.Max(lookup.GetValueOrDefault(JS.truthy(JS.at(attacker.types, 1)) ? JS.at(attacker.types, 1)! : attacker.types[0], double.NaN), 1);
            lv = Math.Max(lookup.GetValueOrDefault(JS.truthy(JS.at(defender.types, 1)) ? JS.at(defender.types, 1)! : defender.types[0], double.NaN), 1);
        }

        if (defender.named("Ditto") && defender.hasItem("Metal Powder"))
        {
            df = Math.Floor(df * 1.5);
            desc.defenderItem = defender.item;
        }

        var baseDamage = Math.Floor(
            Math.Floor((Math.Floor((2 * lv) / 5 + 2) * Math.Max(1, at) * move.bp) / Math.Max(1, df)) / 50
        );

        // Gen 1 handles move.isCrit above by doubling level
        if (gen.num == 2 && move.isCrit)
        {
            baseDamage *= 2;
            desc.isCritical = true;
        }

        if (move.named("Pursuit") && field.defenderSide.isSwitching == "out")
        {
            baseDamage = Math.Floor(baseDamage * 2);
            desc.isSwitching = "out";
        }

        // In Gen 2 and no other gens, Dragon Fang is a no-op and Dragon Scale erroneously has its effect
        var itemBoostType =
            attacker.hasItem("Dragon Fang")
                ? null
                : getItemBoostType(attacker.hasItem("Dragon Scale") ? "Dragon Fang" : attacker.item);

        if (move.hasType(itemBoostType) ||
            (move.named("Struggle") && itemBoostType == "Normal"))
        {
            baseDamage = Math.Floor(baseDamage * 1.1);
            desc.attackerItem = attacker.item;
        }

        baseDamage = Math.Min(997, baseDamage) + 2;

        if ((field.hasWeather("Sun") && move.hasType("Fire")) ||
            (field.hasWeather("Rain") && move.hasType("Water")))
        {
            baseDamage = Math.Floor(baseDamage * 1.5);
            desc.weather = field.weather;
        }
        else if (
            (field.hasWeather("Sun") && move.hasType("Water")) ||
            (field.hasWeather("Rain") && (move.hasType("Fire") || move.named("Solar Beam")))
        )
        {
            baseDamage = Math.Floor(baseDamage / 2);
            desc.weather = field.weather;
        }

        if (move.hasType(attacker.types))
        {
            baseDamage = Math.Floor(baseDamage * 1.5);
        }

        if (gen.num == 1)
        {
            baseDamage = Math.Floor(baseDamage * type1Effectiveness);
            baseDamage = Math.Floor(baseDamage * type2Effectiveness);
        }
        else
        {
            baseDamage = Math.Floor(baseDamage * typeEffectiveness);
        }

        // Flail and Reversal don't use random factor
        if (move.named("Flail", "Reversal"))
        {
            result.damage = baseDamage;
            return result;
        }

        var damage = new double[39];
        for (var i = 217; i <= 255; i++)
        {
            if (gen.num == 2)
            { // in gen 2 damage is always rounded up to 1. TODO ADD TESTS
                damage[i - 217] = Math.Max(1, Math.Floor((baseDamage * i) / 255));
            }
            else
            {
                if (baseDamage == 1)
                { // in gen 1 the random factor multiplication is skipped if damage = 1
                    damage[i - 217] = 1;
                }
                else
                {
                    damage[i - 217] = Math.Floor((baseDamage * i) / 255);
                }
            }
        }
        result.damage = damage;

        if (move.hits > 1)
        {
            var damageMatrix = new double[(int)move.hits][];
            damageMatrix[0] = damage;
            for (var times = 1; times < move.hits; times++)
            {
                var damageInner = new double[39];
                for (var damageMultiplier = 217; damageMultiplier <= 255; damageMultiplier++)
                {
                    double newFinalDamage = 0;
                    // in gen 2 damage is always rounded up to 1. TODO ADD TESTS
                    if (gen.num == 2)
                    {
                        newFinalDamage = Math.Max(1, Math.Floor((baseDamage * damageMultiplier) / 255));
                    }
                    else
                    {
                        // in gen 1 the random factor multiplication is skipped if damage = 1
                        if (baseDamage == 1)
                        {
                            newFinalDamage = 1;
                        }
                        else
                        {
                            newFinalDamage = Math.Floor((baseDamage * damageMultiplier) / 255);
                        }
                    }
                    damageInner[damageMultiplier - 217] = newFinalDamage;
                }
                damageMatrix[times] = damageInner;
            }
            result.damage = damageMatrix;
        }

        return result;
    }
}
