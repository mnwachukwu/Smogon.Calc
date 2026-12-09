using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Util;

namespace Smogon.Calc.Mechanics;

public static class Util
{
    private static readonly string[] EV_ITEMS =
    [
        "Macho Brace",
        "Power Anklet",
        "Power Band",
        "Power Belt",
        "Power Bracer",
        "Power Lens",
        "Power Weight",
    ];

    public static bool isGrounded(Pokemon pokemon, Field field)
    {
        return (field.isGravity || pokemon.hasItem("Iron Ball") ||
            (!pokemon.hasType("Flying") &&
            !pokemon.hasAbility("Levitate", "Eelevate") &&
            !pokemon.hasItem("Air Balloon")));
    }

    public static double getModifiedStat(double stat, double mod, I.Generation? gen = null)
    {
        if (gen != null && (gen.num == 1 || gen.num == 2))
        {
            if (mod >= 0)
            {
                double[] pastGenBoostTable = [1, 1.5, 2, 2.5, 3, 3.5, 4];
                stat = Math.Floor(stat * pastGenBoostTable[(int)mod]);
            }
            else
            {
                double[] numerators = [100, 66, 50, 40, 33, 28, 25];
                stat = Math.Floor((stat * numerators[(int)(-mod)]) / 100);
            }
            return Math.Min(999, Math.Max(1, stat));
        }

        const int numerator = 0;
        const int denominator = 1;
        double[][] modernGenBoostTable =
        [
            [2, 8],
            [2, 7],
            [2, 6],
            [2, 5],
            [2, 4],
            [2, 3],
            [2, 2],
            [3, 2],
            [4, 2],
            [5, 2],
            [6, 2],
            [7, 2],
            [8, 2],
        ];
        stat = OF16(stat * modernGenBoostTable[(int)(6 + mod)][numerator]);
        stat = Math.Floor(stat / modernGenBoostTable[(int)(6 + mod)][denominator]);

        return stat;
    }

    public static void computeFinalStats(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Field field,
        params string[] stats
    )
    {
        (Pokemon, Side)[] sides =
            [(attacker, field.attackerSide), (defender, field.defenderSide)];
        foreach (var (pokemon, side) in sides)
        {
            foreach (var stat in stats)
            {
                if (stat == "spe")
                {
                    pokemon.stats.spe = getFinalSpeed(gen, pokemon, field, side);
                }
                else
                {
                    pokemon.stats[stat] = getModifiedStat(pokemon.rawStats[stat], pokemon.boosts[stat], gen);
                }
            }
        }
    }

    public static double getFinalSpeed(I.Generation gen, Pokemon pokemon, Field field, Side side)
    {
        var weather = JS.or(field.weather, "");
        var terrain = field.terrain;
        var speed = getModifiedStat(pokemon.rawStats.spe, pokemon.boosts.spe, gen);
        var speedMods = new List<double>();

        if (side.isTailwind) speedMods.Add(8192);
        // Pledge swamp would get applied here when implemented
        // speedMods.push(1024);

        if ((pokemon.hasAbility("Unburden") && pokemon.abilityOn == true) ||
            (pokemon.hasAbility("Chlorophyll") && weather.Contains("Sun", StringComparison.Ordinal)) ||
            (pokemon.hasAbility("Sand Rush") && weather == "Sand") ||
            (pokemon.hasAbility("Swift Swim") && weather.Contains("Rain", StringComparison.Ordinal)) ||
            (pokemon.hasAbility("Slush Rush") && JS.includes(["Hail", "Snow"], weather)) ||
            (pokemon.hasAbility("Surge Surfer") && terrain == "Electric")
        )
        {
            speedMods.Add(8192);
        }
        else if (pokemon.hasAbility("Quick Feet") && JS.truthy(pokemon.status))
        {
            speedMods.Add(6144);
        }
        else if (pokemon.hasAbility("Slow Start") && pokemon.abilityOn == true)
        {
            speedMods.Add(2048);
        }
        else if (isQPActive(pokemon, field) && getQPBoostedStat(pokemon, gen) == "spe")
        {
            speedMods.Add(6144);
        }

        if (!(pokemon.hasAbility("Unburden") && pokemon.abilityOn == true))
        {
            // Unburden active implies item no longer present
            if (pokemon.hasItem("Choice Scarf"))
            {
                speedMods.Add(6144);
            }
            else if (pokemon.hasItem(["Iron Ball", .. EV_ITEMS]))
            {
                speedMods.Add(2048);
            }
            else if (pokemon.hasItem("Quick Powder") && pokemon.named("Ditto"))
            {
                speedMods.Add(8192);
            }
        }

        speed = OF32(pokeRound((speed * chainMods(speedMods, 410, 131172)) / 4096));
        if (pokemon.hasStatus("par") && !pokemon.hasAbility("Quick Feet"))
        {
            // gen.num = 0 means it's Pokemon Champions
            speed = Math.Floor(OF32(speed * (gen.num >= 7 || gen.num == 0 ? 50 : 25)) / 100);
        }

        speed = Math.Min(gen.num <= 2 ? 999 : 10000, speed);
        return Math.Max(0, speed);
    }

