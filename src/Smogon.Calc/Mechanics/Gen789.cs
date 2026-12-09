using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Items;
using static Smogon.Calc.Mechanics.Util;
using static Smogon.Calc.Util;

namespace Smogon.Calc.Mechanics;

public static class Gen789
{
    public static Result calculateSMSSSV(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field)
    {
        // #region Initial

        checkAirLock(attacker, field);
        checkAirLock(defender, field);
        checkTeraformZero(attacker, field);
        checkTeraformZero(defender, field);
        checkForecast(attacker, field.weather);
        checkForecast(defender, field.weather);
        checkItem(attacker, field.isMagicRoom);
        checkItem(defender, field.isMagicRoom);
        checkRawStatChanges(attacker, field.attackerSide.isPowerTrick, field.isWonderRoom);
        checkRawStatChanges(defender, field.defenderSide.isPowerTrick, field.isWonderRoom);
        checkSeedBoost(attacker, field);
        checkSeedBoost(defender, field);
        checkDauntlessShield(attacker, gen);
        checkDauntlessShield(defender, gen);
        checkEmbody(attacker, gen);
        checkEmbody(defender, gen);

        computeFinalStats(gen, attacker, defender, field, "def", "spd", "spe");

        checkIntimidate(gen, attacker, defender);
        checkIntimidate(gen, defender, attacker);
        checkDownload(attacker, defender, field.isWonderRoom);
        checkDownload(defender, attacker, field.isWonderRoom);
        checkIntrepidSword(attacker, gen);
        checkIntrepidSword(defender, gen);

        checkWindRider(attacker, field.attackerSide);
        checkWindRider(defender, field.defenderSide);

        if (move.named("Meteor Beam", "Electro Shot"))
        {
            attacker.boosts.spa +=
                attacker.hasAbility("Simple") ? 2
                : attacker.hasAbility("Contrary") ? -1
                : 1;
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
            isDefenderDynamaxed = defender.isDynamaxed,
            isWonderRoom = field.isWonderRoom,
        };

        // only display tera type if it applies
        if (attacker.teraType != "Stellar" || move.name == "Tera Blast" || move.isStellarFirstUse)
        {
            // tera blast has special behavior with tera stellar
            desc.isStellarFirstUse = attacker.name != "Terapagos-Stellar" && move.name == "Tera Blast" &&
                attacker.teraType == "Stellar" && move.isStellarFirstUse;
            desc.attackerTera = attacker.teraType;
        }
        if (defender.teraType != "Stellar") desc.defenderTera = defender.teraType;

        if (move.named("Photon Geyser", "Light That Burns the Sky") ||
            (move.named("Tera Blast") && JS.truthy(attacker.teraType)) ||
            (move.named("Tera Starstorm") && JS.truthy(attacker.teraType) && attacker.named("Terapagos-Stellar")))
        {
            move.category = attacker.stats.atk > attacker.stats.spa ? "Physical" : "Special";
        }

        var result = new Result(gen, attacker, defender, move, field, 0, desc);

        if (move.category == "Status" && !move.named("Nature Power"))
        {
            return result;
        }

        if (JS.truthy(move.flags.punch) && attacker.hasItem("Punching Glove"))
        {
            desc.attackerItem = attacker.item;
            move.flags.contact = 0;
        }

        if (move.named("Shell Side Arm") &&
            getShellSideArmCategory(attacker, defender, field.isWonderRoom) == "Physical")
        {
            move.category = "Physical";
            move.flags.contact = 1;
        }

        var breaksProtect = !JS.truthy(defender.isDynamaxed) &&
            (move.breaksProtect || move.isZ || JS.truthy(attacker.isDynamaxed) ||
            (attacker.hasAbility("Unseen Fist", "Piercing Drill") && JS.truthy(move.flags.contact))) ||
            move.name == "G-Max One Blow" || move.name == "G-Max Rapid Flow";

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
            "Armor Tail", "Aroma Veil", "Aura Break", "Battle Armor",
            "Big Pecks", "Bulletproof", "Clear Body", "Contrary",
            "Damp", "Dazzling", "Disguise", "Dry Skin",
            "Earth Eater", "Eelevate", "Filter", "Flash Fire",
            "Flower Gift", "Flower Veil", "Fluffy", "Friend Guard",
            "Fur Coat", "Good as Gold", "Grass Pelt", "Guard Dog",
            "Heatproof", "Heavy Metal", "Hyper Cutter", "Ice Face",
            "Ice Scales", "Illuminate", "Immunity", "Inner Focus",
            "Insomnia", "Keen Eye", "Leaf Guard", "Levitate",
            "Light Metal", "Lightning Rod", "Limber", "Magic Bounce",
            "Magma Armor", "Marvel Scale", "Mind's Eye", "Mirror Armor",
            "Motor Drive", "Multiscale", "Oblivious", "Overcoat",
            "Own Tempo", "Pastel Veil", "Punk Rock", "Purifying Salt",
            "Queenly Majesty", "Sand Veil", "Sap Sipper", "Shell Armor",
            "Shield Dust", "Simple", "Snow Cloak", "Solid Rock",
            "Soundproof", "Sticky Hold", "Storm Drain", "Sturdy",
            "Suction Cups", "Sweet Veil", "Tangled Feet", "Telepathy",
            "Tera Shell", "Thermal Exchange", "Thick Fat", "Unaware",
            "Vital Spirit", "Volt Absorb", "Water Absorb", "Water Bubble",
            "Water Veil", "Well-Baked Body", "White Smoke", "Wind Rider",
            "Wonder Guard", "Wonder Skin"
        );

        var attackerIgnoresAbility = attacker.hasAbility("Mold Breaker", "Teravolt", "Turboblaze");
        var moveIgnoresAbility = move.named(
            "G-Max Drum Solo",
            "G-Max Fire Ball",
            "G-Max Hydrosnipe",
            "Light That Burns the Sky",
            "Menacing Moonraze Maelstrom",
            "Moongeist Beam",
            "Photon Geyser",
            "Searing Sunraze Smash",
            "Sunsteel Strike"
        );

