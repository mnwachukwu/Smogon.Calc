using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Items;
using static Smogon.Calc.Mechanics.Util;

namespace Smogon.Calc.Mechanics;

public static class Gen4
{
    public static Result calculateDPP(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field)
    {
        // #region Initial

        checkAirLock(attacker, field);
        checkAirLock(defender, field);
        checkForecast(attacker, field.weather);
        checkForecast(defender, field.weather);
        checkItem(attacker);
        checkItem(defender);
        checkRawStatChanges(attacker, field.attackerSide.isPowerTrick);
        checkRawStatChanges(defender, field.defenderSide.isPowerTrick);
        checkIntimidate(gen, attacker, defender);
        checkIntimidate(gen, defender, attacker);
        checkDownload(attacker, defender);
        checkDownload(defender, attacker);
        attacker.stats.spe = getFinalSpeed(gen, attacker, field, field.attackerSide);
        defender.stats.spe = getFinalSpeed(gen, defender, field, field.defenderSide);

        RawDesc desc = new()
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

        if (field.defenderSide.isProtected && !move.breaksProtect)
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

        var defenderAbilityIgnored = defender.hasAbility(
            "Battle Armor", "Clear Body", "Damp", "Dry Skin",
            "Filter", "Flash Fire", "Flower Gift", "Heatproof",
            "Hyper Cutter", "Immunity", "Inner Focus", "Insomnia",
            "Keen Eye", "Leaf Guard", "Levitate", "Lightning Rod",
            "Limber", "Magma Armor", "Marvel Scale", "Motor Drive",
            "Oblivious", "Own Tempo", "Sand Veil", "Shell Armor",
            "Shield Dust", "Simple", "Snow Cloak", "Solid Rock",
            "Soundproof", "Sticky Hold", "Storm Drain", "Sturdy",
            "Suction Cups", "Tangled Feet", "Thick Fat", "Unaware",
            "Vital Spirit", "Volt Absorb", "Water Absorb", "Water Veil",
            "White Smoke", "Wonder Guard"
        );

        if (attacker.hasAbility("Mold Breaker") && defenderAbilityIgnored)
        {
            defender.ability = "";
            desc.attackerAbility = attacker.ability;
        }

        var isCritical = move.isCrit && !defender.hasAbility("Battle Armor", "Shell Armor");

        if (move.named("Weather Ball"))
        {
            move.type =
                field.hasWeather("Sun") ? "Fire"
                : field.hasWeather("Rain") ? "Water"
                : field.hasWeather("Sand") ? "Rock"
                : field.hasWeather("Hail") ? "Ice"
                : "Normal";
            desc.weather = field.weather;
            desc.moveType = move.type;
        }
        else if (move.named("Judgment") && JS.truthy(attacker.item) && attacker.item.Contains("Plate", StringComparison.Ordinal))
        {
            move.type = getItemBoostType(attacker.item)!;
        }
        else if (move.named("Natural Gift") && attacker.item?.EndsWith("Berry", StringComparison.Ordinal) == true)
        {
            var gift = getNaturalGift(gen, attacker.item);
            move.type = gift.t;
            move.bp = gift.p;
            desc.attackerItem = attacker.item;
            desc.moveBP = move.bp;
            desc.moveType = move.type;
        }
        else if (move.named("Brick Break"))
        {
            field.defenderSide.isReflect = false;
            field.defenderSide.isLightScreen = false;
        }

        if (attacker.hasAbility("Normalize") && !move.named("Struggle"))
        {
            move.type = "Normal";
            desc.attackerAbility = attacker.ability;
        }

        var isGhostRevealed = attacker.hasAbility("Scrappy") || field.defenderSide.isForesight;

        string[] typeEffectivenessPrecedenceRules = [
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

        var type1Effectiveness =
            getMoveEffectiveness(gen, move, firstDefenderType, isGhostRevealed, field.isGravity);
        var type2Effectiveness = JS.truthy(secondDefenderType)
            ? getMoveEffectiveness(gen, move, secondDefenderType, isGhostRevealed, field.isGravity)
            : 1;

        var typeEffectiveness = type1Effectiveness * type2Effectiveness;

        // Klutz doesn't let Iron Ball ground in generation 4
        if (typeEffectiveness == 0 && move.hasType("Ground") &&
            (defender.hasItem("Iron Ball") && !defender.hasAbility("Klutz")))
        {
            if (type1Effectiveness == 0)
            {
                type1Effectiveness = 1;
            }
            else if (JS.truthy(JS.at(defender.types, 1)) && type2Effectiveness == 0)
            {
                type2Effectiveness = 1;
            }
            typeEffectiveness = type1Effectiveness * type2Effectiveness;
        }

        if (typeEffectiveness == 0)
        {
            return result;
        }

        var ignoresWonderGuard = move.hasType("???") || move.named("Fire Fang");
        if ((!ignoresWonderGuard && defender.hasAbility("Wonder Guard") && typeEffectiveness <= 1) ||
            (move.hasType("Fire") && defender.hasAbility("Flash Fire")) ||
            (move.hasType("Water") && defender.hasAbility("Dry Skin", "Water Absorb")) ||
            (move.hasType("Electric") && defender.hasAbility("Motor Drive", "Volt Absorb")) ||
            (move.hasType("Ground") && !field.isGravity &&
                !defender.hasItem("Iron Ball") && defender.hasAbility("Levitate")) ||
            (JS.truthy(move.flags.sound) && defender.hasAbility("Soundproof"))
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

        var isPhysical = move.category == "Physical";

        // #endregion
        // #region Base Power

        var basePower = calculateBasePowerDPP(gen, attacker, defender, move, field, desc);
        if (basePower == 0)
        {
            return result;
        }
        basePower = calculateBPModsDPP(attacker, defender, move, field, desc, basePower);

        // #endregion
        // #region (Special) Attack
        var attack = calculateAttackDPP(gen, attacker, defender, move, field, desc, isCritical);

        // #endregion

        // #region (Special) Defense
        var defense = calculateDefenseDPP(gen, attacker, defender, move, field, desc, isCritical);

        // #endregion
        // #region Damage

        var baseDamage = Math.Floor(
            Math.Floor((Math.Floor((2 * attacker.level) / 5 + 2) * basePower * attack) / 50) / defense
        );

        if (attacker.hasStatus("brn") && isPhysical && !attacker.hasAbility("Guts"))
        {
            baseDamage = Math.Floor(baseDamage * 0.5);
            desc.isBurned = true;
        }

        baseDamage = calculateFinalModsDPP(baseDamage, attacker, move, field, desc, isCritical);

        // the random factor is applied between the LO mod and the STAB mod, so don't apply anything
        // below this until we're inside the loop
        double stabMod = 1;
        if (move.hasType(attacker.types))
        {
            if (attacker.hasAbility("Adaptability"))
            {
                stabMod = 2;
                desc.attackerAbility = attacker.ability;
            }
            else
            {
                stabMod = 1.5;
            }
        }

        double filterMod = 1;
        if (defender.hasAbility("Filter", "Solid Rock") && typeEffectiveness > 1)
        {
            filterMod = 0.75;
            desc.defenderAbility = defender.ability;
        }

        double metronomeMod = 1;
        if (attacker.hasItem("Metronome") && move.timesUsedWithMetronome!.Value >= 1)
        {
            var timesUsedWithMetronome = Math.Floor(move.timesUsedWithMetronome!.Value);
            if (timesUsedWithMetronome <= 9)
            {
                metronomeMod = 1 + 0.1 * timesUsedWithMetronome;
            }
            else
            {
                metronomeMod = 2;
            }
            desc.attackerItem = attacker.item;
        }

        double ebeltMod = 1;
        if (attacker.hasItem("Expert Belt") && typeEffectiveness > 1)
        {
            ebeltMod = 1.2;
            desc.attackerItem = attacker.item;
        }
        double tintedMod = 1;
        if (attacker.hasAbility("Tinted Lens") && typeEffectiveness < 1)
        {
            tintedMod = 2;
            desc.attackerAbility = attacker.ability;
        }
        double berryMod = 1;
        if (move.hasType(getBerryResistType(defender.item)) &&
            (typeEffectiveness > 1 || move.hasType("Normal")))
        {
            berryMod = 0.5;
            desc.defenderItem = defender.item;
        }

        var damage = new double[16];
        for (var i = 0; i < 16; i++)
        {
            damage[i] = Math.Floor((baseDamage * (85 + i)) / 100);
            damage[i] = Math.Floor(damage[i] * stabMod);
            damage[i] = Math.Floor(damage[i] * type1Effectiveness);
            damage[i] = Math.Floor(damage[i] * type2Effectiveness);
            damage[i] = Math.Floor(damage[i] * filterMod);
            damage[i] = Math.Floor(damage[i] * ebeltMod);
            damage[i] = Math.Floor(damage[i] * metronomeMod);
            damage[i] = Math.Floor(damage[i] * tintedMod);
            damage[i] = Math.Floor(damage[i] * berryMod);
            damage[i] = Math.Max(1, damage[i]);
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
            var damageMatrix = new List<double[]> { damage };
            for (var times = 1; times < numAttacks; times++)
            {
                usedItems = checkMultihitBoost(gen, attacker, defender, move,
                    field, desc, usedItems[0], usedItems[1]);
                var newBasePower = calculateBasePowerDPP(gen, attacker, defender, move, field, desc);
                newBasePower = calculateBPModsDPP(attacker, defender, move, field, desc, newBasePower);
                var newAtk = calculateAttackDPP(gen, attacker, defender, move, field, desc, isCritical);
                var baseDamageInner = Math.Floor(
                    Math.Floor(
                        (Math.Floor((2 * attacker.level) / 5 + 2) * newBasePower * newAtk) / 50
                    ) / defense
                );
                if (attacker.hasStatus("brn") && isPhysical && !attacker.hasAbility("Guts"))
                {
                    baseDamageInner = Math.Floor(baseDamageInner * 0.5);
                    desc.isBurned = true;
                }
                baseDamageInner = calculateFinalModsDPP(baseDamageInner, attacker, move, field, desc, isCritical);

                var damageArray = new double[16];
                for (var i = 0; i < 16; i++)
                {
                    double newFinalDamage = 0;
                    newFinalDamage = Math.Floor((baseDamageInner * (85 + i)) / 100);
                    newFinalDamage = Math.Floor(newFinalDamage * stabMod);
                    newFinalDamage = Math.Floor(newFinalDamage * type1Effectiveness);
                    newFinalDamage = Math.Floor(newFinalDamage * type2Effectiveness);
                    newFinalDamage = Math.Floor(newFinalDamage * filterMod);
                    newFinalDamage = Math.Floor(newFinalDamage * ebeltMod);
                    newFinalDamage = Math.Floor(newFinalDamage * metronomeMod);
                    newFinalDamage = Math.Floor(newFinalDamage * tintedMod);
                    newFinalDamage = Math.Max(1, newFinalDamage);
                    damageArray[i] = newFinalDamage;
                }
                damageMatrix.Add(damageArray);
            }
            result.damage = damageMatrix.ToArray();
            desc.defenseBoost = origDefBoost;
            desc.attackBoost = origAtkBoost;
        }

        // #endregion

        return result;
    }

    public static double calculateBasePowerDPP(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc,
        double hit = 1)
    {
        var basePower = move.bp;
        var turnOrder = attacker.stats.spe > defender.stats.spe ? "first" : "last";
        switch (move.name)
        {
        case "Brine":
            if (defender.curHP() <= defender.maxHP() / 2)
            {
                basePower *= 2;
                desc.moveBP = basePower;
            }
            break;
        case "Eruption":
        case "Water Spout":
            basePower = Math.Max(1, Math.Floor((basePower * attacker.curHP()) / attacker.maxHP()));
            desc.moveBP = basePower;
            break;
        case "Facade":
            if (attacker.hasStatus("par", "psn", "tox", "brn"))
            {
                basePower = move.bp * 2;
                desc.moveBP = basePower;
            }
            break;
        case "Flail":
        case "Reversal":
            var p = Math.Floor((64 * attacker.curHP()) / attacker.maxHP());
            basePower = p <= 1 ? 200 : p <= 5 ? 150 : p <= 12 ? 100 : p <= 21 ? 80 : p <= 42 ? 40 : 20;
            desc.moveBP = basePower;
            break;
        case "Fling":
            basePower = getFlingPower(attacker.item, gen.num);
            desc.moveBP = basePower;
            desc.attackerItem = attacker.item;
            break;
        case "Grass Knot":
        case "Low Kick":
            var w = defender.weightkg;
            basePower = w >= 200 ? 120 : w >= 100 ? 100 : w >= 50 ? 80 : w >= 25 ? 60 : w >= 10 ? 40 : 20;
            desc.moveBP = basePower;
            break;
        case "Gyro Ball":
            basePower = Math.Min(150, Math.Floor((25 * defender.stats.spe) / attacker.stats.spe));
            desc.moveBP = basePower;
            break;
        case "Payback":
            if (turnOrder != "first")
            {
                basePower *= 2;
                desc.moveBP = basePower;
            }
            break;
        case "Punishment":
            basePower = Math.Min(200, 60 + 20 * countBoosts(gen, defender.boosts));
            desc.moveBP = basePower;
            break;
        case "Pursuit":
            var switching = field.defenderSide.isSwitching == "out";
            basePower = move.bp * (switching ? 2 : 1);
            if (switching) desc.isSwitching = "out";
            desc.moveBP = basePower;
            break;
        case "Wake-Up Slap":
            if (defender.hasStatus("slp"))
            {
                basePower *= 2;
                desc.moveBP = basePower;
            }
            break;
        case "Nature Power":
            move.category = "Special";
            move.secondaries = true;
            basePower = 80;
            desc.moveName = "Tri Attack";
            break;
        case "Crush Grip":
        case "Wring Out":
            basePower = Math.Floor((defender.curHP() * 120) / defender.maxHP()) + 1;
            desc.moveBP = basePower;
            break;
        case "Triple Kick":
            basePower = hit * 10;
            desc.moveBP = move.hits == 2 ? 30 : move.hits == 3 ? 60 : 10;
            break;
        case "Weather Ball":
            basePower = move.bp * (JS.truthy(field.weather) ? 2 : 1);
            desc.moveBP = basePower;
            break;
        default:
            basePower = move.bp;
            break;
        }
        return basePower;
    }

    public static double calculateBPModsDPP(
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc,
        double basePower)
    {
        if (field.attackerSide.isHelpingHand)
        {
            basePower = Math.Floor(basePower * 1.5);
            desc.isHelpingHand = true;
        }

        if (field.attackerSide.isCharge && move.hasType("Electric"))
        {
            basePower = Math.Floor(basePower * 2);
            desc.isCharge = true;
        }

        if (attacker.hasAbility("Technician") && basePower <= 60)
        {
            basePower = Math.Floor(basePower * 1.5);
            desc.attackerAbility = attacker.ability;
        }

        var isPhysical = move.category == "Physical";
        if ((attacker.hasItem("Muscle Band") && isPhysical) ||
            (attacker.hasItem("Wise Glasses") && !isPhysical))
        {
            basePower = Math.Floor(basePower * 1.1);
            desc.attackerItem = attacker.item;
        }
        else if (move.hasType(getItemBoostType(attacker.item)) ||
            (attacker.hasItem("Adamant Orb") &&
             attacker.named("Dialga") &&
             move.hasType("Steel", "Dragon")) ||
            (attacker.hasItem("Lustrous Orb") &&
             attacker.named("Palkia") &&
             move.hasType("Water", "Dragon")) ||
            (attacker.hasItem("Griseous Orb") &&
             attacker.named("Giratina-Origin") &&
             move.hasType("Ghost", "Dragon")) ||
            (move.named("Struggle") && getItemBoostType(attacker.item) == "Normal")
        )
        {
            basePower = Math.Floor(basePower * 1.2);
            desc.attackerItem = attacker.item;
        }

        if ((attacker.hasAbility("Reckless") && (move.recoil != null || move.hasCrashDamage)) ||
            (attacker.hasAbility("Iron Fist") && JS.truthy(move.flags.punch)))
        {
            basePower = Math.Floor(basePower * 1.2);
            desc.attackerAbility = attacker.ability;
        }
        else if ((attacker.curHP() <= attacker.maxHP() / 3 &&
            ((attacker.hasAbility("Overgrow") && move.hasType("Grass")) ||
              (attacker.hasAbility("Blaze") && move.hasType("Fire")) ||
              (attacker.hasAbility("Torrent") && move.hasType("Water")) ||
              (attacker.hasAbility("Swarm") && move.hasType("Bug"))))
        )
        {
            basePower = Math.Floor(basePower * 1.5);
            desc.attackerAbility = attacker.ability;
        }

        if ((defender.hasAbility("Heatproof") && move.hasType("Fire")) ||
            (defender.hasAbility("Thick Fat") && (move.hasType("Fire", "Ice"))))
        {
            basePower = Math.Floor(basePower * 0.5);
            desc.defenderAbility = defender.ability;
        }
        else if (defender.hasAbility("Dry Skin") && move.hasType("Fire"))
        {
            basePower = Math.Floor(basePower * 1.25);
            desc.defenderAbility = defender.ability;
        }

        if (attacker.hasAbility("Rivalry") && !JS.includes([attacker.gender, defender.gender], "N"))
        {
            if (attacker.gender == defender.gender)
            {
                basePower = Math.Floor(basePower * 1.25);
                desc.rivalry = "buffed";
            }
            else
            {
                basePower = Math.Floor(basePower * 0.75);
                desc.rivalry = "nerfed";
            }
            desc.attackerAbility = attacker.ability;
        }

        return basePower;
    }

    public static double calculateAttackDPP(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc,
        bool isCritical = false)
    {
        var isPhysical = move.category == "Physical";
        var attackStat = isPhysical ? "atk" : "spa";
        desc.attackEVs =
            getStatDescriptionText(gen, attacker, attackStat, field.attackerSide.isPowerTrick);
        if (field.attackerSide.isPowerTrick == true && isPhysical)
        {
            desc.isPowerTrickAttacker = true;
        }
        var attack = attacker.rawStats[attackStat];
        var attackBoost = attacker.boosts[attackStat];

        if (defender.hasAbility("Unaware"))
        {
            desc.defenderAbility = defender.ability;
        }
        else if (attacker.hasAbility("Simple"))
        {
            attack = getSimpleModifiedStat(attack, attackBoost);
            desc.attackerAbility = attacker.ability;
            desc.attackBoost = attackBoost;
        }
        else if (attackBoost > 0 || (!isCritical && attackBoost < 0))
        {
            attack = getModifiedStat(attack, attackBoost);
            desc.attackBoost = attackBoost;
        }

        if (isPhysical && attacker.hasAbility("Pure Power", "Huge Power"))
        {
            attack *= 2;
            desc.attackerAbility = attacker.ability;
        }
        else if (field.hasWeather("Sun") &&
            (attacker.hasAbility(isPhysical ? "Flower Gift" : "Solar Power"))
        )
        {
            attack = Math.Floor(attack * 1.5);
            desc.attackerAbility = attacker.ability;
            desc.weather = field.weather;
        }
        else if (
            (isPhysical &&
              (attacker.hasAbility("Hustle") || (attacker.hasAbility("Guts") && JS.truthy(attacker.status))) ||
            (!isPhysical && attacker.abilityOn == true && attacker.hasAbility("Plus", "Minus")))
        )
        {
            attack = Math.Floor(attack * 1.5);
            desc.attackerAbility = attacker.ability;
        }
        else if (isPhysical && attacker.hasAbility("Slow Start") && attacker.abilityOn == true)
        {
            attack = Math.Floor(attack / 2);
            desc.attackerAbility = attacker.ability;
        }

        if (field.attackerSide.isFlowerGift && !attacker.hasAbility("Flower Gift") &&
            field.hasWeather("Sun") && isPhysical)
        {
            attack = Math.Floor(attack * 1.5);
            desc.weather = field.weather;
            desc.isFlowerGiftAttacker = true;
        }

        if ((isPhysical ? attacker.hasItem("Choice Band") : attacker.hasItem("Choice Specs")) ||
            (!isPhysical && attacker.hasItem("Soul Dew") && attacker.named("Latios", "Latias")))
        {
            attack = Math.Floor(attack * 1.5);
            desc.attackerItem = attacker.item;
        }
        else if (
            (attacker.hasItem("Light Ball") && attacker.named("Pikachu")) ||
            (attacker.hasItem("Thick Club") && attacker.named("Cubone", "Marowak") && isPhysical) ||
            (attacker.hasItem("Deep Sea Tooth") && attacker.named("Clamperl") && !isPhysical)
        )
        {
            attack *= 2;
            desc.attackerItem = attacker.item;
        }
        return attack;
    }

    public static double calculateDefenseDPP(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc,
        bool isCritical = false)
    {
        var isPhysical = move.category == "Physical";
        var defenseStat = isPhysical ? "def" : "spd";
        desc.defenseEVs =
            getStatDescriptionText(gen, defender, defenseStat, field.defenderSide.isPowerTrick);
        var defense = defender.rawStats[defenseStat];
        if (field.defenderSide.isPowerTrick == true && isPhysical)
        {
            desc.isPowerTrickDefender = true;
        }
        var defenseBoost = defender.boosts[defenseStat];

        if (attacker.hasAbility("Unaware"))
        {
            desc.attackerAbility = attacker.ability;
        }
        else if (defender.hasAbility("Simple"))
        {
            defense = getSimpleModifiedStat(defense, defenseBoost);
            desc.defenderAbility = defender.ability;
            desc.defenseBoost = defenseBoost;
        }
        else if (defenseBoost < 0 || (!isCritical && defenseBoost > 0))
        {
            defense = getModifiedStat(defense, defenseBoost);
            desc.defenseBoost = defenseBoost;
        }

        if (defender.hasAbility("Marvel Scale") && JS.truthy(defender.status) && isPhysical)
        {
            defense = Math.Floor(defense * 1.5);
            desc.defenderAbility = defender.ability;
        }
        else if (defender.hasAbility("Flower Gift") && field.hasWeather("Sun") && !isPhysical)
        {
            defense = Math.Floor(defense * 1.5);
            desc.defenderAbility = defender.ability;
            desc.weather = field.weather;
        }
        else if (field.defenderSide.isFlowerGift && field.hasWeather("Sun") && !isPhysical)
        {
            defense = Math.Floor(defense * 1.5);
            desc.weather = field.weather;
            desc.isFlowerGiftDefender = true;
        }

        if (defender.hasItem("Soul Dew") && defender.named("Latios", "Latias") && !isPhysical)
        {
            defense = Math.Floor(defense * 1.5);
            desc.defenderItem = defender.item;
        }
        else if (
            (defender.hasItem("Deep Sea Scale") && defender.named("Clamperl") && !isPhysical) ||
            (defender.hasItem("Metal Powder") && defender.named("Ditto") && isPhysical)
        )
        {
            defense *= 2;
            desc.defenderItem = defender.item;
        }

        if (field.hasWeather("Sand") && defender.hasType("Rock") && !isPhysical)
        {
            defense = Math.Floor(defense * 1.5);
            desc.weather = field.weather;
        }

        if (move.named("Explosion") || move.named("Self-Destruct"))
        {
            defense = Math.Floor(defense * 0.5);
        }

        if (defense < 1)
        {
            defense = 1;
        }
        return defense;
    }

    private static double calculateFinalModsDPP(
        double baseDamage,
        Pokemon attacker,
        Move move,
        Field field,
        RawDesc desc,
        bool isCritical = false)
    {
        var isPhysical = move.category == "Physical";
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

        if (field.gameType != "Singles" &&
            JS.includes(["allAdjacent", "allAdjacentFoes"], move.target))
        {
            baseDamage = Math.Floor((baseDamage * 3) / 4);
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
            baseDamage = Math.Floor(baseDamage * 0.5);
            desc.weather = field.weather;
        }

        if (attacker.hasAbility("Flash Fire") && attacker.abilityOn == true && move.hasType("Fire"))
        {
            baseDamage = Math.Floor(baseDamage * 1.5);
            desc.attackerAbility = "Flash Fire";
        }

        baseDamage += 2;

        if (isCritical)
        {
            if (attacker.hasAbility("Sniper"))
            {
                baseDamage *= 3;
                desc.attackerAbility = attacker.ability;
            }
            else
            {
                baseDamage *= 2;
            }
            desc.isCritical = isCritical;
        }

        if (attacker.hasItem("Life Orb"))
        {
            baseDamage = Math.Floor(baseDamage * 1.3);
            desc.attackerItem = attacker.item;
        }

        return baseDamage;
    }

    private static double getSimpleModifiedStat(double stat, double mod)
    {
        var simpleMod = Math.Min(6, Math.Max(-6, mod * 2));
        return simpleMod > 0
            ? Math.Floor((stat * (2 + simpleMod)) / 2)
            : simpleMod < 0 ? Math.Floor((stat * 2) / (2 - simpleMod)) : stat;
    }
}