    public static double getMoveEffectiveness(
        I.Generation gen,
        Move move,
        string type,
        bool? isGhostRevealed = null,
        bool? isGravity = null,
        bool? isRingTarget = null
    )
    {
        if (isGhostRevealed == true && type == "Ghost" && move.hasType("Normal", "Fighting"))
        {
            return 1;
        }
        else if (isGravity == true && type == "Flying" && move.hasType("Ground"))
        {
            return 1;
        }
        else if (move.named("Freeze-Dry") && type == "Water")
        {
            return 2;
        }
        else if (move.named("Nihil Light") && type == "Fairy")
        {
            return 1;
        }
        else
        {
            var effectiveness = gen.types.get(toID(move.type))!.effectiveness.GetValueOrDefault(type, double.NaN);
            if (effectiveness == 0 && isRingTarget == true)
            {
                effectiveness = 1;
            }
            if (move.named("Flying Press"))
            {
                // Can only do this because flying has no other interactions
                effectiveness *= gen.types.get("flying")!.effectiveness.GetValueOrDefault(type, double.NaN);
            }
            return effectiveness;
        }
    }

    public static void checkAirLock(Pokemon pokemon, Field field)
    {
        if (pokemon.hasAbility("Air Lock", "Cloud Nine"))
        {
            field.weather = null;
        }
    }

    public static void checkTeraformZero(Pokemon pokemon, Field field)
    {
        if (pokemon.hasAbility("Teraform Zero") && pokemon.abilityOn == true)
        {
            field.weather = null;
            field.terrain = null;
        }
    }

    public static void checkForecast(Pokemon pokemon, string? weather = null)
    {
        if (pokemon.hasAbility("Forecast") && pokemon.named("Castform"))
        {
            switch (weather)
            {
                case "Sun":
                case "Harsh Sunshine":
                    pokemon.types = ["Fire"];
                    break;
                case "Rain":
                case "Heavy Rain":
                    pokemon.types = ["Water"];
                    break;
                case "Hail":
                case "Snow":
                    pokemon.types = ["Ice"];
                    break;
                default:
                    pokemon.types = ["Normal"];
                    break;
            }
        }
    }

    public static void checkItem(Pokemon pokemon, bool? magicRoomActive = null)
    {
        // Pokemon with Klutz still get their speed dropped in generation 4
        if (pokemon.gen.num == 4 && pokemon.hasItem("Iron Ball")) return;
        if (
            pokemon.hasAbility("Klutz") && !EV_ITEMS.Contains(pokemon.item!) ||
            magicRoomActive == true
        )
        {
            pokemon.disabledItem = pokemon.item;
            pokemon.item = "";
        }
    }

    public static void checkRawStatChanges(
        Pokemon pokemon,
        bool? powerTrickActive = null,
        bool? wonderRoomActive = null
    )
    {
        if (powerTrickActive == true)
        {
            (pokemon.rawStats.atk, pokemon.rawStats.def) = (pokemon.rawStats.def, pokemon.rawStats.atk);
        }
        if (wonderRoomActive == true)
        {
            (pokemon.rawStats.def, pokemon.rawStats.spd) = (pokemon.rawStats.spd, pokemon.rawStats.def);
        }
        //  Power Trick acts first - the two checks could be separated into their own
        //  functions, but keeping them together ensures they apply in the correct order
    }