        if (defenderAbilityIgnored && (attackerIgnoresAbility || moveIgnoresAbility))
        {
            if (attackerIgnoresAbility) desc.attackerAbility = attacker.ability;
            if (defender.hasItem("Ability Shield"))
            {
                desc.defenderItem = defender.item;
            }
            else
            {
                defender.ability = "";
            }
        }

        string[] ignoresNeutralizingGas =
        [
            "As One (Glastrier)", "As One (Spectrier)", "Battle Bond", "Comatose",
            "Disguise", "Gulp Missile", "Ice Face", "Multitype", "Neutralizing Gas",
            "Power Construct", "RKS System", "Schooling", "Shields Down",
            "Stance Change", "Tera Shift", "Zen Mode", "Zero to Hero",
        ];

        if (attacker.hasAbility("Neutralizing Gas") &&
            !ignoresNeutralizingGas.Contains(JS.or(defender.ability, "")))
        {
            desc.attackerAbility = attacker.ability;
            if (defender.hasItem("Ability Shield"))
            {
                desc.defenderItem = defender.item;
            }
            else
            {
                defender.ability = "";
            }
        }

        if (defender.hasAbility("Neutralizing Gas") &&
            !ignoresNeutralizingGas.Contains(JS.or(attacker.ability, "")))
        {
            desc.defenderAbility = defender.ability;
            if (attacker.hasItem("Ability Shield"))
            {
                desc.attackerItem = attacker.item;
            }
            else
            {
                attacker.ability = "";
            }
        }

        // Merciless does not ignore Shell Armor, damage dealt to a poisoned Pokemon with Shell Armor
        // will not be a critical hit (UltiMario)
        var isCritical = !defender.hasAbility("Battle Armor", "Shell Armor") &&
            (move.isCrit || (attacker.hasAbility("Merciless") && defender.hasStatus("psn", "tox"))) &&
            move.timesUsed == 1;

