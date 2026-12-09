using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Util;
using static Smogon.Calc.Items;
using static Smogon.Calc.Mechanics.Util;

namespace Smogon.Calc.Mechanics;

public static class Champions
{
    public static Result calculateChampions(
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

        if (move.named("Meteor Beam", "Electro Shot"))
        {
            attacker.boosts.spa += attacker.hasAbility("Contrary") ? -1 : 1;
            // restrict to +- 6
            attacker.boosts.spa = Math.Min(6, Math.Max(-6, attacker.boosts.spa));
        }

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

        if (move.category == "Status")
        {
            return result;
        }

        if (move.named("Shell Side Arm") &&
            getShellSideArmCategory(attacker, defender, field.isWonderRoom) == "Physical")
        {
            move.category = "Physical";
            move.flags.contact = 1;
        }

        var breaksProtect = move.breaksProtect ||
            (attacker.hasAbility("Unseen Fist", "Piercing Drill") && JS.truthy(move.flags.contact));

        if (field.defenderSide.isProtected && !breaksProtect)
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
            "Aura Guard", "Armor Tail", "Aroma Veil", "Battle Armor",
            "Big Pecks", "Bulletproof", "Clear Body", "Contrary",
            "Damp", "Disguise", "Dry Skin", "Earth Eater", "Eelevate",
            "Filter", "Flash Fire", "Flower Veil", "Fluffy",
            "Friend Guard", "Fur Coat", "Grass Pelt", "Guard Dog",
            "Heatproof", "Heavy Metal", "Hyper Cutter", "Illuminate",
            "Immunity", "Inner Focus", "Insomnia", "Keen Eye", "Leaf Guard",
            "Levitate", "Light Metal", "Lightning Rod", "Limber",
            "Magic Bounce", "Magma Armor", "Marvel Scale", "Mirror Armor",
            "Motor Drive", "Multiscale", "Oblivious", "Overcoat", "Own Tempo",
            "Punk Rock", "Purifying Salt", "Queenly Majesty", "Sand Veil",
            "Sap Sipper", "Shell Armor", "Shield Dust", "Snow Cloak",
            "Solid Rock", "Soundproof", "Sticky Hold", "Storm Drain", "Sturdy",
            "Sweet Veil", "Tangled Feet", "Telepathy", "Thermal Exchange",
            "Thick Fat", "Unaware", "Vital Spirit", "Volt Absorb",
            "Water Absorb", "Water Bubble", "Water Veil", "White Smoke"
        );

        var attackerIgnoresAbility = attacker.hasAbility("Mold Breaker");

        if (defenderAbilityIgnored && attackerIgnoresAbility)
        {
            if (attackerIgnoresAbility) desc.attackerAbility = attacker.ability;
            defender.ability = "";
        }

        // Merciless does not ignore Shell Armor, damage dealt to a poisoned Pokemon with Shell Armor
        // will not be a critical hit (UltiMario)
        var isCritical = !defender.hasAbility("Shell Armor", "Battle Armor") &&
            (move.isCrit || (attacker.hasAbility("Merciless") && defender.hasStatus("psn", "tox"))) &&
            move.timesUsed == 1;