    public static void checkIntimidate(I.Generation gen, Pokemon source, Pokemon target)
    {
        var blocked =
            target.hasAbility("Clear Body", "White Smoke", "Hyper Cutter", "Full Metal Body") ||
            // More abilities now block Intimidate in Gen 8+ (DaWoblefet, Cloudy Mistral)
            ((gen.num >= 8 || gen.num == 0) &&
            target.hasAbility("Inner Focus", "Own Tempo", "Oblivious", "Scrappy")) ||
            target.hasItem("Clear Amulet");
        if (source.hasAbility("Intimidate") && source.abilityOn == true && !blocked)
        {
            if (target.hasAbility("Contrary", "Defiant", "Guard Dog"))
            {
                target.boosts.atk = Math.Min(6, target.boosts.atk + 1);
            }
            else if (target.hasAbility("Simple"))
            {
                target.boosts.atk = Math.Max(-6, target.boosts.atk - 2);
            }
            else
            {
                target.boosts.atk = Math.Max(-6, target.boosts.atk - 1);
            }
            if (target.hasAbility("Competitive"))
            {
                target.boosts.spa = Math.Min(6, target.boosts.spa + 2);
            }
        }
    }

    public static void checkDownload(Pokemon source, Pokemon target, bool? wonderRoomActive = null)
    {
        if (source.hasAbility("Download"))
        {
            var def = target.stats.def;
            var spd = target.stats.spd;
            // We swap the defense stats again here since Download ignores Wonder Room
            if (wonderRoomActive == true) (def, spd) = (spd, def);
            if (spd <= def)
            {
                source.boosts.spa = Math.Min(6, source.boosts.spa + 1);
            }
            else
            {
                source.boosts.atk = Math.Min(6, source.boosts.atk + 1);
            }
        }
    }

    public static void checkIntrepidSword(Pokemon source, I.Generation gen)
    {
        if (source.hasAbility("Intrepid Sword") && (gen.num == 8 || source.abilityOn == true))
        {
            source.boosts.atk = Math.Min(6, source.boosts.atk + 1);
        }
    }

    public static void checkDauntlessShield(Pokemon source, I.Generation gen)
    {
        if (source.hasAbility("Dauntless Shield") && (gen.num == 8 || source.abilityOn == true))
        {
            source.boosts.def = Math.Min(6, source.boosts.def + 1);
        }
    }

    public static void checkWindRider(Pokemon source, Side attackingSide)
    {
        if (source.hasAbility("Wind Rider") && attackingSide.isTailwind)
        {
            source.boosts.atk = Math.Min(6, source.boosts.atk + 1);
        }
    }

    public static void checkEmbody(Pokemon source, I.Generation gen)
    {
        if (gen.num < 9) return;
        switch (source.ability)
        {
            case "Embody Aspect (Cornerstone)":
                source.boosts.def = Math.Min(6, source.boosts.def + 1);
                break;
            case "Embody Aspect (Hearthflame)":
                source.boosts.atk = Math.Min(6, source.boosts.atk + 1);
                break;
            case "Embody Aspect (Teal)":
                source.boosts.spe = Math.Min(6, source.boosts.spe + 1);
                break;
            case "Embody Aspect (Wellspring)":
                source.boosts.spd = Math.Min(6, source.boosts.spd + 1);
                break;
        }
    }

    public static void checkInfiltrator(Pokemon pokemon, Side affectedSide)
    {
        if (pokemon.hasAbility("Infiltrator"))
        {
            affectedSide.isReflect = false;
            affectedSide.isLightScreen = false;
            affectedSide.isAuroraVeil = false;
        }
    }