        var type = move.type;
        if (move.originalName == "Weather Ball")
        {
            var holdingUmbrella = attacker.hasItem("Utility Umbrella");
            var isMegaSol = attacker.hasAbility("Mega Sol");
            type =
                (field.hasWeather("Sun", "Harsh Sunshine") || isMegaSol) && !holdingUmbrella ? "Fire"
                : field.hasWeather("Rain", "Heavy Rain") && !holdingUmbrella ? "Water"
                : field.hasWeather("Sand") ? "Rock"
                : field.hasWeather("Hail", "Snow") ? "Ice"
                : "Normal";
            if (isMegaSol) desc.attackerAbility = attacker.ability; else desc.weather = field.weather;
            desc.moveType = type;
        }
        else if (move.named("Judgment") && JS.truthy(attacker.item) && attacker.item.Contains("Plate", StringComparison.Ordinal))
        {
            type = getItemBoostType(attacker.item)!;
        }
        else if (move.originalName == "Techno Blast" &&
            JS.truthy(attacker.item) && attacker.item.Contains("Drive", StringComparison.Ordinal))
        {
            type = getTechnoBlast(attacker.item)!;
            desc.moveType = type;
        }
        else if (move.originalName == "Multi-Attack" &&
            JS.truthy(attacker.item) && attacker.item.Contains("Memory", StringComparison.Ordinal))
        {
            type = getMultiAttack(attacker.item)!;
            desc.moveType = type;
        }
        else if (move.named("Natural Gift") && attacker.item?.EndsWith("Berry", StringComparison.Ordinal) == true)
        {
            var gift = getNaturalGift(gen, attacker.item);
            type = gift.t;
            desc.moveType = type;
            desc.attackerItem = attacker.item;
        }
        else if (
            move.named("Nature Power") ||
            (move.originalName == "Terrain Pulse" && isGrounded(attacker, field))
        )
        {
            type =
                field.hasTerrain("Electric") ? "Electric"
                : field.hasTerrain("Grassy") ? "Grass"
                : field.hasTerrain("Misty") ? "Fairy"
                : field.hasTerrain("Psychic") ? "Psychic"
                : "Normal";
            desc.terrain = field.terrain;

            if (move.isMax)
            {
                desc.moveType = type;
            }

            // If the Nature Power user has the ability Prankster, it cannot affect
            // Dark-types or grounded foes if Psychic Terrain is active
            if (!(move.named("Nature Power") && attacker.hasAbility("Prankster")) &&
                ((defender.types.Contains("Dark") ||
                (field.hasTerrain("Psychic") && isGrounded(defender, field)))))
            {
                desc.moveType = type;
            }
        }
        else if (move.originalName == "Revelation Dance")
        {
            if (JS.truthy(attacker.teraType))
            {
                type = attacker.teraType;
            }
            else if (attacker.types[0] == "???" && JS.truthy(JS.at(attacker.types, 1)))
            {
                type = JS.at(attacker.types, 1)!;
            }
            else
            {
                type = attacker.types[0];
            }
        }
        else if (move.named("Aura Wheel") && attacker.named("Morpeko-Hangry"))
        {
            type = "Dark";
        }
        else if (move.named("Raging Bull"))
        {
            if (attacker.named("Tauros"))
            {
                type = "Normal";
            }
            else if (attacker.named("Tauros-Paldea-Aqua"))
            {
                type = "Water";
            }
            else if (attacker.named("Tauros-Paldea-Blaze"))
            {
                type = "Fire";
            }
            else if (attacker.named("Tauros-Paldea-Combat"))
            {
                type = "Fighting";
            }

            field.defenderSide.isReflect = false;
            field.defenderSide.isLightScreen = false;
            field.defenderSide.isAuroraVeil = false;
        }
        else if (move.named("Ivy Cudgel"))
        {
            if (attacker.named("Ogerpon") || attacker.name.Contains("Ogerpon-Teal", StringComparison.Ordinal))
            {
                type = "Grass";
            }
            else if (attacker.name.Contains("Ogerpon-Cornerstone", StringComparison.Ordinal))
            {
                type = "Rock";
            }
            else if (attacker.name.Contains("Ogerpon-Hearthflame", StringComparison.Ordinal))
            {
                type = "Fire";
            }
            else if (attacker.name.Contains("Ogerpon-Wellspring", StringComparison.Ordinal))
            {
                type = "Water";
            }
        }
        else if (
            move.named("Tera Starstorm") && attacker.name == "Terapagos-Stellar"
        )
        {
            move.target = "allAdjacentFoes";
            type = "Stellar";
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
        var isPixilate = false;
        var isRefrigerate = false;
        var isGalvanize = false;
        var isLiquidVoice = false;
        var isNormalize = false;
        var isDragonize = false;
        var noTypeChange = move.named(
            "Revelation Dance",
            "Judgment",
            "Nature Power",
            "Techno Blast",
            "Multi-Attack",
            "Natural Gift",
            "Weather Ball",
            "Terrain Pulse",
            "Struggle"
        ) || (move.named("Tera Blast") && JS.truthy(attacker.teraType));

        if (!move.isZ && !noTypeChange)
        {
            var normal = type == "Normal";
            if ((isAerilate = attacker.hasAbility("Aerilate") && normal))
            {
                type = "Flying";
            }
            else if ((isGalvanize = attacker.hasAbility("Galvanize") && normal))
            {
                type = "Electric";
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
            else if ((isNormalize = attacker.hasAbility("Normalize"))) // Boosts any type
            {
                type = "Normal";
            }
            else if ((isDragonize = attacker.hasAbility("Dragonize") && normal))
            {
                type = "Dragon";
            }
            if (isGalvanize || isPixilate || isRefrigerate || isAerilate || isNormalize || isDragonize)
            {
                desc.attackerAbility = attacker.ability;
                hasAteAbilityTypeChange = true;
            }
            else if (isLiquidVoice)
            {
                desc.attackerAbility = attacker.ability;
            }
        }

        if (move.named("Tera Blast") && JS.truthy(attacker.teraType))
        {
            type = attacker.teraType;
        }

        move.type = type;

        var isGhostRevealed =
            attacker.hasAbility("Scrappy") || attacker.hasAbility("Mind's Eye") ||
                field.defenderSide.isForesight;
        var isRingTarget =
            defender.hasItem("Ring Target") && !defender.hasAbility("Klutz");
        var type1Effectiveness = getMoveEffectiveness(
            gen,
            move,
            defender.types[0],
            isGhostRevealed,
            field.isGravity,
            isRingTarget
        );
        var type2Effectiveness = JS.truthy(JS.at(defender.types, 1))
            ? getMoveEffectiveness(
                gen,
                move,
                JS.at(defender.types, 1)!,
                isGhostRevealed,
                field.isGravity,
                isRingTarget
            )
            : 1;

        var typeEffectiveness = type1Effectiveness * type2Effectiveness;

        if (JS.truthy(defender.teraType) && defender.teraType != "Stellar")
        {
            typeEffectiveness = getMoveEffectiveness(
                gen,
                move,
                defender.teraType,
                isGhostRevealed,
                field.isGravity,
                isRingTarget
            );
        }

        if (typeEffectiveness == 0 && move.hasType("Ground") &&
            defender.hasItem("Iron Ball") && !defender.hasAbility("Klutz"))
        {
            typeEffectiveness = 1;
        }

        if (typeEffectiveness == 0 && move.named("Thousand Arrows"))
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
                (!JS.truthy(JS.at(attacker.types, 1)) || !defender.hasType(JS.at(attacker.types, 1)))) ||
            (move.named("Dream Eater") &&
                (!(defender.hasStatus("slp") || defender.hasAbility("Comatose")))) ||
            (move.named("Steel Roller") && !JS.truthy(field.terrain)) ||
            (move.named("Poltergeist") &&
                (!JS.truthy(defender.item) || (isQPActive(defender, field) && defender.hasItem("Booster Energy"))))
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

        if (move.type == "Stellar")
        {
            desc.defenderTera = defender.teraType; // always show in this case
            typeEffectiveness = !JS.truthy(defender.teraType) ? 1 : 2;
        }

        var turn2typeEffectiveness = typeEffectiveness;

        // Tera Shell works only at full HP, but for all hits of multi-hit moves
        if (defender.hasAbility("Tera Shell") &&
            defender.curHP() == defender.maxHP() &&
            (!field.defenderSide.isSR && (!JS.truthy(field.defenderSide.spikes) || defender.hasType("Flying")) ||
            defender.hasItem("Heavy-Duty Boots"))
        )
        {
            typeEffectiveness = 0.5;
            desc.defenderAbility = defender.ability;
        }

        if ((defender.hasAbility("Wonder Guard") && typeEffectiveness <= 1) ||
            (move.hasType("Grass") && defender.hasAbility("Sap Sipper")) ||
            (move.hasType("Fire") && defender.hasAbility("Flash Fire", "Well-Baked Body")) ||
            (move.hasType("Water") && defender.hasAbility("Dry Skin", "Storm Drain", "Water Absorb")) ||
            (move.hasType("Electric") &&
                defender.hasAbility("Lightning Rod", "Motor Drive", "Volt Absorb")) ||
            (move.hasType("Ground") &&
                !field.isGravity && !move.named("Thousand Arrows") &&
                !defender.hasItem("Iron Ball") && defender.hasAbility("Levitate", "Eelevate")) ||
            (JS.truthy(move.flags.bullet) && defender.hasAbility("Bulletproof")) ||
            (JS.truthy(move.flags.sound) && !move.named("Clangorous Soul") && defender.hasAbility("Soundproof")) ||
            (move.priority > 0 && defender.hasAbility("Queenly Majesty", "Dazzling", "Armor Tail")) ||
            (move.hasType("Ground") && defender.hasAbility("Earth Eater")) ||
            (JS.truthy(move.flags.wind) && defender.hasAbility("Wind Rider"))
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

        var weightBasedMove = move.named("Heat Crash", "Heavy Slam", "Low Kick", "Grass Knot");
        if (JS.truthy(defender.isDynamaxed) && weightBasedMove)
        {
            return result;
        }

        desc.HPEVs = getStatDescriptionText(gen, defender, "hp");

        var fixedDamage = handleFixedDamageMoves(attacker, move);
        if (JS.truthy(fixedDamage))
        {
            if (attacker.hasAbility("Parental Bond"))
            {
                result.damage = new double[] { fixedDamage, fixedDamage };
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

        if (move.named("Guardian of Alola"))
        {
            var zLostHP = Math.Floor((defender.curHP() * 3) / 4);
            if (field.defenderSide.isProtected && JS.truthy(attacker.item) && attacker.item.Contains(" Z", StringComparison.Ordinal))
            {
                zLostHP = Math.Ceiling(zLostHP / 4 - 0.5);
            }
            result.damage = zLostHP;
            return result;
        }

        if (move.named("Nature's Madness"))
        {
            var lostHP = field.defenderSide.isProtected ? 0 : Math.Floor(defender.curHP() / 2);
            result.damage = lostHP;
            return result;
        }

        if (move.named("Spectral Thief"))
        {
            foreach (var stat in defender.boosts.keys())
            {
                if (defender.boosts[stat] > 0)
                {
                    attacker.boosts[stat] +=
                        attacker.hasAbility("Contrary") ? -defender.boosts[stat] : defender.boosts[stat];
                    if (attacker.boosts[stat] > 6) attacker.boosts[stat] = 6;
                    if (attacker.boosts[stat] < -6) attacker.boosts[stat] = -6;
                    attacker.stats[stat] = getModifiedStat(attacker.rawStats[stat], attacker.boosts[stat]);
                    defender.boosts[stat] = 0;
                    defender.stats[stat] = defender.rawStats[stat];
                }
            }
        }

        if (move.hits > 1)
        {
            desc.hits = move.hits;
        }

        var turnOrder = attacker.stats.spe > defender.stats.spe ? "first" : "last";

        // #endregion
        // #region Base Power

        var basePower = calculateBasePowerSMSSSV(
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
        var attack = calculateAttackSMSSSV(gen, attacker, defender, move, field, desc, isCritical);
        // #endregion

        // #region (Special) Defense

        var defense = calculateDefenseSMSSSV(gen, attacker, defender, move, field, desc, isCritical);
        var hitsPhysical = move.overrideDefensiveStat == "def" || move.category == "Physical";
        var defenseStat = hitsPhysical ? "def" : "spd";

        // #endregion
        // #region Damage

        var baseDamage = calculateBaseDamageSMSSSV(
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
        if ((attacker.hasAbility("Triage") && move.drain != null) ||
            (attacker.hasAbility("Gale Wings") &&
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
        var preStellarStabMod = getStabMod(attacker, move, desc);
        var stabMod = getStellarStabMod(attacker, move, preStellarStabMod);

        var applyBurn =
            attacker.hasStatus("brn") &&
            move.category == "Physical" &&
            !attacker.hasAbility("Guts") &&
            !move.named("Facade");
        desc.isBurned = applyBurn;
        var finalMods = calculateFinalModsSMSSSV(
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
        if (field.defenderSide.isProtected)
        {
            if (JS.truthy(attacker.isDynamaxed) &&
            !(move.name == "G-Max One Blow" || move.name == "G-Max Rapid Flow") ||
            !JS.truthy(attacker.isDynamaxed) && (attacker.hasAbility("Unseen Fist", "Piercing Drill") ||
            (move.isZ && JS.truthy(attacker.item) && attacker.item.Contains(" Z", StringComparison.Ordinal))))
            {
                protect = true;
                desc.isProtected = true;
            }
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
            childDamage = calculateSMSSSV(gen, child, defender, move, field).damage.array;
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
            var damageMatrix = new double[(int)Math.Ceiling(numAttacks)][];
            damageMatrix[0] = damage;
            for (var times = 1; times < numAttacks; times++)
            {
                usedItems = checkMultihitBoost(gen, attacker, defender, move,
                    field, desc, usedItems[0], usedItems[1]);
                var newAttack = calculateAttackSMSSSV(gen, attacker, defender, move,
                    field, desc, isCritical);
                var newDefense = calculateDefenseSMSSSV(gen, attacker, defender, move,
                    field, desc, isCritical);
                // Check if lost -ate ability. Typing stays the same, only boost is lost
                // Cannot be regained during multihit move and no Normal moves with stat drawbacks
                hasAteAbilityTypeChange = hasAteAbilityTypeChange &&
                    attacker.hasAbility(
                        "Aerilate", "Galvanize", "Pixilate", "Refrigerate", "Normalize", "Dragonize"
                    );

                if (move.timesUsed!.Value > 1)
                {
                    // Adaptability does not change between hits of a multihit, only between turns
                    preStellarStabMod = getStabMod(attacker, move, desc);
                    // Hack to make Tera Shell with multihit moves, but not over multiple turns
                    typeEffectiveness = turn2typeEffectiveness;
                    // Stellar damage boost applies for 1 turn, but all hits of multihit.
                    stabMod = getStellarStabMod(attacker, move, preStellarStabMod, times);
                }

                var newBasePower = calculateBasePowerSMSSSV(
                    gen,
                    attacker,
                    defender,
                    move,
                    field,
                    hasAteAbilityTypeChange,
                    desc,
                    times + 1
                );
                var newBaseDamage = calculateBaseDamageSMSSSV(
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
                var newFinalMods = calculateFinalModsSMSSSV(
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
                damageMatrix[times] = damageArray;
            }
            result.damage = damageMatrix;
            desc.defenseBoost = origDefBoost;
            desc.attackBoost = origAtkBoost;
        }


        // #endregion

        return result;
    }

    public static double calculateBasePowerSMSSSV(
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
            case "Bolt Beak":
            case "Fishious Rend":
                basePower = move.bp * (turnOrder != "last" ? 2 : 1);
                desc.moveBP = basePower;
                break;
            case "Pursuit":
                var switching = field.defenderSide.isSwitching == "out";
                basePower = move.bp * (switching ? 2 : 1);
                if (switching) desc.isSwitching = "out";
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
                // Hex deals double damage to Pokemon with Comatose (ih8ih8sn0w)
                basePower = move.bp * (JS.truthy(defender.status) || defender.hasAbility("Comatose") ? 2 : 1);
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
                basePower = move.bp * (attacker.hasItem("Flying Gem") ||
                    (!JS.truthy(attacker.item) ||
                        (isQPActive(attacker, field) && attacker.hasItem("Booster Energy"))) ? 2 : 1);
                desc.moveBP = basePower;
                break;
            case "Assurance":
                basePower = move.bp * (defender.hasAbility("Parental Bond (Child)") ? 2 : 1);
                // NOTE: desc.attackerAbility = 'Parental Bond' will already reflect this boost
                break;
            case "Wake-Up Slap":
                // Wake-Up Slap deals double damage to Pokemon with Comatose (ih8ih8sn0w)
                basePower = move.bp * (defender.hasStatus("slp") || defender.hasAbility("Comatose") ? 2 : 1);
                desc.moveBP = basePower;
                break;
            case "Smelling Salts":
                basePower = move.bp * (defender.hasStatus("par") ? 2 : 1);
                desc.moveBP = basePower;
                break;
            case "Weather Ball":
                var isStrongWinds = field.hasWeather("Strong Winds");
                var isMegaSol = attacker.hasAbility("Mega Sol");
                basePower = move.bp * ((JS.truthy(field.weather) && !isStrongWinds) || isMegaSol ? 2 : 1);
                if (field.hasWeather("Sun", "Harsh Sunshine", "Rain", "Heavy Rain") &&
                    attacker.hasItem("Utility Umbrella") && !isMegaSol) basePower = move.bp;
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
            case "Psyblade":
                basePower = move.bp * (field.hasTerrain("Electric") ? 1.5 : 1);
                if (field.hasTerrain("Electric"))
                {
                    desc.moveBP = basePower;
                    desc.terrain = field.terrain;
                }
                break;
            case "Fling":
                basePower = getFlingPower(attacker.item, gen.num);
                desc.moveBP = basePower;
                desc.attackerItem = attacker.item;
                break;
            case "Dragon Energy":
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
            case "Natural Gift":
                if (attacker.item?.EndsWith("Berry", StringComparison.Ordinal) == true)
                {
                    var gift = getNaturalGift(gen, attacker.item);
                    basePower = gift.p;
                    desc.attackerItem = attacker.item;
                    desc.moveBP = move.bp;
                }
                else
                {
                    basePower = move.bp;
                }
                break;
            case "Nature Power":
                move.category = "Special";
                move.secondaries = true;

                // Nature Power cannot affect Dark-types if it is affected by Prankster
                if (attacker.hasAbility("Prankster") && defender.types.Contains("Dark"))
                {
                    basePower = 0;
                    desc.moveName = "Nature Power";
                    desc.attackerAbility = "Prankster";
                    break;
                }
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
                    case "Psychic":
                        // Nature Power does not affect grounded Pokemon if it is affected by
                        // Prankster and there is Psychic Terrain active
                        if (attacker.hasAbility("Prankster") && isGrounded(defender, field))
                        {
                            basePower = 0;
                            desc.attackerAbility = "Prankster";
                        }
                        else
                        {
                            basePower = 90;
                            desc.moveName = "Psychic";
                        }
                        break;
                    default:
                        basePower = 80;
                        desc.moveName = "Tri Attack";
                        break;
                }
                break;
            case "Water Shuriken":
                basePower = attacker.named("Greninja-Ash") && attacker.hasAbility("Battle Bond") ? 20 : 15;
                desc.moveBP = basePower;
                break;
            // Triple Axel's damage increases after each consecutive hit (20, 40, 60)
            case "Triple Axel":
                basePower = hit * 20;
                desc.moveBP = move.hits == 2 ? 60 : move.hits == 3 ? 120 : 20;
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
            case "Hard Press":
                basePower = 100 * Math.Floor((defender.curHP() * 4096) / defender.maxHP());
                basePower = JS.or(Math.Floor(Math.Floor((100 * basePower + 2048 - 1) / 4096) / 100), 1);
                desc.moveBP = basePower;
                break;
            case "Tera Blast":
                basePower = attacker.teraType == "Stellar" ? 100 : 80;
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
        if (move.named(
            "Breakneck Blitz", "Bloom Doom", "Inferno Overdrive", "Hydro Vortex", "Gigavolt Havoc",
            "Subzero Slammer", "Supersonic Skystrike", "Savage Spin-Out", "Acid Downpour", "Tectonic Rage",
            "Continental Crush", "All-Out Pummeling", "Shattered Psyche", "Never-Ending Nightmare",
            "Devastating Drake", "Black Hole Eclipse", "Corkscrew Crash", "Twinkle Tackle"
        ) || move.isMax)
        {
            // show z-move power in description
            desc.moveBP = move.bp;
        }
        var bpMods = calculateBPModsSMSSSV(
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
        if (
            JS.truthy(attacker.teraType) &&
            ((move.type == attacker.teraType && attacker.hasType(attacker.teraType)) ||
            (attacker.teraType == "Stellar" && move.isStellarFirstUse)) &&
            move.hits == 1 && !move.multiaccuracy &&
            move.priority <= 0 && move.bp > 0 &&
            !move.named("Dragon Energy", "Eruption", "Water Spout") &&
            basePower < 60 && gen.num >= 9
        )
        {
            basePower = 60;
            desc.moveBP = 60;
        }
        return basePower;
    }

    public static List<double> calculateBPModsSMSSSV(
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
        var resistedKnockOffDamage =
            (!JS.truthy(defenderItem) || (isQPActive(defender, field) && defenderItem == "Booster Energy")) ||
            (defender.named("Dialga-Origin") && defenderItem == "Adamant Crystal") ||
            (defender.named("Palkia-Origin") && defenderItem == "Lustrous Globe") ||
            // Griseous Core for gen 9, Griseous Orb otherwise
            (defender.name.Contains("Giratina-Origin", StringComparison.Ordinal) && defenderItem.Contains("Griseous", StringComparison.Ordinal)) ||
            (defender.name.Contains("Arceus", StringComparison.Ordinal) && defenderItem.Contains("Plate", StringComparison.Ordinal)) ||
            (defender.name.Contains("Genesect", StringComparison.Ordinal) && defenderItem.Contains("Drive", StringComparison.Ordinal)) ||
            (defender.named("Groudon", "Groudon-Primal") && defenderItem == "Red Orb") ||
            (defender.named("Kyogre", "Kyogre-Primal") && defenderItem == "Blue Orb") ||
            (defender.name.Contains("Silvally", StringComparison.Ordinal) && defenderItem.Contains("Memory", StringComparison.Ordinal)) ||
            defenderItem.Contains(" Z", StringComparison.Ordinal) ||
            (defender.name.Contains("Zacian", StringComparison.Ordinal) && defenderItem == "Rusted Sword") ||
            (defender.name.Contains("Zamazenta", StringComparison.Ordinal) && defenderItem == "Rusted Shield") ||
            (defender.name.Contains("Ogerpon-Cornerstone", StringComparison.Ordinal) && defenderItem == "Cornerstone Mask") ||
            (defender.name.Contains("Ogerpon-Hearthflame", StringComparison.Ordinal) && defenderItem == "Hearthflame Mask") ||
            (defender.name.Contains("Ogerpon-Wellspring", StringComparison.Ordinal) && defenderItem == "Wellspring Mask") ||
            (defender.named("Venomicon-Epilogue") && defenderItem == "Vile Vial");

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

        if ((move.named("Facade") && attacker.hasStatus("brn", "par", "psn", "tox")) ||
            (move.named("Brine") && defender.curHP() <= defender.maxHP() / 2) ||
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
            field.hasWeather("Rain", "Heavy Rain", "Sand", "Hail", "Snow"))
        {
            bpMods.Add(2048);
            desc.moveBP = basePower / 2;
            desc.weather = field.weather;
        }
        else if (move.named("Collision Course", "Electro Drift"))
        {
            var isGhostRevealed =
                attacker.hasAbility("Scrappy") || attacker.hasAbility("Mind's Eye") ||
                field.defenderSide.isForesight;
            var isRingTarget =
                defender.hasItem("Ring Target") && !defender.hasAbility("Klutz");
            string[] types = JS.truthy(defender.teraType) && defender.teraType != "Stellar"
                ? [defender.teraType] : defender.types;
            var type1Effectiveness = getMoveEffectiveness(
                gen,
                move,
                types[0],
                isGhostRevealed,
                field.isGravity,
                isRingTarget
            );
            var type2Effectiveness = JS.truthy(JS.at(types, 1)) ? getMoveEffectiveness(
                gen,
                move,
                JS.at(types, 1)!,
                isGhostRevealed,
                field.isGravity,
                isRingTarget
            ) : 1;
            if (type1Effectiveness * type2Effectiveness >= 2)
            {
                bpMods.Add(5461);
                desc.moveBP = basePower * (5461.0 / 4096);
            }
        }

        if (field.attackerSide.isHelpingHand)
        {
            bpMods.Add(6144);
            desc.isHelpingHand = true;
        }

        // Field effects

        var terrainMultiplier = gen.num > 7 ? 5325 : 6144;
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
            (attacker.hasAbility("Flare Boost") &&
                attacker.hasStatus("brn") && move.category == "Special") ||
            (attacker.hasAbility("Toxic Boost") &&
                attacker.hasStatus("psn", "tox") && move.category == "Physical") ||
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
        var isUserAuraBreak = attacker.hasAbility("Aura Break") || defender.hasAbility("Aura Break");
        var isFieldAuraBreak = field.isAuraBreak;
        var isFieldFairyAura = field.isFairyAura == true && move.type == "Fairy";
        var isFieldDarkAura = field.isDarkAura == true && move.type == "Dark";
        var auraActive = isAttackerAura || isDefenderAura || isFieldFairyAura || isFieldDarkAura;
        var auraBreak = isFieldAuraBreak == true || isUserAuraBreak;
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

        // Sheer Force does not power up max moves or remove the effects (SadisticMystic)
        if (
            (attacker.hasAbility("Sheer Force") &&
                (move.secondaries == true || move.named("Electro Shot", "Order Up")) && !move.isMax) ||
            (attacker.hasAbility("Sand Force") &&
                field.hasWeather("Sand") && move.hasType("Rock", "Ground", "Steel")) ||
            (attacker.hasAbility("Analytic") &&
                (turnOrder != "first" || field.defenderSide.isSwitching == "out" || attacker.abilityOn == true)) ||
            (attacker.hasAbility("Tough Claws") && JS.truthy(move.flags.contact)) ||
            (attacker.hasAbility("Punk Rock") && JS.truthy(move.flags.sound))
        )
        {
            bpMods.Add(5325);
            desc.attackerAbility = attacker.ability;
        }

        if (field.attackerSide.isBattery && move.category == "Special")
        {
            bpMods.Add(5325);
            desc.isBattery = true;
        }

        if (field.attackerSide.isPowerSpot)
        {
            bpMods.Add(5325);
            desc.isPowerSpot = true;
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
        // However, Max Moves also don't boost -ate Abilities
        if (!move.isMax && hasAteAbilityTypeChange)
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

        if (gen.num <= 8 && defender.hasAbility("Heatproof") && move.hasType("Fire"))
        {
            bpMods.Add(2048);
            desc.defenderAbility = defender.ability;
        }
        else if (defender.hasAbility("Dry Skin") && move.hasType("Fire"))
        {
            bpMods.Add(5120);
            desc.defenderAbility = defender.ability;
        }

        if (attacker.hasAbility("Supreme Overlord") && JS.truthy(attacker.alliesFainted))
        {
            var powMod = new double[] { 4096, 4506, 4915, 5325, 5734, 6144 };
            bpMods.Add(powMod[(int)Math.Min(5, attacker.alliesFainted.Value)]);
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
            (((attacker.hasItem("Adamant Crystal") && attacker.named("Dialga-Origin")) ||
              (attacker.hasItem("Adamant Orb") && attacker.named("Dialga"))) &&
             move.hasType("Steel", "Dragon")) ||
            (((attacker.hasItem("Lustrous Orb") &&
             attacker.named("Palkia")) ||
              (attacker.hasItem("Lustrous Globe") && attacker.named("Palkia-Origin"))) &&
             move.hasType("Water", "Dragon")) ||
            (((attacker.hasItem("Griseous Orb") || attacker.hasItem("Griseous Core")) &&
             (attacker.named("Giratina-Origin") || attacker.named("Giratina"))) &&
             move.hasType("Ghost", "Dragon")) ||
            (attacker.hasItem("Vile Vial") &&
             attacker.named("Venomicon-Epilogue") &&
             move.hasType("Poison", "Flying")) ||
            (attacker.hasItem("Soul Dew") &&
             attacker.named("Latios", "Latias", "Latios-Mega", "Latias-Mega") &&
             move.hasType("Psychic", "Dragon")) ||
             JS.truthy(attacker.item) && move.hasType(getItemBoostType(attacker.item)) ||
            (attacker.name.Contains("Ogerpon-Cornerstone", StringComparison.Ordinal) && attacker.hasItem("Cornerstone Mask")) ||
            (attacker.name.Contains("Ogerpon-Hearthflame", StringComparison.Ordinal) && attacker.hasItem("Hearthflame Mask")) ||
            (attacker.name.Contains("Ogerpon-Wellspring", StringComparison.Ordinal) && attacker.hasItem("Wellspring Mask"))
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
        else if (attacker.hasItem("Punching Glove") && JS.truthy(move.flags.punch))
        {
            bpMods.Add(4506);
        }
        return bpMods;
    }

    public static double calculateAttackSMSSSV(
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
        var atMods = calculateAtModsSMSSSV(gen, attacker, defender, move, field, desc);
        attack = OF16(Math.Max(1, pokeRound((attack * chainMods(atMods, 410, 131072)) / 4096)));
        return attack;
    }

    public static List<double> calculateAtModsSMSSSV(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc)
    {
        var atMods = new List<double>();

        // Slow Start also halves damage with special Z-moves
        if ((attacker.hasAbility("Slow Start") && attacker.abilityOn == true &&
             (move.category == "Physical" || (move.category == "Special" && move.isZ))) ||
            (attacker.hasAbility("Defeatist") && attacker.curHP() <= attacker.maxHP() / 2)
        )
        {
            atMods.Add(2048);
            desc.attackerAbility = attacker.ability;
        }
        else if (
            (attacker.hasAbility("Solar Power") &&
             field.hasWeather("Sun", "Harsh Sunshine") &&
             move.category == "Special") ||
            (attacker.named("Cherrim") &&
             attacker.hasAbility("Flower Gift") &&
             field.hasWeather("Sun", "Harsh Sunshine") &&
             move.category == "Physical"))
        {
            atMods.Add(6144);
            desc.attackerAbility = attacker.ability;
            desc.weather = field.weather;
        }
        else if (
            // Gorilla Tactics has no effect during Dynamax (Anubis)
            (attacker.hasAbility("Gorilla Tactics") && move.category == "Physical" &&
             !JS.truthy(attacker.isDynamaxed)))
        {
            atMods.Add(6144);
            desc.attackerAbility = attacker.ability;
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
            (attacker.hasAbility("Steelworker") && move.hasType("Steel")) ||
            (attacker.hasAbility("Dragon's Maw") && move.hasType("Dragon")) ||
            (attacker.hasAbility("Rocky Payload") && move.hasType("Rock")) ||
            (attacker.hasAbility("Fire Mane") && move.hasType("Fire"))
        )
        {
            atMods.Add(6144);
            desc.attackerAbility = attacker.ability;
        }
        else if (attacker.hasAbility("Transistor") && move.hasType("Electric"))
        {
            atMods.Add(gen.num >= 9 ? 5325 : 6144);
            desc.attackerAbility = attacker.ability;
        }
        else if (attacker.hasAbility("Stakeout") && attacker.abilityOn == true)
        {
            atMods.Add(8192);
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

        if (
            field.attackerSide.isSteelySpirit &&
            move.hasType("Steel")
        )
        {
            atMods.Add(6144);
            desc.isSteelySpiritAttacker = true;
        }

        if ((defender.hasAbility("Thick Fat") && move.hasType("Fire", "Ice")) ||
            (defender.hasAbility("Water Bubble") && move.hasType("Fire")) ||
           (defender.hasAbility("Purifying Salt") && move.hasType("Ghost")))
        {
            atMods.Add(2048);
            desc.defenderAbility = defender.ability;
        }

        if (gen.num >= 9 && defender.hasAbility("Heatproof") && move.hasType("Fire"))
        {
            atMods.Add(2048);
            desc.defenderAbility = defender.ability;
        }
        // Pokemon with "-of Ruin" Ability are immune to the opposing "-of Ruin" ability
        var isTabletsOfRuinActive = (defender.hasAbility("Tablets of Ruin") || field.isTabletsOfRuin == true) &&
            !attacker.hasAbility("Tablets of Ruin");
        var isVesselOfRuinActive = (defender.hasAbility("Vessel of Ruin") || field.isVesselOfRuin == true) &&
            !attacker.hasAbility("Vessel of Ruin");
        if (
            (isTabletsOfRuinActive && move.category == "Physical") ||
            (isVesselOfRuinActive && move.category == "Special")
        )
        {
            if (defender.hasAbility("Tablets of Ruin") || defender.hasAbility("Vessel of Ruin"))
            {
                desc.defenderAbility = defender.ability;
            }
            else
            {
                if (move.category == "Special") desc.isVesselOfRuin = true; else desc.isTabletsOfRuin = true;
            }
            atMods.Add(3072);
        }

        if (isQPActive(attacker, field))
        {
            if (
                (move.category == "Physical" && getQPBoostedStat(attacker) == "atk") ||
                (move.category == "Special" && getQPBoostedStat(attacker) == "spa")
            )
            {
                atMods.Add(5325);
                desc.attackerAbility = attacker.ability;
            }
        }

        if (
            (attacker.hasAbility("Hadron Engine") && move.category == "Special" &&
                field.hasTerrain("Electric")) ||
            (attacker.hasAbility("Orichalcum Pulse") && move.category == "Physical" &&
                field.hasWeather("Sun", "Harsh Sunshine") && !attacker.hasItem("Utility Umbrella"))
        )
        {
            atMods.Add(5461);
            desc.attackerAbility = attacker.ability;
        }

        if ((attacker.hasItem("Thick Club") &&
             attacker.named("Cubone", "Marowak", "Marowak-Alola", "Marowak-Alola-Totem") &&
             move.category == "Physical") ||
            (attacker.hasItem("Deep Sea Tooth") &&
             attacker.named("Clamperl") &&
             move.category == "Special") ||
            (attacker.hasItem("Light Ball") && attacker.name.Contains("Pikachu", StringComparison.Ordinal) && !move.isZ)
        )
        {
            atMods.Add(8192);
            desc.attackerItem = attacker.item;
            // Choice Band/Scarf/Specs move lock and stat boosts are ignored during Dynamax (Anubis)
        }
        else if (!move.isZ && !move.isMax &&
            ((attacker.hasItem("Choice Band") && move.category == "Physical") ||
              (attacker.hasItem("Choice Specs") && move.category == "Special"))
        )
        {
            atMods.Add(6144);
            desc.attackerItem = attacker.item;
        }
        return atMods;
    }

    public static double calculateDefenseSMSSSV(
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
        else if (attacker.hasAbility("Unaware") || move.name == "Nihil Light")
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
        if (field.hasWeather("Snow") && defender.hasType("Ice") && hitsPhysical)
        {
            defense = pokeRound((defense * 3) / 2);
            desc.weather = field.weather;
        }

        var dfMods = calculateDfModsSMSSSV(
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

    public static List<double> calculateDfModsSMSSSV(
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
        // Pokemon with "-of Ruin" Ability are immune to the opposing "-of Ruin" ability
        var isSwordOfRuinActive = (attacker.hasAbility("Sword of Ruin") || field.isSwordOfRuin == true) &&
            !defender.hasAbility("Sword of Ruin");
        var isBeadsOfRuinActive = (attacker.hasAbility("Beads of Ruin") || field.isBeadsOfRuin == true) &&
            !defender.hasAbility("Beads of Ruin");
        if (
            (isSwordOfRuinActive && hitsPhysical) ||
            (isBeadsOfRuinActive && !hitsPhysical)
        )
        {
            if (attacker.hasAbility("Sword of Ruin") || attacker.hasAbility("Beads of Ruin"))
            {
                desc.attackerAbility = attacker.ability;
            }
            else
            {
                if (hitsPhysical) desc.isSwordOfRuin = true; else desc.isBeadsOfRuin = true;
            }
            dfMods.Add(3072);
        }

        if (isQPActive(defender, field))
        {
            if (
                (hitsPhysical && getQPBoostedStat(defender) == "def") ||
                (!hitsPhysical && getQPBoostedStat(defender) == "spd")
            )
            {
                desc.defenderAbility = defender.ability;
                dfMods.Add(5324);
            }
        }

        if ((defender.hasItem("Eviolite") &&
            (defender.name == "Dipplin" || gen.species.get(toID(defender.name))?.nfe == true)) ||
            (!hitsPhysical && defender.hasItem("Assault Vest")))
        {
            dfMods.Add(6144);
            desc.defenderItem = defender.item;
        }
        else if (
            (defender.hasItem("Metal Powder") && defender.named("Ditto") && hitsPhysical) ||
            (defender.hasItem("Deep Sea Scale") && defender.named("Clamperl") && !hitsPhysical)
        )
        {
            dfMods.Add(8192);
            desc.defenderItem = defender.item;
        }
        return dfMods;
    }

    private static double calculateBaseDamageSMSSSV(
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
            (field.hasWeather("Sun") || isMegaSol) &&
                move.named("Hydro Steam") &&
                !attacker.hasItem("Utility Umbrella")
        )
        {
            baseDamage = pokeRound(OF32(baseDamage * 6144) / 4096);
            if (isMegaSol) desc.attackerAbility = attacker.ability; else desc.weather = field.weather;
        }
        else if (!defender.hasItem("Utility Umbrella"))
        {
            if (
                ((field.hasWeather("Sun", "Harsh Sunshine") || isMegaSol) && move.hasType("Fire")) ||
                ((field.hasWeather("Rain", "Heavy Rain") && !isMegaSol) && move.hasType("Water"))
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
        }

        if (isCritical)
        {
            baseDamage = Math.Floor(OF32(baseDamage * 1.5));
            desc.isCritical = isCritical;
        }

        return baseDamage;
    }

    public static List<double> calculateFinalModsSMSSSV(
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

        if (attacker.hasAbility("Neuroforce") && typeEffectiveness > 1)
        {
            finalMods.Add(5120);
            desc.attackerAbility = attacker.ability;
        }
        else if (attacker.hasAbility("Sniper") && isCritical)
        {
            finalMods.Add(6144);
            desc.attackerAbility = attacker.ability;
        }
        else if (attacker.hasAbility("Tinted Lens") && typeEffectiveness < 1)
        {
            finalMods.Add(8192);
            desc.attackerAbility = attacker.ability;
        }

        if (JS.truthy(defender.isDynamaxed) && move.named("Dynamax Cannon", "Behemoth Blade", "Behemoth Bash"))
        {
            finalMods.Add(8192);
        }

        if (defender.hasAbility("Multiscale", "Shadow Shield") &&
            defender.curHP() == defender.maxHP() &&
            hitCount == 0 &&
            (!field.defenderSide.isSR && (!JS.truthy(field.defenderSide.spikes) || defender.hasType("Flying")) ||
            defender.hasItem("Heavy-Duty Boots")) && !attacker.hasAbility("Parental Bond (Child)")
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
        else if (
            (defender.hasAbility("Punk Rock") && JS.truthy(move.flags.sound)) ||
            (defender.hasAbility("Ice Scales") && move.category == "Special")
        )
        {
            finalMods.Add(2048);
            desc.defenderAbility = defender.ability;
        }

        if (defender.hasAbility("Solid Rock", "Filter", "Prism Armor") && typeEffectiveness > 1)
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
        else if (attacker.hasItem("Metronome") && move.timesUsedWithMetronome >= 1)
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
            !attacker.hasAbility("Unnerve", "As One (Glastrier)", "As One (Spectrier)"))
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
