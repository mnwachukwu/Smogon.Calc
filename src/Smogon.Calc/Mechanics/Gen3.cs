using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Items;
using static Smogon.Calc.Mechanics.Util;

namespace Smogon.Calc.Mechanics;

public static class Gen3
{
    public static Result calculateADV(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field
    )
    {
        checkAirLock(attacker, field);
        checkAirLock(defender, field);
        checkForecast(attacker, field.weather);
        checkForecast(defender, field.weather);
        checkIntimidate(gen, attacker, defender);
        checkIntimidate(gen, defender, attacker);
        attacker.stats.spe = getFinalSpeed(gen, attacker, field, field.attackerSide);
        defender.stats.spe = getFinalSpeed(gen, defender, field, field.defenderSide);

        var desc = new RawDesc
        {
            attackerName = attacker.name,
            moveName = move.name,
            defenderName = defender.name,
        };

        var result = new Result(gen, attacker, defender, move, field, 0, desc);

        if (move.category == "Status" && !move.named("Nature Power"))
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

        if (move.named("Weather Ball"))
        {
            move.type =
                field.hasWeather("Sun") ? "Fire"
                : field.hasWeather("Rain") ? "Water"
                : field.hasWeather("Sand") ? "Rock"
                : field.hasWeather("Hail") ? "Ice"
                : "Normal";
            move.category = move.type == "Rock" ? "Physical" : "Special";
            desc.weather = field.weather;
            desc.moveType = move.type;
            desc.moveBP = move.bp;
        }
        else if (move.named("Brick Break"))
        {
            field.defenderSide.isReflect = false;
            field.defenderSide.isLightScreen = false;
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

        if (JS.truthy(secondDefenderType) && firstDefenderType != secondDefenderType)
        {
            var firstTypePrecedence = Array.IndexOf(typeEffectivenessPrecedenceRules, firstDefenderType);
            var secondTypePrecedence = Array.IndexOf(typeEffectivenessPrecedenceRules, secondDefenderType);

            if (firstTypePrecedence > secondTypePrecedence)
            {
                (firstDefenderType, secondDefenderType) = (secondDefenderType, firstDefenderType);
            }
        }

        var type1Effectiveness = getMoveEffectiveness(
            gen,
            move,
            firstDefenderType,
            field.defenderSide.isForesight
        );
        var type2Effectiveness = JS.truthy(secondDefenderType)
            ? getMoveEffectiveness(gen, move, secondDefenderType, field.defenderSide.isForesight)
            : 1;
        var typeEffectiveness = type1Effectiveness * type2Effectiveness;

        if (typeEffectiveness == 0)
        {
            return result;
        }

        if ((defender.hasAbility("Flash Fire") && move.hasType("Fire")) ||
            (defender.hasAbility("Levitate") && move.hasType("Ground")) ||
            (defender.hasAbility("Volt Absorb") && move.hasType("Electric")) ||
            (defender.hasAbility("Water Absorb") && move.hasType("Water")) ||
            (defender.hasAbility("Wonder Guard") && !move.hasType("???") && typeEffectiveness <= 1) ||
            (defender.hasAbility("Soundproof") && JS.truthy(move.flags.sound))
        )
        {
            desc.defenderAbility = defender.ability;
            return result;
        }

        desc.HPEVs = getStatDescriptionText(gen, defender, "hp");

        var fixedDamage = handleFixedDamageMoves(attacker, move);
        if (JS.truthy(fixedDamage))
        {
            result.damage = fixedDamage;
            return result;
        }

        if (move.hits > 1)
        {
            desc.hits = move.hits;
        }

        var bp = calculateBasePowerADV(attacker, defender, move, desc);

        if (bp == 0)
        {
            return result;
        }
        bp = calculateBPModsADV(attacker, move, desc, bp);

        var isCritical = move.isCrit && !defender.hasAbility("Battle Armor", "Shell Armor");
        var at = calculateAttackADV(gen, attacker, defender, move, desc, isCritical);
        var df = calculateDefenseADV(gen, defender, move, desc, isCritical);

        var lv = attacker.level;
        var baseDamage = Math.Floor(Math.Floor((Math.Floor((2 * lv) / 5 + 2) * at * bp) / df) / 50);

        baseDamage = calculateFinalModsADV(baseDamage, attacker, move, field, desc, isCritical);

        baseDamage = Math.Floor(baseDamage * type1Effectiveness);
        baseDamage = Math.Floor(baseDamage * type2Effectiveness);
        var damage = new double[16];
        for (var i = 85; i <= 100; i++)
        {
            damage[i - 85] = Math.Max(1, Math.Floor((baseDamage * i) / 100));
        }
        result.damage = damage;

        if (move.timesUsed!.Value > 1 || move.hits > 1)
        {
            // store boosts so intermediate boosts don't show.
            var origDefBoost = desc.defenseBoost;
            var origAtkBoost = desc.attackBoost;
            double numAttacks = 1;
            if (move.timesUsed!.Value > 1)
            {
                desc.moveTurns = $"over {JS.str(move.timesUsed!.Value)} turns";
                numAttacks = move.timesUsed!.Value;
            }
            else
            {
                numAttacks = move.hits;
            }
            bool[] usedItems = [false, false];
            var damageMatrix = new double[(int)numAttacks][];
            damageMatrix[0] = damage;
            for (var times = 1; times < numAttacks; times++)
            {
                usedItems = checkMultihitBoost(gen, attacker, defender, move,
                    field, desc, usedItems[0], usedItems[1]);
                var newAt = calculateAttackADV(gen, attacker, defender, move, desc, isCritical);
                var newBp = calculateBasePowerADV(attacker, defender, move, desc);
                newBp = calculateBPModsADV(attacker, move, desc, newBp);
                var newBaseDmg = Math.Floor(
                    Math.Floor((Math.Floor((2 * lv) / 5 + 2) * newAt * newBp) / df) / 50
                );
                newBaseDmg = calculateFinalModsADV(newBaseDmg, attacker, move, field, desc, isCritical);
                newBaseDmg = Math.Floor(newBaseDmg * type1Effectiveness);
                newBaseDmg = Math.Floor(newBaseDmg * type2Effectiveness);

                var damageInner = new double[16];
                for (var i = 85; i <= 100; i++)
                {
                    var newFinalDamage = Math.Max(1, Math.Floor((newBaseDmg * i) / 100));
                    damageInner[i - 85] = newFinalDamage;
                }
                damageMatrix[times] = damageInner;
            }
            result.damage = damageMatrix;
            desc.defenseBoost = origDefBoost;
            desc.attackBoost = origAtkBoost;
        }

        return result;
    }

    public static double calculateBasePowerADV(
        Pokemon attacker,
        Pokemon defender,
        Move move,
        RawDesc desc,
        double hit = 1
    )
    {
        var bp = move.bp;
        switch (move.name)
        {
            case "Flail":
            case "Reversal":
                var p = Math.Floor((48 * attacker.curHP()) / attacker.maxHP());
                bp = p <= 1 ? 200 : p <= 4 ? 150 : p <= 9 ? 100 : p <= 16 ? 80 : p <= 32 ? 40 : 20;
                desc.moveBP = bp;
                break;
            case "Eruption":
            case "Water Spout":
                bp = Math.Max(1, Math.Floor((150 * attacker.curHP()) / attacker.maxHP()));
                desc.moveBP = bp;
                break;
            case "Low Kick":
                var w = defender.weightkg;
                bp = w >= 200 ? 120 : w >= 100 ? 100 : w >= 50 ? 80 : w >= 25 ? 60 : w >= 10 ? 40 : 20;
                desc.moveBP = bp;
                break;
            case "Facade":
                if (attacker.hasStatus("par", "psn", "tox", "brn"))
                {
                    bp = move.bp * 2;
                    desc.moveBP = bp;
                }
                break;
            case "Nature Power":
                move.category = "Physical";
                bp = 60;
                desc.moveName = "Swift";
                break;
            case "Triple Kick":
                bp = hit * 10;
                desc.moveBP = move.hits == 2 ? 30 : move.hits == 3 ? 60 : 10;
                break;
            default:
                bp = move.bp;
                break;
        }
        return bp;
    }

    public static double calculateBPModsADV(
        Pokemon attacker,
        Move move,
        RawDesc desc,
        double basePower
    )
    {
        if (attacker.curHP() <= attacker.maxHP() / 3 &&
            ((attacker.hasAbility("Overgrow") && move.hasType("Grass")) ||
            (attacker.hasAbility("Blaze") && move.hasType("Fire")) ||
            (attacker.hasAbility("Torrent") && move.hasType("Water")) ||
            (attacker.hasAbility("Swarm") && move.hasType("Bug")))
        )
        {
            basePower = Math.Floor(basePower * 1.5);
            desc.attackerAbility = attacker.ability;
        }

        return basePower;
    }

    public static double calculateAttackADV(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        RawDesc desc,
        bool isCritical = false
    )
    {
        var isPhysical = move.category == "Physical";
        var attackStat = isPhysical ? "atk" : "spa";
        desc.attackEVs = getStatDescriptionText(gen, attacker, attackStat);

        var at = attacker.rawStats[attackStat];

        if (isPhysical && attacker.hasAbility("Huge Power", "Pure Power"))
        {
            at *= 2;
            desc.attackerAbility = attacker.ability;
        }

        if (!attacker.hasItem("Sea Incense") && (move.hasType(getItemBoostType(attacker.item))) ||
            (move.named("Struggle") && getItemBoostType(attacker.item) == "Normal"))
        {
            at = Math.Floor(at * 1.1);
            desc.attackerItem = attacker.item;
        }
        else if (attacker.hasItem("Sea Incense") && move.hasType("Water"))
        {
            at = Math.Floor(at * 1.05);
            desc.attackerItem = attacker.item;
        }
        else if (
            (isPhysical && attacker.hasItem("Choice Band")) ||
            (!isPhysical && attacker.hasItem("Soul Dew") && attacker.named("Latios", "Latias"))
        )
        {
            at = Math.Floor(at * 1.5);
            desc.attackerItem = attacker.item;
        }
        else if (
            (!isPhysical && attacker.hasItem("Deep Sea Tooth") && attacker.named("Clamperl")) ||
            (!isPhysical && attacker.hasItem("Light Ball") && attacker.named("Pikachu")) ||
            (isPhysical && attacker.hasItem("Thick Club") && attacker.named("Cubone", "Marowak"))
        )
        {
            at *= 2;
            desc.attackerItem = attacker.item;
        }

        if (defender.hasAbility("Thick Fat") && (move.hasType("Fire", "Ice")))
        {
            at = Math.Floor(at / 2);
            desc.defenderAbility = defender.ability;
        }

        if ((isPhysical &&
            (attacker.hasAbility("Hustle") || (attacker.hasAbility("Guts") && JS.truthy(attacker.status)))) ||
            (!isPhysical && attacker.abilityOn == true && attacker.hasAbility("Plus", "Minus"))
        )
        {
            at = Math.Floor(at * 1.5);
            desc.attackerAbility = attacker.ability;
        }

        var attackBoost = attacker.boosts[attackStat];
        if (attackBoost > 0 || (!isCritical && attackBoost < 0))
        {
            at = getModifiedStat(at, attackBoost);
            desc.attackBoost = attackBoost;
        }
        return at;
    }

    public static double calculateDefenseADV(
        I.Generation gen,
        Pokemon defender,
        Move move,
        RawDesc desc,
        bool isCritical = false
    )
    {
        var isPhysical = move.category == "Physical";
        var defenseStat = isPhysical ? "def" : "spd";
        desc.defenseEVs = getStatDescriptionText(gen, defender, defenseStat);

        var df = defender.rawStats[defenseStat];

        if (!isPhysical && defender.hasItem("Soul Dew") && defender.named("Latios", "Latias"))
        {
            df = Math.Floor(df * 1.5);
            desc.defenderItem = defender.item;
        }
        else if (
            (!isPhysical && defender.hasItem("Deep Sea Scale") && defender.named("Clamperl")) ||
            (isPhysical && defender.hasItem("Metal Powder") && defender.named("Ditto"))
        )
        {
            df *= 2;
            desc.defenderItem = defender.item;
        }

        if (isPhysical && defender.hasAbility("Marvel Scale") && JS.truthy(defender.status))
        {
            df = Math.Floor(df * 1.5);
            desc.defenderAbility = defender.ability;
        }

        if (move.named("Explosion", "Self-Destruct"))
        {
            df = Math.Floor(df / 2);
        }

        var defenseBoost = defender.boosts[defenseStat];
        if (defenseBoost < 0 || (!isCritical && defenseBoost > 0))
        {
            df = getModifiedStat(df, defenseBoost);
            desc.defenseBoost = defenseBoost;
        }
        return df;
    }

    private static double calculateFinalModsADV(
        double baseDamage,
        Pokemon attacker,
        Move move,
        Field field,
        RawDesc desc,
        bool isCritical = false
    )
    {
        var isPhysical = move.category == "Physical";
        if (attacker.hasStatus("brn") && isPhysical && !attacker.hasAbility("Guts"))
        {
            baseDamage = Math.Floor(baseDamage / 2);
            desc.isBurned = true;
        }

        if (!isCritical)
        {
            var screenMultiplier = field.gameType != "Singles" ? 2.0 / 3 : 1.0 / 2;
            if (isPhysical && field.defenderSide.isReflect)
            {
                baseDamage = Math.Floor(baseDamage * screenMultiplier);
                desc.isReflect = true;
            }
            else if (!isPhysical && field.defenderSide.isLightScreen)
            {
                baseDamage = Math.Floor(baseDamage * screenMultiplier);
                desc.isLightScreen = true;
            }
        }

        if (field.gameType != "Singles" && move.target == "allAdjacentFoes")
        {
            baseDamage = Math.Floor(baseDamage / 2);
        }

        if ((field.hasWeather("Sun") && move.hasType("Fire")) ||
            (field.hasWeather("Rain") && move.hasType("Water")))
        {
            baseDamage = Math.Floor(baseDamage * 1.5);
            desc.weather = field.weather;
        }
        else if (
            (field.hasWeather("Sun") && move.hasType("Water")) ||
            (field.hasWeather("Rain") && move.hasType("Fire")) ||
            (move.named("Solar Beam") && field.hasWeather("Rain", "Sand", "Hail"))
        )
        {
            baseDamage = Math.Floor(baseDamage / 2);
            desc.weather = field.weather;
        }

        if (attacker.hasAbility("Flash Fire") && attacker.abilityOn == true && move.hasType("Fire"))
        {
            baseDamage = Math.Floor(baseDamage * 1.5);
            desc.attackerAbility = "Flash Fire";
        }

        baseDamage = (move.category == "Physical" ? Math.Max(1, baseDamage) : baseDamage) + 2;
        if (isCritical)
        {
            baseDamage *= 2;
            desc.isCritical = true;
        }

        if (move.named("Pursuit") && field.defenderSide.isSwitching == "out")
        {
            baseDamage = Math.Floor(baseDamage * 2);
            desc.isSwitching = "out";
        }

        if (move.named("Weather Ball") && JS.truthy(field.weather))
        {
            baseDamage *= 2;
            desc.moveBP = move.bp * 2;
        }

        if (field.attackerSide.isCharge && move.hasType("Electric"))
        {
            baseDamage *= 2;
            desc.isCharge = true;
        }

        if (field.attackerSide.isHelpingHand)
        {
            baseDamage = Math.Floor(baseDamage * 1.5);
            desc.isHelpingHand = true;
        }

        if (move.hasType(attacker.types))
        {
            baseDamage = Math.Floor(baseDamage * 1.5);
        }
        return baseDamage;
    }
}