    public static void checkSeedBoost(Pokemon pokemon, Field field)
    {
        if (!JS.truthy(pokemon.item)) return;
        if (JS.truthy(field.terrain) && pokemon.item.Contains("Seed", StringComparison.Ordinal))
        {
            var terrainSeed = JS.substring(pokemon.item, 0, pokemon.item.IndexOf(' '));
            if (field.hasTerrain(terrainSeed))
            {
                if (terrainSeed == "Grassy" || terrainSeed == "Electric")
                {
                    pokemon.boosts.def = pokemon.hasAbility("Contrary")
                        ? Math.Max(-6, pokemon.boosts.def - 1)
                        : Math.Min(6, pokemon.boosts.def + 1);
                }
                else
                {
                    pokemon.boosts.spd = pokemon.hasAbility("Contrary")
                        ? Math.Max(-6, pokemon.boosts.spd - 1)
                        : Math.Min(6, pokemon.boosts.spd + 1);
                }
                pokemon.item = "";
            }
        }
    }

    // NOTE: We only need to handle guaranteed, damage-relevant boosts here for multi-hit accuracy
    public static bool[] checkMultihitBoost(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        RawDesc desc,
        bool attackerUsedItem = false,
        bool defenderUsedItem = false
    )
    {
        // NOTE: attacker.ability must be Parental Bond for these moves to be multi-hit
        if (move.named("Gyro Ball", "Electro Ball") && defender.hasAbility("Gooey", "Tangling Hair"))
        {
            // Gyro Ball (etc) makes contact into Gooey (etc) whenever its inflicting multiple hits because
            // this can only happen if the attacker ability is Parental Bond (and thus can't be Long Reach)
            if (attacker.hasItem("White Herb") && !attackerUsedItem)
            {
                desc.attackerItem = attacker.item;
                attackerUsedItem = true;
            }
            else
            {
                attacker.boosts.spe = Math.Max(attacker.boosts.spe - 1, -6);
                attacker.stats.spe = getFinalSpeed(gen, attacker, field, field.attackerSide);
                desc.defenderAbility = defender.ability;
            }
            // BUG: Technically Sitrus/Figy Berry + Unburden can also affect the defender's speed, but
            // this goes far beyond what we care to implement (especially once Gluttony is considered) now
        }
        else if (move.named("Power-Up Punch"))
        {
            attacker.boosts.atk = Math.Min(attacker.boosts.atk + 1, 6);
            attacker.stats.atk = getModifiedStat(attacker.rawStats.atk, attacker.boosts.atk, gen);
        }

        var atkSimple = attacker.hasAbility("Simple") ? 2 : 1;
        var defSimple = defender.hasAbility("Simple") ? 2 : 1;

        if ((!defenderUsedItem) &&
            (defender.hasItem("Luminous Moss") && move.hasType("Water")) ||
            (defender.hasItem("Maranga Berry") && move.category == "Special") ||
            (defender.hasItem("Kee Berry") && move.category == "Physical"))
        {
            var defStat = defender.hasItem("Kee Berry") ? "def" : "spd";
            if (attacker.hasAbility("Unaware"))
            {
                desc.attackerAbility = attacker.ability;
            }
            else
            {
                if (defender.hasAbility("Contrary"))
                {
                    desc.defenderAbility = defender.ability;
                    if (defender.hasItem("White Herb") && !defenderUsedItem)
                    {
                        desc.defenderItem = defender.item;
                        defenderUsedItem = true;
                    }
                    else
                    {
                        defender.boosts[defStat] = Math.Max(-6, defender.boosts[defStat] - defSimple);
                    }
                }
                else
                {
                    defender.boosts[defStat] = Math.Min(6, defender.boosts[defStat] + defSimple);
                }
                if (defSimple == 2) desc.defenderAbility = defender.ability;
                defender.stats[defStat] = getModifiedStat(defender.rawStats[defStat],
                    defender.boosts[defStat],
                    gen);
                desc.defenderItem = defender.item;
                defenderUsedItem = true;
            }
        }

        if (defender.hasAbility("Seed Sower"))
        {
            field.terrain = "Grassy";
        }
        if (defender.hasAbility("Sand Spit"))
        {
            field.weather = "Sand";
        }

        if (defender.hasAbility("Stamina"))
        {
            if (attacker.hasAbility("Unaware"))
            {
                desc.attackerAbility = attacker.ability;
            }
            else
            {
                defender.boosts.def = Math.Min(defender.boosts.def + 1, 6);
                defender.stats.def = getModifiedStat(defender.rawStats.def, defender.boosts.def, gen);
                desc.defenderAbility = defender.ability;
            }
        }
        else if (defender.hasAbility("Water Compaction") && move.hasType("Water"))
        {
            if (attacker.hasAbility("Unaware"))
            {
                desc.attackerAbility = attacker.ability;
            }
            else
            {
                defender.boosts.def = Math.Min(defender.boosts.def + 2, 6);
                defender.stats.def = getModifiedStat(defender.rawStats.def, defender.boosts.def, gen);
                desc.defenderAbility = defender.ability;
            }
        }
        else if (defender.hasAbility("Weak Armor"))
        {
            if (attacker.hasAbility("Unaware"))
            {
                desc.attackerAbility = attacker.ability;
            }
            else
            {
                if (defender.hasItem("White Herb") && !defenderUsedItem && defender.boosts.def == 0)
                {
                    desc.defenderItem = defender.item;
                    defenderUsedItem = true;
                }
                else
                {
                    defender.boosts.def = Math.Max(defender.boosts.def - 1, -6);
                    defender.stats.def = getModifiedStat(defender.rawStats.def, defender.boosts.def, gen);
                }
                desc.defenderAbility = defender.ability;
            }
            defender.boosts.spe = Math.Min(defender.boosts.spe + 2, 6);
            defender.stats.spe = getFinalSpeed(gen, defender, field, field.defenderSide);
        }

        if (JS.truthy(move.dropsStats))
        {
            if (attacker.hasAbility("Unaware"))
            {
                desc.attackerAbility = attacker.ability;
            }
            else
            {
                // No move with dropsStats has fancy logic regarding category here
                var stat = move.category == "Special" ? "spa" : "atk";

                var boosts = attacker.boosts[stat];
                if (attacker.hasAbility("Contrary"))
                {
                    boosts = Math.Min(6, boosts + move.dropsStats.Value);
                    desc.attackerAbility = attacker.ability;
                }
                else
                {
                    boosts = Math.Max(-6, boosts - move.dropsStats.Value * atkSimple);
                }
                if (atkSimple == 2) desc.attackerAbility = attacker.ability;

                if (attacker.hasItem("White Herb") && attacker.boosts[stat] < 0 && !attackerUsedItem)
                {
                    boosts += move.dropsStats.Value * atkSimple;
                    desc.attackerItem = attacker.item;
                    attackerUsedItem = true;
                }

                attacker.boosts[stat] = boosts;
                attacker.stats[stat] = getModifiedStat(attacker.rawStats[stat], defender.boosts[stat], gen);
            }
        }

        // Do ability swap after all other effects
        if (defender.hasAbility("Mummy", "Wandering Spirit", "Lingering Aroma") && JS.truthy(move.flags.contact))
        {
            var oldAttackerAbility = attacker.ability;
            attacker.ability = defender.ability;
            // If attacker ability is notable, then ability swap is notable.
            if (JS.truthy(desc.attackerAbility))
            {
                desc.defenderAbility = defender.ability;
            }
            if (defender.hasAbility("Wandering Spirit"))
            {
                defender.ability = oldAttackerAbility;
            }
        }

        return [attackerUsedItem, defenderUsedItem];
    }