        var type = move.type;
        if (move.originalName == "Weather Ball")
        {
            var isMegaSol = attacker.hasAbility("Mega Sol");
            type =
                field.hasWeather("Sun", "Harsh Sunshine") || isMegaSol ? "Fire"
                : field.hasWeather("Rain", "Heavy Rain") ? "Water"
                : field.hasWeather("Sand") ? "Rock"
                : field.hasWeather("Hail", "Snow") ? "Ice"
                : "Normal";
            if (isMegaSol) desc.attackerAbility = attacker.ability; else desc.weather = field.weather;
            desc.moveType = type;
        }
        else if (
            move.originalName == "Terrain Pulse" && isGrounded(attacker, field)
        )
        {
            type =
                field.hasTerrain("Electric") ? "Electric"
                : field.hasTerrain("Grassy") ? "Grass"
                : field.hasTerrain("Misty") ? "Fairy"
                : field.hasTerrain("Psychic") ? "Psychic"
                : "Normal";
            desc.terrain = field.terrain;

            // If the Nature Power user has the ability Prankster, it cannot affect
            // Dark-types or grounded foes if Psychic Terrain is active
            if (!(move.named("Nature Power") && attacker.hasAbility("Prankster")) &&
                ((defender.types.Contains("Dark") ||
                (field.hasTerrain("Psychic") && isGrounded(defender, field)))))
            {
                desc.moveType = type;
            }
        }
        else if (move.named("Aura Wheel"))
        {
            if (attacker.named("Morpeko"))
            {
                type = "Electric";
            }
            else if (attacker.named("Morpeko-Hangry"))
            {
                type = "Dark";
            }
        }
        else if (move.named("Raging Bull"))
        {
            if (attacker.named("Tauros-Paldea-Combat"))
            {
                type = "Fighting";
            }
            else if (attacker.named("Tauros-Paldea-Blaze"))
            {
                type = "Fire";
            }
            else if (attacker.named("Tauros-Paldea-Aqua"))
            {
                type = "Water";
            }

            field.defenderSide.isReflect = false;
            field.defenderSide.isLightScreen = false;
            field.defenderSide.isAuroraVeil = false;
        }
        else if (move.named("Brick Break", "Psychic Fangs"))
        {
            field.defenderSide.isReflect = false;
            field.defenderSide.isLightScreen = false;
            field.defenderSide.isAuroraVeil = false;
        }

        if (attacker.hasAbility("Electromorphosis") && attacker.abilityOn == true)
        {
            field.attackerSide.isCharge = true;
        }

        var hasAteAbilityTypeChange = false;
        var isAerilate = false;
        var isDragonize = false;
        var isPixilate = false;
        var isRefrigerate = false;
        var isLiquidVoice = false;
        var noTypeChange = move.named(
            "Weather Ball",
            "Terrain Pulse",
            "Struggle"
        );

        if (!noTypeChange)
        {
            var normal = type == "Normal";
            if ((isAerilate = attacker.hasAbility("Aerilate") && normal))
            {
                type = "Flying";
            }
            else if ((isDragonize = attacker.hasAbility("Dragonize") && normal))
            {
                type = "Dragon";
            }
            else if ((isLiquidVoice = attacker.hasAbility("Liquid Voice") && JS.truthy(move.flags.sound)))
            {
                type = "Water";
            }
            else if ((isPixilate = attacker.hasAbility("Pixilate") && normal))
            {
                type = "Fairy";
            }
            else if ((isRefrigerate = attacker.hasAbility("Refrigerate") && normal))
            {
                type = "Ice";
            }
            if (isAerilate || isDragonize || isPixilate || isRefrigerate)
            {
                desc.attackerAbility = attacker.ability;
                hasAteAbilityTypeChange = true;
            }
            else if (isLiquidVoice)
            {
                desc.attackerAbility = attacker.ability;
            }
        }

        move.type = type;

        var isGhostRevealed = attacker.hasAbility("Scrappy");

        var type1Effectiveness = getMoveEffectiveness(
            gen,
            move,
            defender.types[0],
            isGhostRevealed,
            field.isGravity,
            false
        );
        var type2Effectiveness = JS.truthy(JS.at(defender.types, 1))
            ? getMoveEffectiveness(
                gen,
                move,
                defender.types[1],
                isGhostRevealed,
                field.isGravity,
                false
            )
            : 1;

        var typeEffectiveness = type1Effectiveness * type2Effectiveness;

        if (typeEffectiveness == 0 && move.hasType("Ground") &&
            defender.hasItem("Iron Ball") && !defender.hasAbility("Klutz"))
        {
            typeEffectiveness = 1;
        }

        if (typeEffectiveness == 0)
        {
            return result;
        }

        if (
            (move.named("Steel Roller") && !JS.truthy(field.terrain)) ||
                (move.named("Poltergeist") && !JS.truthy(defender.item))
        )
        {
            return result;
        }

