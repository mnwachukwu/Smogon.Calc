using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Util;
using static Smogon.Calc.Items;
using static Smogon.Calc.Mechanics.Util;

namespace Smogon.Calc.Mechanics;

public static class Gen56
{
    public static Result calculateBWXY(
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
        checkItem(attacker, field.isMagicRoom);
        checkItem(defender, field.isMagicRoom);
        checkRawStatChanges(attacker, field.attackerSide.isPowerTrick, field.isWonderRoom);
        checkRawStatChanges(defender, field.defenderSide.isPowerTrick, field.isWonderRoom);
        checkSeedBoost(attacker, field);
        checkSeedBoost(defender, field);

        computeFinalStats(gen, attacker, defender, field, "def", "spd", "spe");

        checkIntimidate(gen, attacker, defender);
        checkIntimidate(gen, defender, attacker);
        checkDownload(attacker, defender, field.isWonderRoom);
        checkDownload(defender, attacker, field.isWonderRoom);

        computeFinalStats(gen, attacker, defender, field, "atk", "spa");

        checkInfiltrator(attacker, field.defenderSide);
        checkInfiltrator(defender, field.attackerSide);

        RawDesc desc = new()
        {
            attackerName = attacker.name,
            moveName = move.name,
            defenderName = defender.name,
            isWonderRoom = field.isWonderRoom,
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
            "Aroma Veil", "Aura Break", "Battle Armor", "Big Pecks",
            "Bulletproof", "Clear Body", "Contrary", "Damp",
            "Dark Aura", "Dry Skin", "Fairy Aura", "Filter",
            "Flash Fire", "Flower Gift", "Flower Veil", "Friend Guard",
            "Fur Coat", "Grass Pelt", "Heatproof", "Heavy Metal",
            "Hyper Cutter", "Immunity", "Inner Focus", "Insomnia",
            "Keen Eye", "Leaf Guard", "Levitate", "Light Metal",
            "Lightning Rod", "Limber", "Magic Bounce", "Magma Armor",
            "Marvel Scale", "Motor Drive", "Multiscale", "Oblivious",
            "Overcoat", "Own Tempo", "Sand Veil", "Sap Sipper",
            "Shell Armor", "Shield Dust", "Simple", "Snow Cloak",
            "Solid Rock", "Soundproof", "Sticky Hold", "Storm Drain",
            "Sturdy", "Suction Cups", "Sweet Veil", "Tangled Feet",
            "Telepathy", "Thick Fat", "Unaware", "Vital Spirit",
            "Volt Absorb", "Water Absorb", "Water Veil", "White Smoke",
            "Wonder Guard", "Wonder Skin"
        );

        if (attacker.hasAbility("Mold Breaker", "Teravolt", "Turboblaze") && defenderAbilityIgnored)
        {
            defender.ability = "";
            desc.attackerAbility = attacker.ability;
        }

        var isCritical =
            move.isCrit && !defender.hasAbility("Battle Armor", "Shell Armor") && move.timesUsed == 1;

        if (move.named("Weather Ball"))
        {
            move.type =
                field.hasWeather("Sun", "Harsh Sunshine") ? "Fire"
                : field.hasWeather("Rain", "Heavy Rain") ? "Water"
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
        else if (move.named("Techno Blast") && JS.truthy(attacker.item) && attacker.item.Contains("Drive", StringComparison.Ordinal))
        {
            move.type = getTechnoBlast(attacker.item)!;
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
        else if (move.named("Nature Power"))
        {
            if (gen.num == 5)
            {
                move.type = "Ground";
            }
            else
            {
                move.type =
                    field.hasTerrain("Electric") ? "Electric"
                    : field.hasTerrain("Grassy") ? "Grass"
                    : field.hasTerrain("Misty") ? "Fairy"
                    : "Normal";
            }
        }
        else if (move.named("Brick Break"))
        {
            field.defenderSide.isReflect = false;
            field.defenderSide.isLightScreen = false;
        }

        var hasAteAbilityTypeChange = false;
        var isAerilate = false;
        var isPixilate = false;
        var isRefrigerate = false;
        var isNormalize = false;
        var noTypeChange =
            move.named("Judgment", "Nature Power", "Techo Blast", "Natural Gift", "Weather Ball",
                "Struggle");

        if (!move.isZ && !noTypeChange)
        {
            var normal = move.hasType("Normal");
            if ((isAerilate = attacker.hasAbility("Aerilate") && normal))
            {
                move.type = "Flying";
            }
            else if ((isPixilate = attacker.hasAbility("Pixilate") && normal))
            {
                move.type = "Fairy";
            }
            else if ((isRefrigerate = attacker.hasAbility("Refrigerate") && normal))
            {
                move.type = "Ice";
            }
            else if ((isNormalize = attacker.hasAbility("Normalize")))
            {
                move.type = "Normal";
            }
            if (isPixilate || isRefrigerate || isAerilate || isNormalize)
            {
                desc.attackerAbility = attacker.ability;
            }
            if (isPixilate || isRefrigerate || isAerilate)
            {
                hasAteAbilityTypeChange = true;
            }
        }

        if (attacker.hasAbility("Gale Wings") && move.hasType("Flying"))
        {
            move.priority = 1;
            desc.attackerAbility = attacker.ability;
        }

        var isGhostRevealed = attacker.hasAbility("Scrappy") || field.defenderSide.isForesight;
        var isRingTarget = defender.hasItem("Ring Target") && !defender.hasAbility("Klutz");
        var type1Effectiveness =
            getMoveEffectiveness(gen, move, defender.types[0], isGhostRevealed, field.isGravity,
                isRingTarget);
        var type2Effectiveness = JS.truthy(JS.at(defender.types, 1))
            ? getMoveEffectiveness(gen, move, defender.types[1], isGhostRevealed, field.isGravity,
                isRingTarget)
            : 1;
        var typeEffectiveness = type1Effectiveness * type2Effectiveness;

        if (typeEffectiveness == 0 && move.named("Thousand Arrows"))
        {
            typeEffectiveness = 1;
        }
        else if (typeEffectiveness == 0 && move.hasType("Ground") &&
            defender.hasItem("Iron Ball") && !defender.hasAbility("Klutz"))
        {
            typeEffectiveness = 1;
        }

        if (typeEffectiveness == 0)
        {
            return result;
        }

        if ((move.named("Sky Drop") &&
                (defender.hasType("Flying") || defender.weightkg >= 200 || field.isGravity)) ||
            (move.named("Synchronoise") && !defender.hasType(attacker.types[0]) &&
                (!JS.truthy(JS.at(attacker.types, 1)) || !defender.hasType(attacker.types[1]))) ||
            (move.named("Dream Eater") && !defender.hasStatus("slp"))
        )
        {
            return result;
        }

        if (
            (field.hasWeather("Harsh Sunshine") && move.hasType("Water")) ||
            (field.hasWeather("Heavy Rain") && move.hasType("Fire"))
        )
        {
            desc.weather = field.weather;
            return result;
        }

        if (field.hasWeather("Strong Winds") && defender.hasType("Flying") &&
            gen.types.get(toID(move.type))!.effectiveness.GetValueOrDefault("Flying", double.NaN) > 1)
        {
            typeEffectiveness /= 2;
            desc.weather = field.weather;
        }

        if ((defender.hasAbility("Wonder Guard") && typeEffectiveness <= 1) ||
            (move.hasType("Grass") && defender.hasAbility("Sap Sipper")) ||
            (move.hasType("Fire") && defender.hasAbility("Flash Fire")) ||
            (move.hasType("Water") && defender.hasAbility("Dry Skin", "Storm Drain", "Water Absorb")) ||
            (move.hasType("Electric") &&
                defender.hasAbility("Lightning Rod", "Motor Drive", "Volt Absorb")) ||
            (move.hasType("Ground") &&
                !field.isGravity && !move.named("Thousand Arrows") &&
                !defender.hasItem("Iron Ball") && defender.hasAbility("Levitate")) ||
            (JS.truthy(move.flags.bullet) && defender.hasAbility("Bulletproof")) ||
            (JS.truthy(move.flags.sound) && defender.hasAbility("Soundproof"))
        )
        {
            desc.defenderAbility = defender.ability;
            return result;
        }

        if (move.hasType("Ground") && !move.named("Thousand Arrows") &&
            !field.isGravity && defender.hasItem("Air Balloon"))
        {
            desc.defenderItem = defender.item;
            return result;
        }

        if (move.priority > 0 && field.hasTerrain("Psychic") && isGrounded(defender, field))
        {
            desc.terrain = field.terrain;
            return result;
        }

        desc.HPEVs = getStatDescriptionText(gen, defender, "hp");

        var fixedDamage = handleFixedDamageMoves(attacker, move);
        if (JS.truthy(fixedDamage))
        {
            if (attacker.hasAbility("Parental Bond"))
            {
                result.damage = new[] { fixedDamage, fixedDamage };
                desc.attackerAbility = attacker.ability;
            }
            else
            {
                result.damage = fixedDamage;
            }
            return result;
        }

        if (move.named("Final Gambit"))
        {
            result.damage = attacker.curHP();
            return result;
        }

        if (move.hits > 1)
        {
            desc.hits = move.hits;
        }

        // #endregion
        // #region Base Power

        var basePower = calculateBasePowerBWXY(
            gen,
            attacker,
            defender,
            move,
            field,
            hasAteAbilityTypeChange,
            desc
        );
        if (basePower == 0)
        {
            return result;
        }

        // #endregion
        // #region (Special) Attack

        var attack = calculateAttackBWXY(gen, attacker, defender, move, field, desc, isCritical);
        var attackStat = move.category == "Special" ? "spa" : "atk";

        // #endregion

        // #region (Special) Defense

        var defense = calculateDefenseBWXY(gen, attacker, defender, move, field, desc, isCritical);

        // #endregion
        // #region Damage

        var baseDamage = calculateBaseDamageBWXY(
            gen,
            attacker,
            basePower,
            attack,
            defense,
            move,
            field,
            desc,
            isCritical
        );

        // the random factor is applied between the crit mod and the stab mod, so don't apply anything
        // below this until we're inside the loop
        var stabMod = getStabMod(attacker, move, desc);

        var applyBurn =
            attacker.hasStatus("brn") &&
            move.category == "Physical" &&
            !attacker.hasAbility("Guts") &&
            !(move.named("Facade") && gen.num == 6);
        desc.isBurned = applyBurn;

        var finalMods = calculateFinalModsBWXY(
            gen,
            attacker,
            defender,
            move,
            field,
            desc,
            isCritical,
            typeEffectiveness
        );
        var finalMod = chainMods(finalMods, 41, 131072);

        var isSpread = field.gameType != "Singles" &&
            JS.includes(["allAdjacent", "allAdjacentFoes"], move.target);

        double[]? childDamage = null;
        if (attacker.hasAbility("Parental Bond") && move.hits == 1 && !isSpread)
        {
            var child = attacker.clone();
            child.ability = "Parental Bond (Child)";
            checkMultihitBoost(gen, child, defender, move, field, desc);
            childDamage = calculateBWXY(gen, child, defender, move, field).damage.array;
            desc.attackerAbility = attacker.ability;
        }

        var damage = new double[16];
        for (var i = 0; i < 16; i++)
        {
            damage[i] =
                getFinalDamage(baseDamage, i, typeEffectiveness, applyBurn, stabMod, finalMod);
        }
        result.damage = childDamage != null ? new[] { damage, childDamage } : damage;

        desc.attackBoost =
            move.named("Foul Play") ? defender.boosts[attackStat] : attacker.boosts[attackStat];

        if (move.timesUsed!.Value > 1 || move.hits > 1)
        {
            var damageMatrix = new List<double[]> { damage };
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
            for (var times = 1; times < numAttacks; times++)
            {
                usedItems = checkMultihitBoost(gen, attacker, defender, move,
                    field, desc, usedItems[0], usedItems[1]);
                var newAtk = calculateAttackBWXY(gen, attacker, defender, move, field, desc, isCritical);
                var newDef = calculateDefenseBWXY(gen, attacker, defender, move, field, desc, isCritical);
                // Check if lost -ate ability. Typing stays the same, only boost is lost
                // Cannot be regained during multihit move and no Normal moves with stat drawbacks
                hasAteAbilityTypeChange = hasAteAbilityTypeChange &&
                attacker.hasAbility("Aerilate", "Galvanize", "Pixilate", "Refrigerate");

                if (move.timesUsed!.Value > 1)
                {
                    // Adaptability does not change between hits of a multihit, only between turns
                    stabMod = getStabMod(attacker, move, desc);
                }

                var newBasePower = calculateBasePowerBWXY(
                    gen,
                    attacker,
                    defender,
                    move,
                    field,
                    hasAteAbilityTypeChange,
                    desc
                );
                var newBaseDamage = getBaseDamage(attacker.level, newBasePower, newAtk, newDef);
                var newFinalMods = calculateFinalModsBWXY(
                    gen,
                    attacker,
                    defender,
                    move,
                    field,
                    desc,
                    isCritical,
                    typeEffectiveness,
                    times
                );
                var newFinalMod = chainMods(newFinalMods, 41, 131072);

                var damageArray = new double[16];
                for (var i = 0; i < 16; i++)
                {
                    var newFinalDamage = getFinalDamage(
                        newBaseDamage,
                        i,
                        typeEffectiveness,
                        applyBurn,
                        stabMod,
                        newFinalMod
                    );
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

    public static double calculateBasePowerBWXY(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        bool hasAteAbilityTypeChange,
        RawDesc desc,
        double hit = 1)
    {
        double basePower;
        var turnOrder = attacker.stats.spe > defender.stats.spe ? "first" : "last";

        switch (move.name)
        {
        case "Payback":
            basePower = move.bp * (turnOrder == "last" ? 2 : 1);
            desc.moveBP = basePower;
            break;
        case "Pursuit":
            var switching = field.defenderSide.isSwitching == "out";
            basePower = move.bp * (switching ? 2 : 1);
            if (switching) desc.isSwitching = "out";
            desc.moveBP = basePower;
            break;
        case "Electro Ball":
            if (defender.stats.spe == 0) defender.stats.spe = 1;
            var r = Math.Floor(attacker.stats.spe / defender.stats.spe);
            basePower = r >= 4 ? 150 : r >= 3 ? 120 : r >= 2 ? 80 : r >= 1 ? 60 : 40;
            desc.moveBP = basePower;
            break;
        case "Gyro Ball":
            if (attacker.stats.spe == 0) attacker.stats.spe = 1;
            basePower = Math.Min(150, Math.Floor((25 * defender.stats.spe) / attacker.stats.spe) + 1);
            desc.moveBP = basePower;
            break;
        case "Punishment":
            basePower = Math.Min(200, 60 + 20 * countBoosts(gen, defender.boosts));
            desc.moveBP = basePower;
            break;
        case "Low Kick":
        case "Grass Knot":
            var w = getWeight(defender, desc, "defender");
            basePower = w >= 200 ? 120 : w >= 100 ? 100 : w >= 50 ? 80 : w >= 25 ? 60 : w >= 10 ? 40 : 20;
            desc.moveBP = basePower;
            break;
        case "Hex":
            basePower = move.bp * (JS.truthy(defender.status) ? 2 : 1);
            desc.moveBP = basePower;
            break;
        case "Heavy Slam":
        case "Heat Crash":
            var wr =
                getWeight(attacker, desc, "attacker") /
                getWeight(defender, desc, "defender");
            basePower = wr >= 5 ? 120 : wr >= 4 ? 100 : wr >= 3 ? 80 : wr >= 2 ? 60 : 40;
            desc.moveBP = basePower;
            break;
        case "Stored Power":
        case "Power Trip":
            basePower = 20 + 20 * countBoosts(gen, attacker.boosts);
            desc.moveBP = basePower;
            break;
        case "Acrobatics":
            basePower = move.bp * (attacker.hasItem("Flying Gem") || !JS.truthy(attacker.item) ? 2 : 1);
            desc.moveBP = basePower;
            break;
        case "Assurance":
            basePower = move.bp * (defender.hasAbility("Parental Bond (Child)") ? 2 : 1);
            // NOTE: desc.attackerAbility = 'Parental Bond' will already reflect this boost
            break;
        case "Wake-Up Slap":
            basePower = move.bp * (defender.hasStatus("slp") ? 2 : 1);
            desc.moveBP = basePower;
            break;
        case "Smelling Salts":
            basePower = move.bp * (defender.hasStatus("par") ? 2 : 1);
            desc.moveBP = basePower;
            break;
        case "Weather Ball":
            basePower = move.bp * (JS.truthy(field.weather) && !field.hasWeather("Strong Winds") ? 2 : 1);
            desc.moveBP = basePower;
            break;
        case "Fling":
            basePower = getFlingPower(attacker.item, gen.num);
            desc.moveBP = basePower;
            desc.attackerItem = attacker.item;
            break;
        case "Eruption":
        case "Water Spout":
            basePower = Math.Max(1, Math.Floor((150 * attacker.curHP()) / attacker.maxHP()));
            desc.moveBP = basePower;
            break;
        case "Flail":
        case "Reversal":
            var p = Math.Floor((48 * attacker.curHP()) / attacker.maxHP());
            basePower = p <= 1 ? 200 : p <= 4 ? 150 : p <= 9 ? 100 : p <= 16 ? 80 : p <= 32 ? 40 : 20;
            desc.moveBP = basePower;
            break;
        case "Nature Power":
            if (gen.num == 5)
            {
                move.category = "Physical";
                move.target = "allAdjacent";
                basePower = 100;
                desc.moveName = "Earthquake";
            }
            else
            {
                move.category = "Special";
                move.secondaries = true;
                switch (field.terrain)
                {
                case "Electric":
                    basePower = 90;
                    desc.moveName = "Thunderbolt";
                    break;
                case "Grassy":
                    basePower = 90;
                    desc.moveName = "Energy Ball";
                    break;
                case "Misty":
                    basePower = 95;
                    desc.moveName = "Moonblast";
                    break;
                default:
                    basePower = 80;
                    desc.moveName = "Tri Attack";
                    break;
                }
            }
            break;
        // Triple Kick's damage increases after each consecutive hit (10, 20, 30)
        case "Triple Kick":
            basePower = hit * 10;
            desc.moveBP = move.hits == 2 ? 30 : move.hits == 3 ? 60 : 10;
            break;
        case "Crush Grip":
        case "Wring Out":
            basePower = 100 * Math.Floor((defender.curHP() * 4096) / defender.maxHP());
            basePower = JS.or(Math.Floor(Math.Floor((120 * basePower + 2048 - 1) / 4096) / 100), 1);
            desc.moveBP = basePower;
            break;
        default:
            basePower = move.bp;
            break;
        }

        if (basePower == 0)
        {
            return 0;
        }

        var bpMods = calculateBPModsBWXY(
            gen,
            attacker,
            defender,
            move,
            field,
            desc,
            basePower,
            hasAteAbilityTypeChange,
            turnOrder,
            hit
        );

        basePower = OF16(Math.Max(1, pokeRound((basePower * chainMods(bpMods, 41, 2097152)) / 4096)));
        return basePower;
    }

    public static List<double> calculateBPModsBWXY(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc,
        double basePower,
        bool hasAteAbilityTypeChange,
        string turnOrder,
        double hit)
    {
        var bpMods = new List<double>();

        var defenderItem = (JS.truthy(defender.item) && defender.item != "")
            ? defender.item : defender.disabledItem;
        var resistedKnockOffDamage =
            !JS.truthy(defenderItem) ||
            (defender.named("Giratina-Origin") && defenderItem == "Griseous Orb") ||
            (defender.name.Contains("Arceus", StringComparison.Ordinal) && defenderItem.Contains("Plate", StringComparison.Ordinal)) ||
            (defender.name.Contains("Genesect", StringComparison.Ordinal) && defenderItem.Contains("Drive", StringComparison.Ordinal)) ||
            (defender.named("Groudon", "Groudon-Primal") && defenderItem == "Red Orb") ||
            (defender.named("Kyogre", "Kyogre-Primal") && defenderItem == "Blue Orb");

        // The last case only applies when the Pokemon is holding the Mega Stone that matches its species
        // (or when it's already a Mega-Evolution)
        if (!resistedKnockOffDamage && JS.truthy(defenderItem))
        {
            var item = gen.items.get(toID(defenderItem));
            resistedKnockOffDamage = item?.megaStone != null &&
                (JS.truthy(item.megaStone.GetValueOrDefault(defender.name)) || item.megaStone.Values.Contains(defender.name));
        }

        // Resist knock off damage if your item was already knocked off
        if (!resistedKnockOffDamage && hit > 1 && !defender.hasAbility("Sticky Hold"))
        {
            resistedKnockOffDamage = true;
        }

        // Use BasePower after moves with custom BP to determine if Technician should boost
        if ((attacker.hasAbility("Technician") && basePower <= 60) ||
            (attacker.hasAbility("Flare Boost") &&
             attacker.hasStatus("brn") && move.category == "Special") ||
            (attacker.hasAbility("Toxic Boost") &&
             attacker.hasStatus("psn", "tox") && move.category == "Physical")
        )
        {
            bpMods.Add(6144);
            desc.attackerAbility = attacker.ability;
        }
        else if (attacker.hasAbility("Analytic") && (turnOrder != "first" || attacker.abilityOn == true))
        {
            bpMods.Add(5325);
            desc.attackerAbility = attacker.ability;
        }
        else if (
            attacker.hasAbility("Sand Force") &&
            field.hasWeather("Sand") &&
            move.hasType("Rock", "Ground", "Steel")
        )
        {
            bpMods.Add(5325);
            desc.attackerAbility = attacker.ability;
            desc.weather = field.weather;
        }
        else if (
            (attacker.hasAbility("Reckless") && (move.recoil != null || move.hasCrashDamage)) ||
            (attacker.hasAbility("Iron Fist") && JS.truthy(move.flags.punch))
        )
        {
            bpMods.Add(4915);
            desc.attackerAbility = attacker.ability;
        }

        if (field.attackerSide.isCharge && move.hasType("Electric"))
        {
            bpMods.Add(8192);
            desc.isCharge = true;
        }

        if (defender.hasAbility("Heatproof") && move.hasType("Fire"))
        {
            bpMods.Add(2048);
            desc.defenderAbility = defender.ability;
        }
        else if (defender.hasAbility("Dry Skin") && move.hasType("Fire"))
        {
            bpMods.Add(5120);
            desc.defenderAbility = defender.ability;
        }

        if (attacker.hasAbility("Sheer Force") && move.secondaries == true)
        {
            bpMods.Add(5325);
            desc.attackerAbility = attacker.ability;
        }

        if (attacker.hasAbility("Rivalry") && !JS.includes([attacker.gender, defender.gender], "N"))
        {
            if (attacker.gender == defender.gender)
            {
                bpMods.Add(5120);
                desc.rivalry = "buffed";
            }
            else
            {
                bpMods.Add(3072);
                desc.rivalry = "nerfed";
            }
            desc.attackerAbility = attacker.ability;
        }

        if (JS.truthy(attacker.item) && getItemBoostType(attacker.item) == move.type)
        {
            bpMods.Add(4915);
            desc.attackerItem = attacker.item;
        }
        else if (
            (attacker.hasItem("Muscle Band") && move.category == "Physical") ||
            (attacker.hasItem("Wise Glasses") && move.category == "Special")
        )
        {
            bpMods.Add(4505);
            desc.attackerItem = attacker.item;
        }
        else if (
            (attacker.hasItem("Adamant Orb") &&
             attacker.named("Dialga") &&
             move.hasType("Steel", "Dragon")) ||
            (attacker.hasItem("Lustrous Orb") &&
             attacker.named("Palkia") &&
             move.hasType("Water", "Dragon")) ||
            (attacker.hasItem("Griseous Orb") &&
             attacker.named("Giratina-Origin") &&
             move.hasType("Ghost", "Dragon"))
        )
        {
            bpMods.Add(4915);
            desc.attackerItem = attacker.item;
        }
        else if (attacker.hasItem($"{move.type} Gem"))
        {
            bpMods.Add(gen.num > 5 ? 5325 : 6144);
            desc.attackerItem = attacker.item;
        }

        if ((move.named("Facade") && attacker.hasStatus("brn", "par", "psn", "tox")) ||
            (move.named("Brine") && defender.curHP() <= defender.maxHP() / 2) ||
            (move.named("Venoshock") && defender.hasStatus("psn", "tox")))
        {
            bpMods.Add(8192);
            desc.moveBP = basePower * 2;
        }
        else if (gen.num > 5 && move.named("Knock Off") && !resistedKnockOffDamage)
        {
            bpMods.Add(6144);
            desc.moveBP = basePower * 1.5;
        }
        else if (move.named("Solar Beam") && field.hasWeather("Rain", "Heavy Rain", "Sand", "Hail"))
        {
            bpMods.Add(2048);
            desc.moveBP = basePower / 2;
            desc.weather = field.weather;
        }

        if (field.attackerSide.isHelpingHand)
        {
            bpMods.Add(6144);
            desc.isHelpingHand = true;
        }

        if (hasAteAbilityTypeChange)
        {
            bpMods.Add(5325);
            desc.attackerAbility = attacker.ability;
        }
        else if (
            (attacker.hasAbility("Mega Launcher") && JS.truthy(move.flags.pulse)) ||
            (attacker.hasAbility("Strong Jaw") && JS.truthy(move.flags.bite))
        )
        {
            bpMods.Add(6144);
            desc.attackerAbility = attacker.ability;
        }
        else if (attacker.hasAbility("Tough Claws") && JS.truthy(move.flags.contact))
        {
            bpMods.Add(5325);
            desc.attackerAbility = attacker.ability;
        }

        var aura = $"{move.type} Aura";
        var isAttackerAura = attacker.hasAbility(aura);
        var isDefenderAura = defender.hasAbility(aura);
        var isUserAuraBreak = attacker.hasAbility("Aura Break") || defender.hasAbility("Aura Break");
        var isFieldAuraBreak = field.isAuraBreak == true;
        var isFieldFairyAura = field.isFairyAura == true && move.type == "Fairy";
        var isFieldDarkAura = field.isDarkAura == true && move.type == "Dark";
        var auraActive = isAttackerAura || isDefenderAura || isFieldFairyAura || isFieldDarkAura;
        var auraBreak = isFieldAuraBreak || isUserAuraBreak;
        if (auraActive)
        {
            if (auraBreak)
            {
                bpMods.Add(3072);
                desc.attackerAbility = attacker.ability;
                desc.defenderAbility = defender.ability;
            }
            else
            {
                bpMods.Add(5448);
                if (isAttackerAura) desc.attackerAbility = attacker.ability;
                if (isDefenderAura) desc.defenderAbility = defender.ability;
            }
        }

        // It's not actually clear if the terrain modifiers are base damage mods like weather or are
        // base power mods like in Gen 7+, but the research doesn't exist for this yet so we match PS here
        if (isGrounded(attacker, field))
        {
            if ((field.hasTerrain("Electric") && move.hasType("Electric")) ||
                (field.hasTerrain("Grassy") && move.hasType("Grass"))
            )
            {
                bpMods.Add(6144);
                desc.terrain = field.terrain;
            }
        }
        if (isGrounded(defender, field))
        {
            if ((field.hasTerrain("Misty") && move.hasType("Dragon")) ||
                (field.hasTerrain("Grassy") && move.named("Bulldoze", "Earthquake"))
            )
            {
                bpMods.Add(2048);
                desc.terrain = field.terrain;
            }
        }

        return bpMods;
    }

    public static double calculateAttackBWXY(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc,
        bool isCritical = false)
    {
        double attack;
        var attackSource = move.named("Foul Play") ? defender : attacker;
        var attackStat = move.category == "Special" ? "spa" : "atk";
        desc.attackEVs =
            move.named("Foul Play")
                ? getStatDescriptionText(gen, defender, attackStat, field.defenderSide.isPowerTrick)
                : getStatDescriptionText(gen, attacker, attackStat, field.attackerSide.isPowerTrick);
        if (field.attackerSide.isPowerTrick == true && move.category == "Physical" && !move.named("Foul Play"))
        {
            desc.isPowerTrickAttacker = true;
        }
        if (attackSource.boosts[attackStat] == 0 ||
            (isCritical && attackSource.boosts[attackStat] < 0))
        {
            attack = attackSource.rawStats[attackStat];
        }
        else if (defender.hasAbility("Unaware"))
        {
            attack = attackSource.rawStats[attackStat];
            desc.defenderAbility = defender.ability;
        }
        else
        {
            attack = getModifiedStat(attackSource.rawStats[attackStat], attackSource.boosts[attackStat]);
            desc.attackBoost = attackSource.boosts[attackStat];
        }

        // unlike all other attack modifiers, Hustle gets applied directly
        if (attacker.hasAbility("Hustle") && move.category == "Physical")
        {
            attack = pokeRound((attack * 3) / 2);
            desc.attackerAbility = attacker.ability;
        }

        var atMods = calculateAtModsBWXY(attacker, defender, move, field, desc);
        attack = OF16(Math.Max(1, pokeRound((attack * chainMods(atMods, 410, 131072)) / 4096)));
        return attack;
    }

    public static List<double> calculateAtModsBWXY(
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc)
    {
        var atMods = new List<double>();
        if (defender.hasAbility("Thick Fat") && move.hasType("Fire", "Ice"))
        {
            atMods.Add(2048);
            desc.defenderAbility = defender.ability;
        }

        if ((attacker.hasAbility("Guts") && JS.truthy(attacker.status) && move.category == "Physical") ||
            (attacker.curHP() <= attacker.maxHP() / 3 &&
                ((attacker.hasAbility("Overgrow") && move.hasType("Grass")) ||
                 (attacker.hasAbility("Blaze") && move.hasType("Fire")) ||
                 (attacker.hasAbility("Torrent") && move.hasType("Water")) ||
                 (attacker.hasAbility("Swarm") && move.hasType("Bug")))) ||
            (move.category == "Special" && attacker.abilityOn == true && attacker.hasAbility("Plus", "Minus"))
        )
        {
            atMods.Add(6144);
            desc.attackerAbility = attacker.ability;
        }
        else if (attacker.hasAbility("Flash Fire") && attacker.abilityOn == true && move.hasType("Fire"))
        {
            atMods.Add(6144);
            desc.attackerAbility = "Flash Fire";
        }
        else if (
            (attacker.hasAbility("Solar Power") &&
             field.hasWeather("Sun", "Harsh Sunshine") &&
             move.category == "Special") ||
            (attacker.named("Cherrim") &&
             attacker.hasAbility("Flower Gift") &&
             field.hasWeather("Sun", "Harsh Sunshine") &&
             move.category == "Physical")
        )
        {
            atMods.Add(6144);
            desc.attackerAbility = attacker.ability;
            desc.weather = field.weather;
        }
        else if (
            (attacker.hasAbility("Defeatist") && attacker.curHP() <= attacker.maxHP() / 2) ||
            (attacker.hasAbility("Slow Start") && attacker.abilityOn == true && move.category == "Physical")
        )
        {
            atMods.Add(2048);
            desc.attackerAbility = attacker.ability;
        }
        else if (attacker.hasAbility("Huge Power", "Pure Power") && move.category == "Physical")
        {
            atMods.Add(8192);
            desc.attackerAbility = attacker.ability;
        }

        if (
            field.attackerSide.isFlowerGift &&
            !attacker.hasAbility("Flower Gift") &&
            field.hasWeather("Sun", "Harsh Sunshine") &&
            move.category == "Physical")
        {
            atMods.Add(6144);
            desc.weather = field.weather;
            desc.isFlowerGiftAttacker = true;
        }

        if ((attacker.hasItem("Thick Club") &&
             attacker.named("Cubone", "Marowak", "Marowak-Alola") &&
             move.category == "Physical") ||
            (attacker.hasItem("Deep Sea Tooth") &&
             attacker.named("Clamperl") &&
             move.category == "Special") ||
            (attacker.hasItem("Light Ball") && attacker.name.StartsWith("Pikachu", StringComparison.Ordinal) && !move.isZ)
        )
        {
            atMods.Add(8192);
            desc.attackerItem = attacker.item;
        }
        else if (
            (attacker.hasItem("Soul Dew") &&
              attacker.named("Latios", "Latias", "Latios-Mega", "Latias-Mega") &&
              move.category == "Special") ||
            (attacker.hasItem("Choice Band") && move.category == "Physical") ||
            (attacker.hasItem("Choice Specs") && move.category == "Special")
        )
        {
            atMods.Add(6144);
            desc.attackerItem = attacker.item;
        }
        return atMods;
    }

    public static double calculateDefenseBWXY(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc,
        bool isCritical = false)
    {
        double defense;
        var defenseStat = JS.truthy(move.overrideDefensiveStat) || move.category == "Physical" ? "def" : "spd";
        var hitsPhysical = defenseStat == "def";

        desc.defenseEVs = getStatDescriptionText(
            gen, defender, defenseStat, field.defenderSide.isPowerTrick, field.isWonderRoom
        );
        if (field.defenderSide.isPowerTrick == true && (field.isWonderRoom != hitsPhysical))
        {
            desc.isPowerTrickDefender = true;
        }

        var boosts = defender.boosts[defenseStat];
        if (boosts == 0 || (isCritical && boosts > 0) ||
            move.ignoreDefensive)
        {
            defense = defender.rawStats[defenseStat];
        }
        else if (attacker.hasAbility("Unaware"))
        {
            defense = defender.rawStats[defenseStat];
            desc.attackerAbility = attacker.ability;
        }
        else
        {
            defense = getModifiedStat(defender.rawStats[defenseStat], boosts);
            desc.defenseBoost = boosts;
        }

        // unlike all other defense modifiers, Sandstorm SpD boost gets applied directly
        if (field.hasWeather("Sand") && defender.hasType("Rock") && !hitsPhysical)
        {
            defense = pokeRound((defense * 3) / 2);
            desc.weather = field.weather;
        }

        var dfMods = calculateDfModsBWXY(
            gen,
            defender,
            field,
            desc,
            hitsPhysical
        );
        defense = OF16(Math.Max(1, pokeRound((defense * chainMods(dfMods, 410, 131072)) / 4096)));
        return defense;
    }

    public static List<double> calculateDfModsBWXY(
        I.Generation gen,
        Pokemon defender,
        Field field,
        RawDesc desc,
        bool hitsPhysical = false)
    {
        var dfMods = new List<double>();
        if (defender.hasAbility("Marvel Scale") && JS.truthy(defender.status) && hitsPhysical)
        {
            dfMods.Add(6144);
            desc.defenderAbility = defender.ability;
        }
        else if (
            defender.named("Cherrim") &&
            defender.hasAbility("Flower Gift") &&
            field.hasWeather("Sun", "Harsh Sunshine") &&
            !hitsPhysical
        )
        {
            dfMods.Add(6144);
            desc.defenderAbility = defender.ability;
            desc.weather = field.weather;
        }
        else if (
            field.defenderSide.isFlowerGift &&
            field.hasWeather("Sun", "Harsh Sunshine") &&
            !hitsPhysical)
        {
            dfMods.Add(6144);
            desc.weather = field.weather;
            desc.isFlowerGiftDefender = true;
        }

        if (field.hasTerrain("Grassy") && defender.hasAbility("Grass Pelt") && hitsPhysical)
        {
            dfMods.Add(6144);
            desc.defenderAbility = defender.ability;
        }

        if ((!hitsPhysical && defender.hasItem("Soul Dew") &&
             defender.named("Latios", "Latias", "Latios-Mega", "Latias-Mega")) ||
            (defender.hasItem("Eviolite") && gen.species.get(toID(defender.name))?.nfe == true) ||
            (!hitsPhysical && defender.hasItem("Assault Vest")))
        {
            dfMods.Add(6144);
            desc.defenderItem = defender.item;
        }

        if ((defender.hasItem("Metal Powder") && defender.named("Ditto") && hitsPhysical) ||
            (defender.hasItem("Deep Sea Scale") && defender.named("Clamperl") && !hitsPhysical))
        {
            dfMods.Add(8192);
            desc.defenderItem = defender.item;
        }

        if (defender.hasAbility("Fur Coat") && hitsPhysical)
        {
            dfMods.Add(8192);
            desc.defenderAbility = defender.ability;
        }
        return dfMods;
    }


    private static double calculateBaseDamageBWXY(
        I.Generation gen,
        Pokemon attacker,
        double basePower,
        double attack,
        double defense,
        Move move,
        Field field,
        RawDesc desc,
        bool isCritical = false)
    {
        var baseDamage = getBaseDamage(attacker.level, basePower, attack, defense);

        var isSpread = field.gameType != "Singles" &&
            JS.includes(["allAdjacent", "allAdjacentFoes"], move.target);
        if (isSpread)
        {
            baseDamage = pokeRound(OF32(baseDamage * 3072) / 4096);
        }

        if (attacker.hasAbility("Parental Bond (Child)"))
        {
            baseDamage = pokeRound(OF32(baseDamage * 2048) / 4096);
        }

        if ((field.hasWeather("Sun", "Harsh Sunshine") && move.hasType("Fire")) ||
            (field.hasWeather("Rain", "Heavy Rain") && move.hasType("Water")))
        {
            baseDamage = pokeRound(OF32(baseDamage * 6144) / 4096);
            desc.weather = field.weather;
        }
        else if (
            (field.hasWeather("Sun") && move.hasType("Water")) ||
            (field.hasWeather("Rain") && move.hasType("Fire"))
        )
        {
            baseDamage = pokeRound(OF32(baseDamage * 2048) / 4096);
            desc.weather = field.weather;
        }

        if (isCritical)
        {
            baseDamage = Math.Floor(OF32(baseDamage * (gen.num > 5 ? 1.5 : 2)));
            desc.isCritical = isCritical;
        }

        return baseDamage;
    }

    private static List<double> calculateFinalModsBWXY(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc,
        bool isCritical,
        double typeEffectiveness,
        double hitCount = 0)
    {
        var finalMods = new List<double>();

        if (field.defenderSide.isReflect && move.category == "Physical" && !isCritical)
        {
            finalMods.Add(field.gameType != "Singles" ? (gen.num > 5 ? 2732 : 2703) : 2048);
            desc.isReflect = true;
        }
        else if (field.defenderSide.isLightScreen && move.category == "Special" && !isCritical)
        {
            finalMods.Add(field.gameType != "Singles" ? (gen.num > 5 ? 2732 : 2703) : 2048);
            desc.isLightScreen = true;
        }

        if (defender.hasAbility("Multiscale") && defender.curHP() == defender.maxHP() &&
            hitCount == 0 &&
            !field.defenderSide.isSR && (!JS.truthy(field.defenderSide.spikes) || defender.hasType("Flying")) &&
            !attacker.hasAbility("Parental Bond (Child)"))
        {
            finalMods.Add(2048);
            desc.defenderAbility = defender.ability;
        }

        if (attacker.hasAbility("Tinted Lens") && typeEffectiveness < 1)
        {
            finalMods.Add(8192);
            desc.attackerAbility = attacker.ability;
        }

        if (field.defenderSide.isFriendGuard)
        {
            finalMods.Add(3072);
            desc.isFriendGuard = true;
        }

        if (attacker.hasAbility("Sniper") && isCritical)
        {
            finalMods.Add(6144);
            desc.attackerAbility = attacker.ability;
        }

        if (defender.hasAbility("Solid Rock", "Filter") && typeEffectiveness > 1)
        {
            finalMods.Add(3072);
            desc.defenderAbility = defender.ability;
        }

        if (attacker.hasItem("Metronome") && move.timesUsedWithMetronome!.Value >= 1)
        {
            var timesUsedWithMetronome = Math.Floor(move.timesUsedWithMetronome!.Value);
            if (timesUsedWithMetronome <= 4)
            {
                finalMods.Add(4096 + timesUsedWithMetronome * 819);
            }
            else
            {
                finalMods.Add(8192);
            }
            desc.attackerItem = attacker.item;
        }

        if (attacker.hasItem("Expert Belt") && typeEffectiveness > 1 && !move.isZ)
        {
            finalMods.Add(4915);
            desc.attackerItem = attacker.item;
        }
        else if (attacker.hasItem("Life Orb"))
        {
            finalMods.Add(5324);
            desc.attackerItem = attacker.item;
        }

        if (move.hasType(getBerryResistType(defender.item)) &&
            (typeEffectiveness > 1 || move.hasType("Normal")) &&
            hitCount == 0 &&
            !attacker.hasAbility("Unnerve"))
        {
            finalMods.Add(2048);
            desc.defenderItem = defender.item;
        }

        return finalMods;
    }
}