    public static double chainMods(List<double> mods, double lowerBound, double upperBound)
    {
        double M = 4096;
        foreach (var mod in mods)
        {
            if (mod != 4096)
            {
                M = JS.toInt32(M * mod + 2048) >> 12;
            }
        }
        return Math.Max(Math.Min(M, upperBound), lowerBound);
    }

    public static double getBaseDamage(double level, double basePower, double attack, double defense)
    {
        return Math.Floor(
            OF32(
                Math.Floor(
                    OF32(OF32(Math.Floor((2 * level) / 5 + 2) * basePower) * attack) / defense
                ) / 50 + 2
            )
        );
    }

    // Get which stat will be boosted by Quark Drive or Protosynthesis
    // In the case that `pokemon.boostedStat` is set, it will always return that stat
    // In the case that two stats have equal value, stat choices will be prioritized
    // in the following order:
    // Attack, Defense, Special Attack, Special Defense, and Speed
    //
    // @param modifiedStats
    // @returns
    public static string getQPBoostedStat(
        Pokemon pokemon,
        I.Generation? gen = null
    )
    {
        if (JS.truthy(pokemon.boostedStat) && pokemon.boostedStat != "auto")
        {
            return pokemon.boostedStat; // override.
        }
        var bestStat = "atk";
        foreach (var stat in new[] { "def", "spa", "spd", "spe" })
        {
            if (
                // proto/quark ignore boosts when considering their boost
                getModifiedStat(pokemon.rawStats[stat], pokemon.boosts[stat], gen) >
                getModifiedStat(pokemon.rawStats[bestStat], pokemon.boosts[bestStat], gen)
            )
            {
                bestStat = stat;
            }
        }
        return bestStat;
    }