        if ((move.hasType("Grass") && defender.hasAbility("Sap Sipper")) ||
            (move.hasType("Fire") && defender.hasAbility("Flash Fire")) ||
            (move.hasType("Water") && defender.hasAbility("Dry Skin", "Water Absorb")) ||
            (move.hasType("Electric") &&
                defender.hasAbility("Lightning Rod", "Motor Drive", "Volt Absorb")) ||
            (move.hasType("Ground") &&
                !field.isGravity && defender.hasAbility("Levitate", "Eelevate")) ||
            (JS.truthy(move.flags.bullet) && defender.hasAbility("Bulletproof")) ||
            (JS.truthy(move.flags.sound) && !move.named("Clangorous Soul") && defender.hasAbility("Soundproof")) ||
            (move.priority > 0 && defender.hasAbility("Queenly Majesty", "Armor Tail")) ||
            (move.hasType("Ground") && defender.hasAbility("Earth Eater"))
        )
        {
            desc.defenderAbility = defender.ability;
            return result;
        }

        if (move.hasType("Ground") && !field.isGravity && defender.hasItem("Air Balloon"))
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

        var turnOrder = attacker.stats.spe > defender.stats.spe ? "first" : "last";

        // #endregion
        // #region Base Power

        var basePower = calculateBasePowerChampions(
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
        var attack = calculateAttackChampions(gen, attacker, defender, move, field, desc, isCritical);
        // #endregion

        // #region (Special) Defense

        var defense = calculateDefenseChampions(gen, attacker, defender, move, field, desc, isCritical);
        var hitsPhysical = move.overrideDefensiveStat == "def" || move.category == "Physical";
        var defenseStat = hitsPhysical ? "def" : "spd";

        // #endregion
        // #region Damage

        var baseDamage = calculateBaseDamageChampions(
            gen,
            attacker,
            defender,
            basePower,
            attack,
            defense,
            move,
            field,
            desc,
            isCritical
        );

        // FIXME: this is incorrect, should be move.flags.heal, not move.drain
        if ((attacker.hasAbility("Gale Wings") &&
             move.hasType("Flying") &&
             attacker.curHP() == attacker.maxHP()))
        {
            move.priority = 1;
            desc.attackerAbility = attacker.ability;
        }

        if (hasTerrainSeed(defender) &&
            field.hasTerrain(JS.substring(defender.item!, 0, defender.item!.IndexOf(' '))) &&
            SEED_BOOSTED_STAT.GetValueOrDefault(defender.item!) == defenseStat)
        {
            // Last condition applies so the calc doesn't show a seed where it wouldn't affect the outcome
            // (like Grassy Seed when being hit by a special move)
            desc.defenderItem = defender.item;
        }

        // the random factor is applied between the crit mod and the stab mod, so don't apply anything
        // below this until we're inside the loop
        var stabMod = getStabMod(attacker, move, desc);

        var applyBurn =
            attacker.hasStatus("brn") &&
            move.category == "Physical" &&
            !attacker.hasAbility("Guts") &&
            !move.named("Facade");
        desc.isBurned = applyBurn;
        var finalMods = calculateFinalModsChampions(
            gen,
            attacker,
            defender,
            move,
            field,
            desc,
            isCritical,
            typeEffectiveness
        );

        var protect = false;
        if (field.defenderSide.isProtected &&
            (attacker.hasAbility("Unseen Fist", "Piercing Drill") && JS.truthy(move.flags.contact)))
        {
            protect = true;
            desc.isProtected = true;
        }

        var finalMod = chainMods(finalMods, 41, 131072);

        var isSpread = field.gameType != "Singles" &&
            JS.includes(["allAdjacent", "allAdjacentFoes"], move.target);

        double[]? childDamage = null;
        if (attacker.hasAbility("Parental Bond") && move.hits == 1 && !isSpread)
        {
            var child = attacker.clone();
            child.ability = "Parental Bond (Child)";
            checkMultihitBoost(gen, child, defender, move, field, desc);
            childDamage = calculateChampions(gen, child, defender, move, field).damage.array;
            desc.attackerAbility = attacker.ability;
        }

        var damage = new double[16];
        for (var i = 0; i < 16; i++)
        {
            damage[i] =
                getFinalDamage(baseDamage, i, typeEffectiveness, applyBurn, stabMod, finalMod, protect);
        }
        result.damage = childDamage != null ? new[] { damage, childDamage } : damage;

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
                var newAttack = calculateAttackChampions(gen, attacker, defender, move,
                    field, desc, isCritical);
                var newDefense = calculateDefenseChampions(gen, attacker, defender, move,
                    field, desc, isCritical);
                // Check if lost -ate ability. Typing stays the same, only boost is lost
                // Cannot be regained during multihit move and no Normal moves with stat drawbacks
                hasAteAbilityTypeChange = hasAteAbilityTypeChange &&
                    attacker.hasAbility("Aerilate", "Dragonize", "Pixilate", "Refrigerate");

                if (move.timesUsed!.Value > 1)
                {
                    stabMod = getStabMod(attacker, move, desc);
                }

                var newBasePower = calculateBasePowerChampions(
                    gen,
                    attacker,
                    defender,
                    move,
                    field,
                    hasAteAbilityTypeChange,
                    desc,
                    times + 1
                );
                var newBaseDamage = calculateBaseDamageChampions(
                    gen,
                    attacker,
                    defender,
                    newBasePower,
                    newAttack,
                    newDefense,
                    move,
                    field,
                    desc,
                    isCritical
                );
                var newFinalMods = calculateFinalModsChampions(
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
                        newFinalMod,
                        protect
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

    public static double calculateBasePowerChampions(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        bool hasAteAbilityTypeChange,
        RawDesc desc,
        double hit = 1)
    {
        var turnOrder = attacker.stats.spe > defender.stats.spe ? "first" : "last";

        double basePower;

        switch (move.name)
        {
            case "Payback":
                basePower = move.bp * (turnOrder == "last" ? 2 : 1);
                desc.moveBP = basePower;
                break;
            case "Electro Ball":
                var r = Math.Floor(attacker.stats.spe / defender.stats.spe);
                basePower = r >= 4 ? 150 : r >= 3 ? 120 : r >= 2 ? 80 : r >= 1 ? 60 : 40;
                if (defender.stats.spe == 0) basePower = 40;
                desc.moveBP = basePower;
                break;
            case "Gyro Ball":
                basePower = Math.Min(150, Math.Floor((25 * defender.stats.spe) / attacker.stats.spe) + 1);
                if (attacker.stats.spe == 0) basePower = 1;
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
            case "Infernal Parade":
                basePower = move.bp * (JS.truthy(defender.status) ? 2 : 1);
                desc.moveBP = basePower;
                break;
            case "Barb Barrage":
                basePower = move.bp * (defender.hasStatus("psn", "tox") ? 2 : 1);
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
                basePower = move.bp * (!JS.truthy(attacker.item) ? 2 : 1);
                desc.moveBP = basePower;
                break;
            case "Assurance":
                basePower = move.bp * (defender.hasAbility("Parental Bond (Child)") ? 2 : 1);
                // NOTE: desc.attackerAbility = 'Parental Bond' will already reflect this boost
                break;
            case "Smelling Salts":
                basePower = move.bp * (defender.hasStatus("par") ? 2 : 1);
                desc.moveBP = basePower;
                break;
            case "Weather Ball":
                basePower = move.bp * (JS.truthy(field.weather) || attacker.hasAbility("Mega Sol") ? 2 : 1);
                desc.moveBP = basePower;
                break;
            case "Terrain Pulse":
                basePower = move.bp * (isGrounded(attacker, field) && JS.truthy(field.terrain) ? 2 : 1);
                desc.moveBP = basePower;
                break;
            case "Rising Voltage":
                basePower = move.bp * ((isGrounded(defender, field) && field.hasTerrain("Electric")) ? 2 : 1);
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
            // Triple Axel's damage increases after each consecutive hit (20, 40, 60)
            case "Triple Axel":
                basePower = hit * 20;
                desc.moveBP = move.hits == 2 ? 60 : move.hits == 3 ? 120 : 20;
                break;
            case "Hard Press":
                basePower = 100 * Math.Floor((defender.curHP() * 4096) / defender.maxHP());
                basePower = JS.or(Math.Floor(Math.Floor((100 * basePower + 2048 - 1) / 4096) / 100), 1);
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
        var bpMods = calculateBPModsChampions(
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

    public static List<double> calculateBPModsChampions(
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

        // Move effects
        var defenderItem = (JS.truthy(defender.item) && defender.item != "")
            ? defender.item : defender.disabledItem;
        var resistedKnockOffDamage = !JS.truthy(defenderItem);

        // The last case only applies when the Pokemon has the Mega Stone that matches its species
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

        // Move effects
        if ((move.named("Facade") && attacker.hasStatus("brn", "par", "psn", "tox")) ||
            (move.named("Venoshock") && defender.hasStatus("psn", "tox")) ||
            (move.named("Lash Out") && (countBoosts(gen, attacker.boosts) < 0))
        )
        {
            bpMods.Add(8192);
            desc.moveBP = basePower * 2;
        }
        else if (
            move.named("Expanding Force") && isGrounded(attacker, field) && field.hasTerrain("Psychic")
        )
        {
            move.target = "allAdjacentFoes";
            bpMods.Add(6144);
            desc.moveBP = basePower * 1.5;
        }
        else if ((move.named("Knock Off") && !resistedKnockOffDamage) ||
            (move.named("Misty Explosion") && isGrounded(attacker, field) && field.hasTerrain("Misty")) ||
            (move.named("Grav Apple") && field.isGravity)
        )
        {
            bpMods.Add(6144);
            desc.moveBP = basePower * 1.5;
        }
        else if (move.named("Solar Beam", "Solar Blade") &&
            field.hasWeather("Rain", "Sand", "Hail", "Snow") && !attacker.hasAbility("Mega Sol"))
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

        // Field effects

        const double terrainMultiplier = 5325;
        if (isGrounded(attacker, field))
        {
            if ((field.hasTerrain("Electric") && move.hasType("Electric")) ||
                (field.hasTerrain("Grassy") && move.hasType("Grass")) ||
                (field.hasTerrain("Psychic") && move.hasType("Psychic"))
            )
            {
                bpMods.Add(terrainMultiplier);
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

        // Abilities

        // Use BasePower after moves with custom BP to determine if Technician should boost
        if ((attacker.hasAbility("Technician") && basePower <= 60) ||
            (attacker.hasAbility("Mega Launcher") && JS.truthy(move.flags.pulse)) ||
            (attacker.hasAbility("Strong Jaw") && JS.truthy(move.flags.bite)) ||
            (attacker.hasAbility("Steely Spirit") && move.hasType("Steel")) ||
            (attacker.hasAbility("Sharpness") && JS.truthy(move.flags.slicing))
        )
        {
            bpMods.Add(6144);
            desc.attackerAbility = attacker.ability;
        }

        if (field.attackerSide.isCharge && move.hasType("Electric"))
        {
            bpMods.Add(8192);
            desc.isCharge = true;
        }

        var aura = $"{move.type} Aura";
        var isAttackerAura = attacker.hasAbility(aura);
        var isDefenderAura = defender.hasAbility(aura);
        var isFieldFairyAura = field.isFairyAura == true && move.type == "Fairy";
        var isFieldDarkAura = field.isDarkAura == true && move.type == "Dark";
        var auraActive = isAttackerAura || isDefenderAura || isFieldFairyAura || isFieldDarkAura;
        if (auraActive)
        {
            bpMods.Add(5448);
            if (isAttackerAura) desc.attackerAbility = attacker.ability;
            if (isDefenderAura) desc.defenderAbility = defender.ability;
        }

        if (
            (attacker.hasAbility("Sheer Force") &&
                (move.secondaries == true || move.named("Electro Shot")) ||
            (attacker.hasAbility("Sand Force") &&
                field.hasWeather("Sand") && move.hasType("Rock", "Ground", "Steel")) ||
            (attacker.hasAbility("Analytic") &&
                (turnOrder != "first" || field.defenderSide.isSwitching == "out" || attacker.abilityOn == true)) ||
            (attacker.hasAbility("Tough Claws") && JS.truthy(move.flags.contact))) ||
            (attacker.hasAbility("Punk Rock") && JS.truthy(move.flags.sound))
        )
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

        // The -ate abilities already changed move typing earlier, so most checks are done and desc is set
        if (hasAteAbilityTypeChange)
        {
            bpMods.Add(4915);
        }

        if ((attacker.hasAbility("Reckless") && (move.recoil != null || move.hasCrashDamage)) ||
            (attacker.hasAbility("Iron Fist") && JS.truthy(move.flags.punch))
        )
        {
            bpMods.Add(4915);
            desc.attackerAbility = attacker.ability;
        }

        if (defender.hasAbility("Dry Skin") && move.hasType("Fire"))
        {
            bpMods.Add(5120);
            desc.defenderAbility = defender.ability;
        }

        if (attacker.hasAbility("Supreme Overlord") && JS.truthy(attacker.alliesFainted))
        {
            double[] powMod = [4096, 4506, 4915, 5325, 5734, 6144];
            bpMods.Add(powMod[(int)Math.Min(5, attacker.alliesFainted!.Value)]);
            desc.attackerAbility = attacker.ability;
            desc.alliesFainted = attacker.alliesFainted;
        }

        // Items

        if (attacker.hasItem($"{move.type} Gem"))
        {
            bpMods.Add(5325);
            desc.attackerItem = attacker.item;
        }
        else if (
            JS.truthy(attacker.item) && move.hasType(getItemBoostType(attacker.item))
        )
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

        return bpMods;
    }

    public static double calculateAttackChampions(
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
        var attackStat =
            move.named("Body Press")
                ? (field.isWonderRoom ? "spd" : "def")
                : (move.category == "Special" ? "spa" : "atk");
        // Body Press in Wonder Room uses normal Def, which checkRawStatChanges has moved to SpD
        desc.attackEVs =
            move.named("Foul Play")
                ? getStatDescriptionText(
                    gen, attackSource, attackStat, field.defenderSide.isPowerTrick
                )
                : getStatDescriptionText(
                    gen, attackSource, attackStat, field.attackerSide.isPowerTrick, field.isWonderRoom
                );
        if (field.attackerSide.isPowerTrick == true)
        {
            if ((move.category == "Physical" && !move.named("Foul Play")) || move.named("Body Press"))
            {
                desc.isPowerTrickAttacker = true;
            }
        }
        var boosts = attackSource.boosts[attackStat];
        if (boosts == 0 || (isCritical && boosts < 0))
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
            attack = getModifiedStat(attackSource.rawStats[attackStat], boosts);
            desc.attackBoost = boosts;
        }

        // unlike all other attack modifiers, Hustle gets applied directly
        if (attacker.hasAbility("Hustle") && move.category == "Physical")
        {
            attack = pokeRound((attack * 3) / 2);
            desc.attackerAbility = attacker.ability;
        }

        var atMods = calculateAtModsChampions(gen, attacker, defender, move, field, desc);
        attack = OF16(Math.Max(1, pokeRound((attack * chainMods(atMods, 410, 131072)) / 4096)));
        return attack;
    }

    public static List<double> calculateAtModsChampions(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc)
    {
        var atMods = new List<double>();

        if (
            (attacker.hasAbility("Solar Power") &&
             field.hasWeather("Sun") &&
             move.category == "Special"))
        {
            atMods.Add(6144);
            desc.attackerAbility = attacker.ability;
            desc.weather = field.weather;
        }
        else if (
            (attacker.hasAbility("Guts") && JS.truthy(attacker.status) && move.category == "Physical") ||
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
            attacker.hasAbility("Fire Mane") && move.hasType("Fire")
        )
        {
            atMods.Add(6144);
            desc.attackerAbility = attacker.ability;
        }
        else if (
            (attacker.hasAbility("Water Bubble") && move.hasType("Water")) ||
            (attacker.hasAbility("Huge Power", "Pure Power") && move.category == "Physical")
        )
        {
            atMods.Add(8192);
            desc.attackerAbility = attacker.ability;
        }
        else if (attacker.hasAbility("Stakeout") && attacker.abilityOn == true)
        {
            atMods.Add(8192);
            desc.attackerAbility = attacker.ability;
        }

        if ((defender.hasAbility("Thick Fat") && move.hasType("Fire", "Ice")) ||
            (defender.hasAbility("Water Bubble") && move.hasType("Fire")) ||
            (defender.hasAbility("Purifying Salt") && move.hasType("Ghost")))
        {
            atMods.Add(2048);
            desc.defenderAbility = defender.ability;
        }

        if (defender.hasAbility("Heatproof") && move.hasType("Fire"))
        {
            atMods.Add(2048);
            desc.defenderAbility = defender.ability;
        }

        if (attacker.hasItem("Light Ball") && attacker.name.Contains("Pikachu", StringComparison.Ordinal))
        {
            atMods.Add(8192);
            desc.attackerItem = attacker.item;
        }

        return atMods;
    }

    public static double calculateDefenseChampions(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc,
        bool isCritical = false)
    {
        double defense;
        var hitsPhysical = move.overrideDefensiveStat == "def" || move.category == "Physical";
        var defenseStat = hitsPhysical ? "def" : "spd";
        desc.defenseEVs = getStatDescriptionText(
            gen, defender, defenseStat, field.defenderSide.isPowerTrick, field.isWonderRoom
        );
        if (field.defenderSide.isPowerTrick == true && (field.isWonderRoom != hitsPhysical))
        {
            desc.isPowerTrickDefender = true;
        }

        var boosts = defender.boosts[defenseStat];
        if (boosts == 0 ||
            (isCritical && boosts > 0) ||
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
        if (!attacker.hasAbility("Mega Sol"))
        {
            if (field.hasWeather("Sand") && defender.hasType("Rock") && !hitsPhysical)
            {
                defense = pokeRound((defense * 3) / 2);
                desc.weather = field.weather;
            }
            if (field.hasWeather("Snow") && defender.hasType("Ice") && hitsPhysical)
            {
                defense = pokeRound((defense * 3) / 2);
                desc.weather = field.weather;
            }
        }

        var dfMods = calculateDfModsChampions(
            gen,
            attacker,
            defender,
            move,
            field,
            desc,
            isCritical,
            hitsPhysical
        );

        return OF16(Math.Max(1, pokeRound((defense * chainMods(dfMods, 410, 131072)) / 4096)));
    }

    public static List<double> calculateDfModsChampions(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc,
        bool isCritical = false,
        bool hitsPhysical = false)
    {
        var dfMods = new List<double>();
        if (defender.hasAbility("Marvel Scale") && JS.truthy(defender.status) && hitsPhysical)
        {
            dfMods.Add(6144);
            desc.defenderAbility = defender.ability;
        }
        else if (
            defender.hasAbility("Grass Pelt") &&
            field.hasTerrain("Grassy") &&
            hitsPhysical
        )
        {
            dfMods.Add(6144);
            desc.defenderAbility = defender.ability;
        }
        else if (defender.hasAbility("Fur Coat") && hitsPhysical)
        {
            dfMods.Add(8192);
            desc.defenderAbility = defender.ability;
        }

        return dfMods;
    }

    private static double calculateBaseDamageChampions(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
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
            baseDamage = pokeRound(OF32(baseDamage * 1024) / 4096);
        }

        var isMegaSol = attacker.hasAbility("Mega Sol");
        if (
            ((field.hasWeather("Sun") || isMegaSol) && move.hasType("Fire")) ||
            ((field.hasWeather("Rain") && !isMegaSol) && move.hasType("Water"))
        )
        {
            baseDamage = pokeRound(OF32(baseDamage * 6144) / 4096);
            if (isMegaSol) desc.attackerAbility = attacker.ability; else desc.weather = field.weather;
        }
        else if (
            ((field.hasWeather("Sun") || isMegaSol) && move.hasType("Water")) ||
            (field.hasWeather("Rain") && move.hasType("Fire"))
        )
        {
            baseDamage = pokeRound(OF32(baseDamage * 2048) / 4096);
            if (isMegaSol) desc.attackerAbility = attacker.ability; else desc.weather = field.weather;
        }

        if (isCritical)
        {
            baseDamage = Math.Floor(OF32(baseDamage * 1.5));
            desc.isCritical = isCritical;
        }

        return baseDamage;
    }

    public static List<double> calculateFinalModsChampions(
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

        if (field.defenderSide.isReflect && move.category == "Physical" &&
            !isCritical && !field.defenderSide.isAuroraVeil)
        {
            // doesn't stack with Aurora Veil
            finalMods.Add(field.gameType != "Singles" ? 2732 : 2048);
            desc.isReflect = true;
        }
        else if (
            field.defenderSide.isLightScreen && move.category == "Special" &&
            !isCritical && !field.defenderSide.isAuroraVeil
        )
        {
            // doesn't stack with Aurora Veil
            finalMods.Add(field.gameType != "Singles" ? 2732 : 2048);
            desc.isLightScreen = true;
        }
        if (field.defenderSide.isAuroraVeil && !isCritical)
        {
            finalMods.Add(field.gameType != "Singles" ? 2732 : 2048);
            desc.isAuroraVeil = true;
        }

        if (attacker.hasAbility("Sniper") && isCritical)
        {
            finalMods.Add(6144);
            desc.attackerAbility = attacker.ability;
        }

        if (defender.hasAbility("Multiscale") &&
            defender.curHP() == defender.maxHP() &&
            hitCount == 0 &&
            (!field.defenderSide.isSR && (!JS.truthy(field.defenderSide.spikes) || defender.hasType("Flying"))) &&
            !attacker.hasAbility("Parental Bond (Child)")
        )
        {
            finalMods.Add(2048);
            desc.defenderAbility = defender.ability;
        }

        var halveContactMoveDmg = defender.hasAbility("Fluffy") || defender.hasAbility("Aura Guard");
        if (halveContactMoveDmg && JS.truthy(move.flags.contact) && !attacker.hasAbility("Long Reach"))
        {
            finalMods.Add(2048);
            desc.defenderAbility = defender.ability;
        }
        else if (defender.hasAbility("Punk Rock") && JS.truthy(move.flags.sound))
        {
            finalMods.Add(2048);
            desc.defenderAbility = defender.ability;
        }

        if (defender.hasAbility("Solid Rock", "Filter") && typeEffectiveness > 1)
        {
            finalMods.Add(3072);
            desc.defenderAbility = defender.ability;
        }

        if (field.defenderSide.isFriendGuard)
        {
            finalMods.Add(3072);
            desc.isFriendGuard = true;
        }

        if (defender.hasAbility("Fluffy") && move.hasType("Fire"))
        {
            finalMods.Add(8192);
            desc.defenderAbility = defender.ability;
        }

        if (attacker.hasItem("Expert Belt") && typeEffectiveness > 1)
        {
            finalMods.Add(4915);
            desc.attackerItem = attacker.item;
        }
        else if (attacker.hasItem("Life Orb"))
        {
            finalMods.Add(5324);
            desc.attackerItem = attacker.item;
        }
        else if (attacker.hasItem("Metronome") && move.timesUsedWithMetronome!.Value >= 1)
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

        if (move.hasType(getBerryResistType(defender.item)) &&
            (typeEffectiveness > 1 || move.hasType("Normal")) &&
            hitCount == 0 &&
            !attacker.hasAbility("Unnerve"))
        {
            if (defender.hasAbility("Ripen"))
            {
                finalMods.Add(1024);
            }
            else
            {
                finalMods.Add(2048);
            }
            desc.defenderItem = defender.item;
        }

        return finalMods;
    }

    private static bool hasTerrainSeed(Pokemon pokemon)
    {
        return pokemon.hasItem("Electric Seed", "Misty Seed", "Grassy Seed", "Psychic Seed");
    }
}