    public static bool isQPActive(
        Pokemon pokemon,
        Field field
    )
    {
        if (!JS.truthy(pokemon.boostedStat))
        {
            return false;
        }

        var weather = JS.or(field.weather, "");
        var terrain = field.terrain;

        return (
            (pokemon.hasAbility("Protosynthesis") &&
            (weather.Contains("Sun", StringComparison.Ordinal) || pokemon.hasItem("Booster Energy"))) ||
            (pokemon.hasAbility("Quark Drive") &&
            (terrain == "Electric" || pokemon.hasItem("Booster Energy"))) ||
            (pokemon.boostedStat != "auto")
        );
    }

    public static double getFinalDamage(
        double baseAmount,
        double i,
        double effectiveness,
        bool isBurned,
        double stabMod,
        double finalMod,
        bool? protect = null
    )
    {
        var damageAmount = Math.Floor(OF32(baseAmount * (85 + i)) / 100);
        // If the stabMod would not accomplish anything we avoid applying it because it could cause
        // us to calculate damage overflow incorrectly (DaWoblefet)
        if (stabMod != 4096) damageAmount = OF32(damageAmount * stabMod) / 4096;
        damageAmount = Math.Floor(OF32(pokeRound(damageAmount) * effectiveness));

        if (isBurned) damageAmount = Math.Floor(damageAmount / 2);
        if (protect == true) damageAmount = pokeRound(OF32(damageAmount * 1024) / 4096);
        return OF16(pokeRound(Math.Max(1, OF32(damageAmount * finalMod) / 4096)));
    }

    // Determines which move category Shell Side Arm should behave as.
    //
    // A simplified formula can be used here compared to what the research
    // suggests as we do not want to implement the random tiebreak element of
    // move - instead we simply default to 'Special' and allow the user to override
    // this by manually adjusting the move's category.
    //
    // See also:
    // {@link https://github.com/smogon/pokemon-showdown/commit/65d2bb5d}
    //
    // @param source Attacking pokemon (after stat modifications)
    // @param target Target pokemon (after stat modifications)
    // @returns 'Physical' | 'Special'
    public static string getShellSideArmCategory(
        Pokemon source,
        Pokemon target,
        bool? wonderRoomActive = null
    )
    {
        var physicalDamage = source.stats.atk / target.stats.def;
        var specialDamage = source.stats.spa / target.stats.spd;
        if (wonderRoomActive == true)
        {
            physicalDamage = source.stats.atk / target.stats.spd;
            specialDamage = source.stats.spa / target.stats.def;
        }
        return physicalDamage > specialDamage ? "Physical" : "Special";
    }

    public static double getWeight(Pokemon pokemon, RawDesc desc, string role)
    {
        var weightHG = pokemon.weightkg * 10;
        var abilityFactor = pokemon.hasAbility("Heavy Metal") ? 2
            : pokemon.hasAbility("Light Metal") ? 0.5
            : 1;
        if (abilityFactor != 1)
        {
            weightHG = Math.Max(Math.Truncate(weightHG * abilityFactor), 1);
            if (role == "defender") desc.defenderAbility = pokemon.ability;
            else desc.attackerAbility = pokemon.ability;
        }

        if (pokemon.hasItem("Float Stone"))
        {
            weightHG = Math.Max(Math.Truncate(weightHG * 0.5), 1);
            if (role == "defender") desc.defenderItem = pokemon.item;
            else desc.attackerItem = pokemon.item;
        }

        // convert back to kg
        return weightHG / 10;
    }

    public static double getStabMod(Pokemon pokemon, Move move, RawDesc desc)
    {
        double stabMod = 4096;
        if (pokemon.hasOriginalType(move.type))
        {
            stabMod += 2048;
        }
        else if (pokemon.hasAbility("Protean", "Libero") && !JS.truthy(pokemon.teraType))
        {
            stabMod += 2048;
            desc.attackerAbility = pokemon.ability;
        }
        var teraType = pokemon.teraType;
        if (teraType == move.type && teraType != "Stellar")
        {
            stabMod += 2048;
            desc.attackerTera = teraType;
        }
        if (pokemon.hasAbility("Adaptability") && pokemon.hasType(move.type))
        {
            stabMod += JS.truthy(teraType) && pokemon.hasOriginalType(teraType) ? 1024 : 2048;
            desc.attackerAbility = pokemon.ability;
        }
        return stabMod;
    }

    public static double getStellarStabMod(Pokemon pokemon, Move move, double stabMod = 1, double turns = 0)
    {
        var isStellarBoosted =
            pokemon.teraType == "Stellar" &&
            ((move.isStellarFirstUse && turns == 0) || pokemon.named("Terapagos-Stellar"));
        if (isStellarBoosted)
        {
            if (pokemon.hasOriginalType(move.type))
            {
                stabMod += 2048;
            }
            else
            {
                stabMod = 4915;
            }
        }
        return stabMod;
    }

    public static double countBoosts(I.Generation gen, I.StatsTable boosts)
    {
        double sum = 0;

        string[] STATS = gen.num == 1
            ? ["atk", "def", "spa", "spe"]
            : ["atk", "def", "spa", "spd", "spe"];

        foreach (var stat in STATS)
        {
            // Only positive boosts are counted
            var boost = boosts[stat];
            if (JS.truthy(boost) && boost > 0) sum += boost;
        }
        return sum;
    }

    public static string getStatDescriptionText(
        I.Generation gen,
        Pokemon pokemon,
        string stat,
        bool? powerTrickActive = null,
        bool? wonderRoomActive = null
    )
    {
        var initialStat = stat;
        if (wonderRoomActive == true)
        {
            if (stat == "def") { stat = "spd"; } else if (stat == "spd") { stat = "def"; }
        }
        if (powerTrickActive == true)
        {
            if (stat == "atk") { stat = "def"; } else if (stat == "def") { stat = "atk"; }
        }
        //  decoding what checkRawStatChanges does
        var nature = gen.natures.get(toID(pokemon.nature))!;
        var desc = JS.str(pokemon.evs[stat]) +
            (stat == "hp" || nature.plus == nature.minus ? ""
            : nature.plus == stat ? "+"
            : nature.minus == stat ? "-"
            : "") + " " +
            Stats.displayStat(initialStat);
        if (stat != initialStat)
        {
            desc = desc + " (" + Stats.displayStat(stat) + ")";
        }
        var iv = pokemon.ivs[stat];
        if (iv != 31) desc += $" {JS.str(iv)} IVs";
        return desc;
    }

    public static double handleFixedDamageMoves(Pokemon attacker, Move move)
    {
        if (move.named("Seismic Toss", "Night Shade"))
        {
            return attacker.level;
        }
        else if (move.named("Dragon Rage"))
        {
            return 40;
        }
        else if (move.named("Sonic Boom"))
        {
            return 20;
        }
        return 0;
    }

    // Game Freak rounds DOWN on .5
    public static double pokeRound(double num)
    {
        return num % 1 > 0.5 ? Math.Ceiling(num) : Math.Floor(num);
    }

    // 16-bit Overflow
    public static double OF16(double n)
    {
        return n > 65535 ? n % 65536 : n;
    }

    // 32-bit Overflow
    public static double OF32(double n)
    {
        return n > 4294967295 ? n % 4294967296 : n;
    }
}
