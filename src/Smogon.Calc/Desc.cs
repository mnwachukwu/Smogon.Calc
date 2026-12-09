using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Result;
using static Smogon.Calc.Util;
// NOTE: This needs to come last to simplify bundling
using static Smogon.Calc.Mechanics.Util;

namespace Smogon.Calc;

public sealed class RawDesc
{
    public string? HPEVs { get; set; }
    public double? attackBoost { get; set; }
    public string? attackEVs { get; set; }
    public string? attackerAbility { get; set; }
    public string? attackerItem { get; set; }
    public required string attackerName { get; set; }
    public string? attackerTera { get; set; }
    public string? defenderAbility { get; set; }
    public string? defenderItem { get; set; }
    public required string defenderName { get; set; }
    public string? defenderTera { get; set; }
    public double? defenseBoost { get; set; }
    public string? defenseEVs { get; set; }
    public double? hits { get; set; }
    public double? alliesFainted { get; set; }
    public bool? isStellarFirstUse { get; set; }
    public bool? isBeadsOfRuin { get; set; }
    public bool? isSwordOfRuin { get; set; }
    public bool? isTabletsOfRuin { get; set; }
    public bool? isVesselOfRuin { get; set; }
    public bool? isAuroraVeil { get; set; }
    public bool? isFlowerGiftAttacker { get; set; }
    public bool? isFlowerGiftDefender { get; set; }
    public bool? isPowerTrickAttacker { get; set; }
    public bool? isPowerTrickDefender { get; set; }
    public bool? isSteelySpiritAttacker { get; set; }
    public bool? isFriendGuard { get; set; }
    public bool? isHelpingHand { get; set; }
    public bool? isCritical { get; set; }
    public bool? isLightScreen { get; set; }
    public bool? isBurned { get; set; }
    public bool? isProtected { get; set; }
    public bool? isReflect { get; set; }
    public bool? isBattery { get; set; }
    public bool? isPowerSpot { get; set; }
    public bool? isCharge { get; set; }
    public bool? isWonderRoom { get; set; }
    public string? isSwitching { get; set; }
    public double? moveBP { get; set; }
    public required string moveName { get; set; }
    public string? moveTurns { get; set; }
    public string? moveType { get; set; }
    public string? rivalry { get; set; }
    public string? terrain { get; set; }
    public string? weather { get; set; }
    public BoolOrGmax? isDefenderDynamaxed { get; set; }
}

public static class Desc
{
    public static string display(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        Damage damage,
        RawDesc rawDesc,
        string notation = "%",
        bool err = true
    )
    {
        var (min, max) = damageRange(damage);

        var minDisplay = toDisplay(notation, min, defender.maxHP());
        var maxDisplay = toDisplay(notation, max, defender.maxHP());

        var desc = buildDescription(rawDesc, attacker, defender);
        var damageText = $"{JS.str(min)}-{JS.str(max)} ({JS.str(minDisplay)} - {JS.str(maxDisplay)}{notation})";

        if (move.category == "Status" && !move.named("Nature Power")) return $"{desc}: {damageText}";
        var koChanceText = getKOChance(gen, attacker, defender, move, field, damage, err).text;
        return JS.truthy(koChanceText) ? $"{desc}: {damageText} -- {koChanceText}" : $"{desc}: {damageText}";
    }

    public static string displayMove(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Damage damage,
        string notation = "%"
    )
    {
        var (min, max) = damageRange(damage);

        var minDisplay = toDisplay(notation, min, defender.maxHP());
        var maxDisplay = toDisplay(notation, max, defender.maxHP());

        var recoveryText = getRecovery(gen, attacker, defender, move, damage, notation).text;
        var recoilText = getRecoil(gen, attacker, defender, move, damage, notation).text;

        return $"{JS.str(minDisplay)} - {JS.str(maxDisplay)}{notation}" +
            (JS.truthy(recoveryText) ? $" ({recoveryText})" : recoveryText) +
            (JS.truthy(recoilText) ? $" ({recoilText})" : recoilText);
    }

    public static (double[] recovery, string text) getRecovery(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Damage damage,
        string notation = "%"
    )
    {
        var (minDamage, maxDamage) = damageRange(damage);
        double[] minD;
        double[] maxD;
        if (JS.truthy(move.timesUsed) && move.timesUsed > 1)
        {
            (minD, maxD) = multiDamageRange(damage).matrix;
        }
        else
        {
            minD = [minDamage];
            maxD = [maxDamage];
        }

        var recovery = new double[] { 0, 0 };
        var text = "";

        var ignoresShellBell =
            gen.num == 3 && move.named("Doom Desire", "Future Sight");
        if (attacker.hasItem("Shell Bell") && !ignoresShellBell)
        {
            for (var i = 0; i < minD.Length; i++)
            {
                recovery[0] += minD[i] > 0 ? Math.Max(JS.round(minD[i] / 8), 1) : 0;
                recovery[1] += maxD[i] > 0 ? Math.Max(JS.round(maxD[i] / 8), 1) : 0;
            }
            // This is incorrect if the opponent heals during your damage
            // Ex: Sitrus Berry procs in the middle of multi-hit move
            var maxHealing = JS.round(defender.curHP() / 8);
            recovery[0] = Math.Min(recovery[0], maxHealing);
            recovery[1] = Math.Min(recovery[1], maxHealing);
        }

        if (move.named("G-Max Finale"))
        {
            recovery[0] += JS.round(attacker.maxHP() / 6);
            recovery[1] += JS.round(attacker.maxHP() / 6);
        }

        if (move.named("Pain Split"))
        {
            var average = Math.Floor((attacker.curHP() + defender.curHP()) / 2);
            recovery[0] = recovery[1] = average - attacker.curHP();
        }

        if (move.drain != null)
        {
            // Parental Bond counts as multiple heals for drain moves, but not for Shell Bell
            // Currently no drain moves are multihit, however this covers for it.
            if (attacker.hasAbility("Parental Bond") || move.hits > 1)
            {
                (minD, maxD) = multiDamageRange(damage).matrix;
            }
            var percentHealed = move.drain[0] / move.drain[1];
            var attackerHasBigRoot = attacker.hasItem("Big Root");
            var maxDrain = JS.round(defender.curHP() * percentHealed);
            if (attackerHasBigRoot) maxDrain = Math.Truncate(maxDrain * 5324 / 4096);
            for (var i = 0; i < minD.Length; i++)
            {
                var range = new[] { minD[i], maxD[i] };
                for (var j = 0; j < recovery.Length; j++)
                {
                    var drained = Math.Max(JS.round(range[j] * percentHealed), 1);
                    if (attackerHasBigRoot) drained = Math.Truncate(drained * 5324 / 4096);
                    recovery[j] += Math.Min(drained, maxDrain);
                }
            }
        }

        if (recovery[1] == 0) return (recovery, text);

        var minHealthRecovered = toDisplay(notation, recovery[0], attacker.maxHP());
        var maxHealthRecovered = toDisplay(notation, recovery[1], attacker.maxHP());
        var change = recovery[0] > 0 ? "recovered" : "lost";
        text = $"{JS.str(minHealthRecovered)} - {JS.str(maxHealthRecovered)}{notation} {change}";

        return (recovery, text);
    }

    // TODO: return recoil damage as exact HP
    public static (Damage recoil, string text) getRecoil(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Damage damage,
        string notation = "%"
    )
    {
        var (min, max) = damageRange(damage);

        Damage recoil = new double[] { 0, 0 };
        var text = "";

        var damageOverflow = min > defender.curHP() || max > defender.curHP();
        if (move.recoil != null)
        {
            var mod = (move.recoil[0] / move.recoil[1]) * 100;
            double minRecoilDamage, maxRecoilDamage;
            if (damageOverflow)
            {
                minRecoilDamage =
                    toDisplay(notation, defender.curHP() * mod, attacker.maxHP(), 100);
                maxRecoilDamage =
                    toDisplay(notation, defender.curHP() * mod, attacker.maxHP(), 100);
            }
            else
            {
                minRecoilDamage = toDisplay(
                    notation, Math.Min(min, defender.curHP()) * mod, attacker.maxHP(), 100
                );
                maxRecoilDamage = toDisplay(
                    notation, Math.Min(max, defender.curHP()) * mod, attacker.maxHP(), 100
                );
            }
            if (!attacker.hasAbility("Rock Head"))
            {
                recoil = new double[] { minRecoilDamage, maxRecoilDamage };
                text = $"{JS.str(minRecoilDamage)} - {JS.str(maxRecoilDamage)}{notation} recoil damage";
            }
        }
        else if (move.hasCrashDamage)
        {
            var genMultiplier = gen.num == 2 ? 12.5 : gen.num == 0 || gen.num >= 3 ? 50 : 1;

            double minRecoilDamage, maxRecoilDamage;
            if (damageOverflow && gen.num != 2)
            {
                minRecoilDamage =
                    toDisplay(notation, defender.curHP() * genMultiplier, attacker.maxHP(), 100);
                maxRecoilDamage =
                    toDisplay(notation, defender.curHP() * genMultiplier, attacker.maxHP(), 100);
            }
            else
            {
                minRecoilDamage = toDisplay(
                    notation, Math.Min(min, defender.maxHP()) * genMultiplier, attacker.maxHP(), 100
                );
                maxRecoilDamage = toDisplay(
                    notation, Math.Min(max, defender.maxHP()) * genMultiplier, attacker.maxHP(), 100
                );
            }

            recoil = new double[] { minRecoilDamage, maxRecoilDamage };
            switch (gen.num)
            {
                case 1:
                    recoil = toDisplay(notation, 1, attacker.maxHP());
                    text = "1hp damage on miss";
                    break;
                case 2:
                case 3:
                case 4:
                    if (defender.hasType("Ghost"))
                    {
                        if (gen.num == 4)
                        {
                            var gen4CrashDamage = Math.Floor(((defender.maxHP() * 0.5) / attacker.maxHP()) * 100);
                            recoil = notation == "%" ? gen4CrashDamage : Math.Floor((gen4CrashDamage / 100) * 48);
                            text = $"{JS.str(gen4CrashDamage)}% crash damage";
                        }
                        else
                        {
                            recoil = 0;
                            text = "no crash damage on Ghost types";
                        }
                    }
                    else
                    {
                        text = $"{JS.str(minRecoilDamage)} - {JS.str(maxRecoilDamage)}{notation} crash damage on miss";
                    }
                    break;
                default:
                    recoil = notation == "%" ? 24 : 50;
                    text = "50% crash damage";
                    break;
            }
        }
        else if (move.struggleRecoil)
        {
            recoil = notation == "%" ? 12 : 25;
            text = "25% struggle damage";
            // Struggle recoil is actually rounded down in Gen 4 per DaWoblefet's research, but until we
            // return recoil damage as exact HP the best we can do is add some more text to this effect
            if (gen.num == 4) text += " (rounded down)";
        }
        else if (move.mindBlownRecoil)
        {
            recoil = notation == "%" ? 24 : 50;
            text = "50% recoil damage";
        }

        return (recoil, text);
    }

    public static (double? chance, double n, string text) getKOChance(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        Damage damageObj,
        bool err = true
    )
    {
        var (damage, approximate) = combine(damageObj);
        if (double.IsNaN(damage[0]))
        {
            error(err, "damage[0] must be a number.");
            return (0, 0, "");
        }
        if (damage[damage.Length - 1] == 0)
        {
            error(err, "damage[damage.length - 1] === 0.");
            return (0, 0, "");
        }

        // Code doesn't really work if these aren't set.
        if (move.timesUsed == null) move.timesUsed = 1;
        if (move.timesUsedWithMetronome == null) move.timesUsedWithMetronome = 1;

        if (damage[0] >= defender.maxHP() && move.timesUsed == 1 && move.timesUsedWithMetronome == 1)
        {
            return (1, 1, "guaranteed OHKO");
        }

        var hazards = getHazards(gen, defender, field.defenderSide);
        var eot = getEndOfTurn(gen, attacker, defender, move, field);
        var toxicCounter =
            defender.hasStatus("tox") && !defender.hasAbility("Magic Guard", "Poison Heal")
                ? defender.toxicCounter : 0;

        // multi-hit moves have too many possibilities for brute-forcing to work, so reduce it
        // to an approximate distribution if greater than 3 hits
        var qualifier = approximate ? "approx. " : "";

        var hazardsText = hazards.texts.Length > 0
            ? " after " + serializeText(hazards.texts)
            : "";
        var afterText =
            hazards.texts.Length > 0 || eot.texts.Length > 0
                ? " after " + serializeText([.. hazards.texts, .. eot.texts])
                : "";
        var afterTextNoHazards = eot.texts.Length > 0 ? " after " + serializeText(eot.texts) : "";

        double roundChance(double chance)
        {
            // prevent displaying misleading 100% or 0% chances
            return Math.Max(Math.Min(JS.round(chance * 1000), 999), 1) / 10;
        }

        (double? chance, double n, string text) KOChance(
            double? chanceWithoutEot,
            double? chanceWithEot,
            double n,
            bool multipleTurns = false
        )
        {
            // chanceWithoutEot and chanceWithEot are calculated separately for OHKOs
            // because the difference between KOing at start of turn is very important in some cases
            // for 2HKOs and onward, only chanceWithEot is calculated,
            // so chanceWithoutEot will be set to 0 for the purposes of this function
            // all this really does is skip straight to that last else if block
            // using the number of hits we can determine the type of KO we are checking for
            // chance is the value that is returned by this function,
            // and is the higher of the two chance parameters
            var KOTurnText = n == 1 ? "OHKO"
                : (multipleTurns ? $"KO in {JS.str(n)} turns" : $"{JS.str(n)}HKO");
            var text = qualifier;
            double? chance = null;
            if (chanceWithoutEot == null || chanceWithEot == null)
            {
                text += $"possible {KOTurnText}";
                // not a KO
            }
            else if (chanceWithoutEot + chanceWithEot == 0)
            {
                chance = 0;
                text += "not a KO";
                // if the move OHKOing is guaranteed even without end of turn damage
            }
            else if (chanceWithoutEot == 1)
            {
                chance = chanceWithoutEot;
                text = "guaranteed ";
                text += $"OHKO{hazardsText}";
            }
            else if (chanceWithoutEot > 0)
            {
                chance = chanceWithEot;
                // if the move OHKOing is possible, but eot damage guarantees the OHKO
                // I have it so that the text specifies the chance of the OHKO without eot damage,
                // because it might matter in some scenarios
                // eg. if your opponent has a move that can OHKO you but you're faster,
                // it might be important to get the OKKO before they can move
                if (chanceWithEot == 1)
                {
                    text += $"{JS.str(roundChance(chanceWithoutEot.Value))}% chance to {KOTurnText}{hazardsText} " +
                        $"(guaranteed {KOTurnText}{afterTextNoHazards})";
                    // if the move OHKOing is possible, and eot damage increases the odds of the KO
                }
                else if (chanceWithEot > chanceWithoutEot)
                {
                    text += $"{JS.str(roundChance(chanceWithoutEot.Value))}% chance to {KOTurnText}{hazardsText} " +
                        $"({qualifier}{JS.str(roundChance(chanceWithEot.Value))}% chance to " +
                        $"{KOTurnText}{afterTextNoHazards})";
                    // if the move KOing is possible, and eot damage does not increase the odds of the KO
                }
                else if (chanceWithoutEot > 0)
                {
                    text += $"{JS.str(roundChance(chanceWithoutEot.Value))}% chance to {KOTurnText}{hazardsText}";
                }
            }
            else if (chanceWithoutEot == 0)
            {
                chance = chanceWithEot;
                // if the move KOing is not possible, but eot damage guarantees the OHKO
                if (chanceWithEot == 1)
                {
                    text = "guaranteed ";
                    text += $"{KOTurnText}{afterText}";
                    // if the move KOing is not possible, but eot damage might KO
                }
                else if (chanceWithEot > 0)
                {
                    text += $"{JS.str(roundChance(chanceWithEot.Value))}% chance to {KOTurnText}{afterText}";
                }
            }
            return (chance, n, text);
        }

        if ((move.timesUsed == 1 && move.timesUsedWithMetronome == 1) || move.isZ)
        {
            var chance = computeKOChance(
                damage, defender.curHP() - hazards.damage, 0, 1, 1, defender.maxHP(), 0
            );
            var chanceWithEot = computeKOChance(
                damage, defender.curHP() - hazards.damage, eot.damage, 1, 1, defender.maxHP(), toxicCounter
            );

            // checks if either chance is greater than 0
            if (chance + chanceWithEot > 0) return KOChance(chance, chanceWithEot, 1);

            for (var i = 2; i <= 4; i++)
            {
                var chanceInner = computeKOChance(
                    damage, defender.curHP() - hazards.damage, eot.damage, i, 1, defender.maxHP(), toxicCounter
                );
                if (chanceInner > 0) return KOChance(0, chanceInner, i);
            }

            for (var i = 5; i <= 9; i++)
            {
                if (
                    predictTotal(damage[0], eot.damage, i, 1, toxicCounter, defender.maxHP()) >=
                    defender.curHP() - hazards.damage
                )
                {
                    return KOChance(0, 1, i);
                }
                else if (
                    predictTotal(damage[damage.Length - 1], eot.damage, i, 1, toxicCounter, defender.maxHP()) >=
                    defender.curHP() - hazards.damage
                )
                {
                    // possible but no concrete chance
                    return KOChance(null, null, i);
                }
            }
        }
        else
        {
            var chance = computeKOChance(
                damage, defender.maxHP() - hazards.damage,
                eot.damage,
                JS.or(move.hits, 1),
                JS.or(move.timesUsed, 1),
                defender.maxHP(),
                toxicCounter
            );
            if (chance > 0) return KOChance(0, chance, move.timesUsed.Value, chance == 1);

            if (predictTotal(
                damage[0],
                eot.damage,
                1,
                move.timesUsed.Value,
                toxicCounter,
                defender.maxHP()
            ) >=
                defender.curHP() - hazards.damage
            )
            {
                return KOChance(0, 1, move.timesUsed.Value, true);
            }
            else if (
                predictTotal(
                    damage[damage.Length - 1],
                    eot.damage,
                    1,
                    move.timesUsed.Value,
                    toxicCounter,
                    defender.maxHP()
                ) >=
                defender.curHP() - hazards.damage
            )
            {
                // possible but no real idea
                return KOChance(null, null, move.timesUsed.Value, true);
            }
            return KOChance(0, 0, move.timesUsed.Value);
        }

        return (0, 0, "");
    }

    private static (double[], bool) combine(Damage damage)
    {
        // Fixed Damage
        if (damage.isNumber) return (new double[] { damage.number }, false);

        // Standard Damage (16 or 39 rolls)
        if (damage.length >= 16 && damage.isArray)
        {
            return (damage.array, false);
        }
        // Fixed Multi-hit Damage (currently only parental bond)
        if (damage.isArray && damage.length >= 2)
        {
            return (new double[] { damage.array[0] + damage.array[1] }, false);
        }
        // Multi-hit Damage

        // Reduce Distribution to be at most 256 elements, maintains min and max
        double[] reduce(double[] dist, double scaleValue)
        {
            // should always be 16^2 or 39^2
            var new_length = dist.Length / scaleValue;
            var reduced = new double[(int)new_length];
            reduced[0] = dist[0];
            reduced[(int)(new_length - 1)] = dist[dist.Length - 1];
            for (var i = 1; i < new_length - 1; i++)
            {
                reduced[i] = dist[(int)JS.round(i * scaleValue + scaleValue / 2)];
            }
            return reduced;
        }

        double[] combineTwo(double[] dist1, double[] dist2)
        {
            var combined = dist1.SelectMany(val1 => dist2.Select(val2 => val1 + val2)).ToArray();
            Array.Sort(combined);
            return combined;
        }

        // Combine n distributions to return an approximation of sum
        // Perfectly accurate for <= 3 hits, within 1% otherwise (Max 0.5% off for 7 hits)
        (double[], bool) combineDistributions(double[][] dists)
        {
            var combined = new double[] { 0 };
            var numRolls = dists[0].Length;
            // Usually returns numRolls^2 values, but allow for perfect accuracy for exactly 3 hits
            var numAccuracy = (numRolls == 16 && dists.Length == 3) ? 3 : 2;
            var approximate = false;
            for (var i = 0; i < dists.Length; i++)
            {
                var distribution = dists[i];
                combined = combineTwo(combined, distribution);
                if (i >= numAccuracy)
                {
                    combined = reduce(combined, distribution.Length);
                    approximate = true;
                }
            }
            return (combined, approximate);
        }

        var d = damage.matrix;
        return combineDistributions(d);
    }

    private static readonly string[] TRAPPING = [
        "Bind", "Clamp", "Fire Spin", "Infestation", "Magma Storm", "Sand Tomb",
        "Thunder Cage", "Whirlpool", "Wrap", "G-Max Sandblast", "G-Max Centiferno",
    ];

    private static (double damage, string[] texts) getHazards(I.Generation gen, Pokemon defender, Side defenderSide)
    {
        double damage = 0;
        var texts = new List<string>();

        if (defender.hasItem("Heavy-Duty Boots"))
        {
            return (damage, texts.ToArray());
        }
        if (defenderSide.isSR && !defender.hasAbility("Magic Guard", "Mountaineer"))
        {
            var rockType = gen.types.get("rock")!;
            var effectiveness =
                JS.truthy(defender.teraType) && defender.teraType != "Stellar"
                    ? rockType.effectiveness.GetValueOrDefault(defender.teraType, double.NaN)
                    : rockType.effectiveness.GetValueOrDefault(defender.types[0], double.NaN) *
                      (JS.truthy(JS.at(defender.types, 1)) ? rockType.effectiveness.GetValueOrDefault(JS.at(defender.types, 1)!, double.NaN) : 1);
            damage += Math.Max(Math.Floor((effectiveness * defender.maxHP()) / 8), 1);
            texts.Add("Stealth Rock");
        }
        if (defenderSide.steelsurge && !defender.hasAbility("Magic Guard", "Mountaineer"))
        {
            var steelType = gen.types.get("steel")!;
            var effectiveness =
                JS.truthy(defender.teraType) && defender.teraType != "Stellar"
                    ? steelType.effectiveness.GetValueOrDefault(defender.teraType, double.NaN)
                    : steelType.effectiveness.GetValueOrDefault(defender.types[0], double.NaN) *
                      (JS.truthy(JS.at(defender.types, 1)) ? steelType.effectiveness.GetValueOrDefault(JS.at(defender.types, 1)!, double.NaN) : 1);
            damage += Math.Max(Math.Floor((effectiveness * defender.maxHP()) / 8), 1);
            texts.Add("Steelsurge");
        }

        if (!defender.hasType("Flying") &&
            !defender.hasAbility("Magic Guard", "Levitate", "Eelevate") &&
            !defender.hasItem("Air Balloon")
        )
        {
            if (defenderSide.spikes == 1)
            {
                damage += Math.Floor(defender.maxHP() / 8);
                if (gen.num == 2)
                {
                    texts.Add("Spikes");
                }
                else
                {
                    texts.Add("1 layer of Spikes");
                }
            }
            else if (defenderSide.spikes == 2)
            {
                damage += Math.Floor(defender.maxHP() / 6);
                texts.Add("2 layers of Spikes");
            }
            else if (defenderSide.spikes == 3)
            {
                damage += Math.Floor(defender.maxHP() / 4);
                texts.Add("3 layers of Spikes");
            }
        }

        if (double.IsNaN(damage))
        {
            damage = 0;
        }

        return (damage, texts.ToArray());
    }

    private static (double damage, string[] texts) getEndOfTurn(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field
    )
    {
        double damage = 0;
        var texts = new List<string>();

        var loseItem = move.named("Knock Off") && !defender.hasAbility("Sticky Hold");
        // psychic noise should suppress all recovery effects
        var healBlock = move.named("Psychic Noise") &&
            !(
                // suppression conditions
                attacker.hasAbility("Sheer Force") ||
                defender.hasItem("Covert Cloak") ||
                defender.hasAbility("Shield Dust", "Aroma Veil")
            );

        if (field.hasWeather("Sun", "Harsh Sunshine"))
        {
            if (defender.hasAbility("Dry Skin", "Solar Power"))
            {
                damage -= Math.Floor(defender.maxHP() / 8);
                texts.Add(defender.ability + " damage");
            }
        }
        else if (field.hasWeather("Rain", "Heavy Rain") && !healBlock)
        {
            if (defender.hasAbility("Dry Skin"))
            {
                damage += Math.Floor(defender.maxHP() / 8);
                texts.Add("Dry Skin recovery");
            }
            else if (defender.hasAbility("Rain Dish"))
            {
                damage += Math.Floor(defender.maxHP() / 16);
                texts.Add("Rain Dish recovery");
            }
        }
        else if (field.hasWeather("Sand"))
        {
            if (
                !defender.hasType("Rock", "Ground", "Steel") &&
                !defender.hasAbility("Magic Guard", "Overcoat", "Sand Force", "Sand Rush", "Sand Veil") &&
                !defender.hasItem("Safety Goggles")
            )
            {
                damage -= Math.Floor(defender.maxHP() / (gen.num == 2 ? 8 : 16));
                texts.Add("sandstorm damage");
            }
        }
        else if (field.hasWeather("Hail", "Snow"))
        {
            if (defender.hasAbility("Ice Body") && !healBlock)
            {
                damage += Math.Floor(defender.maxHP() / 16);
                texts.Add("Ice Body recovery");
            }
            else if (
                !defender.hasType("Ice") &&
                !defender.hasAbility("Magic Guard", "Overcoat", "Snow Cloak") &&
                !defender.hasItem("Safety Goggles") &&
                field.hasWeather("Hail")
            )
            {
                damage -= Math.Floor(defender.maxHP() / 16);
                texts.Add("hail damage");
            }
        }

        if (defender.hasItem("Leftovers") && !loseItem && !healBlock)
        {
            damage += Math.Floor(defender.maxHP() / 16);
            texts.Add("Leftovers recovery");
        }
        else if (defender.hasItem("Black Sludge") && !loseItem)
        {
            if (defender.hasType("Poison"))
            {
                if (!healBlock)
                {
                    damage += Math.Floor(defender.maxHP() / 16);
                    texts.Add("Black Sludge recovery");
                }
            }
            else if (!defender.hasAbility("Magic Guard", "Klutz"))
            {
                damage -= Math.Floor(defender.maxHP() / 8);
                texts.Add("Black Sludge damage");
            }
        }
        else if (defender.hasItem("Sticky Barb") && !loseItem &&
            !defender.hasAbility("Magic Guard", "Klutz"))
        {
            damage -= Math.Floor(defender.maxHP() / 8);
            texts.Add("Sticky Barb damage");
        }

        if (field.defenderSide.isSeeded)
        {
            if (!defender.hasAbility("Magic Guard"))
            {
                // 1/16 in gen 1, 1/8 in gen 2 onwards
                damage -= Math.Floor(defender.maxHP() / (gen.num == 0 || gen.num >= 2 ? 8 : 16));
                texts.Add("Leech Seed damage");
            }
        }

        if (field.defenderSide.isNightmared)
        {
            if (!defender.hasAbility("Magic Guard"))
            {
                damage -= Math.Floor(defender.maxHP() / 4);
                texts.Add("Nightmare damage");
            }
        }

        if (field.attackerSide.isSeeded && !attacker.hasAbility("Magic Guard"))
        {
            var recovery = Math.Floor(attacker.maxHP() / (gen.num == 0 || gen.num >= 2 ? 8 : 16));
            if (defender.hasItem("Big Root")) recovery = Math.Truncate(recovery * 5324 / 4096);
            if (attacker.hasAbility("Liquid Ooze"))
            {
                damage -= recovery;
                texts.Add("Liquid Ooze damage");
            }
            else if (!healBlock)
            {
                damage += recovery;
                texts.Add("Leech Seed recovery");
            }
        }

        if (field.hasTerrain("Grassy"))
        {
            if (isGrounded(defender, field) && !healBlock)
            {
                damage += Math.Floor(defender.maxHP() / 16);
                texts.Add("Grassy Terrain recovery");
            }
        }

        if (defender.hasStatus("psn"))
        {
            if (defender.hasAbility("Poison Heal"))
            {
                if (!healBlock)
                {
                    damage += Math.Floor(defender.maxHP() / 8);
                    texts.Add("Poison Heal");
                }
            }
            else if (!defender.hasAbility("Magic Guard"))
            {
                damage -= Math.Floor(defender.maxHP() / (gen.num == 1 ? 16 : 8));
                texts.Add("poison damage");
            }
        }
        else if (defender.hasStatus("tox"))
        {
            if (defender.hasAbility("Poison Heal"))
            {
                if (!healBlock)
                {
                    damage += Math.Floor(defender.maxHP() / 8);
                    texts.Add("Poison Heal");
                }
            }
            else if (!defender.hasAbility("Magic Guard"))
            {
                texts.Add("toxic damage");
            }
        }
        else if (defender.hasStatus("brn"))
        {
            if (defender.hasAbility("Heatproof"))
            {
                damage -= Math.Floor(defender.maxHP() / (gen.num == 0 || gen.num > 6 ? 32 : 16));
                texts.Add("reduced burn damage");
            }
            else if (!defender.hasAbility("Magic Guard"))
            {
                damage -= Math.Floor(defender.maxHP() / (gen.num < 2 || gen.num > 6 ? 16 : 8));
                texts.Add("burn damage");
            }
        }
        else if (
            (defender.hasStatus("slp") || defender.hasAbility("Comatose")) &&
            attacker.hasAbility("Bad Dreams") &&
            !defender.hasAbility("Magic Guard")
        )
        {
            damage -= Math.Floor(defender.maxHP() / 8);
            texts.Add("Bad Dreams");
        }

        if (
            !defender.hasAbility("Magic Guard") && TRAPPING.Contains(move.name) &&
            (gen.num == 0 || gen.num > 1)
        )
        {
            if (attacker.hasItem("Binding Band"))
            {
                damage -= gen.num == 0 || gen.num > 5
                    ? Math.Floor(defender.maxHP() / 6) : Math.Floor(defender.maxHP() / 8);
                texts.Add("trapping damage");
            }
            else
            {
                damage -= gen.num == 0 || gen.num > 5
                    ? Math.Floor(defender.maxHP() / 8) : Math.Floor(defender.maxHP() / 16);
                texts.Add("trapping damage");
            }
        }
        if (field.defenderSide.isSaltCured && !defender.hasAbility("Magic Guard"))
        {
            var isWaterOrSteel = defender.hasType("Water", "Steel");
            var divisor = gen.num == 0 ? isWaterOrSteel ? 8 : 16 : isWaterOrSteel ? 4 : 8;
            damage -= Math.Floor(defender.maxHP() / divisor);
            texts.Add("Salt Cure");
        }
        if (!defender.hasType("Fire") && !defender.hasAbility("Magic Guard") &&
            (move.named("Fire Pledge (Grass Pledge Boosted)", "Grass Pledge (Fire Pledge Boosted)")))
        {
            damage -= Math.Floor(defender.maxHP() / 8);
            texts.Add("Sea of Fire damage");
        }

        if (!defender.hasAbility("Magic Guard") && !defender.hasType("Grass") &&
            (field.defenderSide.vinelash || move.named("G-Max Vine Lash")))
        {
            damage -= Math.Floor(defender.maxHP() / 6);
            texts.Add("Vine Lash damage");
        }

        if (!defender.hasAbility("Magic Guard") && !defender.hasType("Fire") &&
            (field.defenderSide.wildfire || move.named("G-Max Wildfire")))
        {
            damage -= Math.Floor(defender.maxHP() / 6);
            texts.Add("Wildfire damage");
        }

        if (!defender.hasAbility("Magic Guard") && !defender.hasType("Water") &&
            (field.defenderSide.cannonade || move.named("G-Max Cannonade")))
        {
            damage -= Math.Floor(defender.maxHP() / 6);
            texts.Add("Cannonade damage");
        }

        if (!defender.hasAbility("Magic Guard") && !defender.hasType("Rock") &&
            (field.defenderSide.volcalith || move.named("G-Max Volcalith")))
        {
            damage -= Math.Floor(defender.maxHP() / 6);
            texts.Add("Volcalith damage");
        }

        return (damage, texts.ToArray());
    }

    private static double computeKOChance(
        double[] damage,
        double hp,
        double eot,
        double hits,
        double timesUsed,
        double maxHP,
        double toxicCounter
    )
    {
        double toxicDamage = 0;
        if (toxicCounter > 0)
        {
            toxicDamage = Math.Floor((toxicCounter * maxHP) / 16);
            toxicCounter++;
        }
        var n = damage.Length;
        if (hits == 1)
        {
            // ignore end of turn healing for the hit that KOs
            // so that the pokemon doesnt "revive" from being KO'd
            // since recovery happens before toxic damage (and therefore always reduces toxic damage),
            // if the net healing is greater than zero, toxicDamage should also be set to zero.
            if (eot - toxicDamage > 0)
            {
                eot = 0;
                toxicDamage = 0;
            }
            for (var i = 0; i < n; i++)
            {
                if (damage[n - 1] - eot + toxicDamage < hp) return 0;
                if (damage[i] - eot + toxicDamage >= hp)
                {
                    return (double)(n - i) / n;
                }
            }
        }

        double sum = 0;
        double lastc = 0;
        for (var i = 0; i < n; i++)
        {
            double c;
            if (i == 0 || damage[i] != damage[i - 1])
            {
                c = computeKOChance(
                    damage,
                    hp - damage[i] + eot - toxicDamage,
                    eot,
                    hits - 1,
                    timesUsed,
                    maxHP,
                    toxicCounter
                );
            }
            else
            {
                c = lastc;
            }
            if (c == 1)
            {
                sum += n - i;
                break;
            }
            else
            {
                sum += c;
            }
            lastc = c;
        }
        return sum / n;
    }

    private static double predictTotal(
        double damage,
        double eot,
        double hits,
        double timesUsed,
        double toxicCounter,
        double maxHP
    )
    {
        double toxicDamage = 0;
        // hits - 1 is used in this for loop, as well as in the total = ...  calcs later
        // the last turn of eot damage is calculated separately
        // since if the damage is less than 0 (healing)
        // we want to exclude that from the calculations
        // since on the last turn the pokemon has been ko'd by the attack
        // and should not be able to heal after fainting
        var lastTurnEot = eot;
        if (toxicCounter > 0)
        {
            for (var i = 0; i < hits - 1; i++)
            {
                toxicDamage += Math.Floor(((toxicCounter + i) * maxHP) / 16);
            }
            lastTurnEot -= Math.Floor(((toxicCounter + (hits - 1)) * maxHP) / 16);
        }
        double total = 0;
        if (hits > 1 && timesUsed == 1)
        {
            total = damage * hits - eot * (hits - 1) + toxicDamage;
        }
        else
        {
            total = damage - eot * (hits - 1) + toxicDamage;
        }
        // if the net eot health gain is negative for the last turn, include it in the total
        if (lastTurnEot < 0) total -= lastTurnEot;
        return total;
    }

    private static double[] squashMultihit(I.Generation gen, double[] d, double hits, bool err = true)
    {
        if (d.Length == 1)
        {
            return [d[0] * hits];
        }
        else if (gen.num == 1)
        {
            var r = new double[d.Length];
            for (var i = 0; i < d.Length; i++)
            {
                r[i] = d[i] * hits;
            }
            return r;
        }
        else if (d.Length == 16)
        {
            switch (hits)
            {
                case 2:
                    return [
                        2 * d[0], d[2] + d[3], d[4] + d[4], d[4] + d[5], d[5] + d[6], d[6] + d[6],
                        d[6] + d[7], d[7] + d[7], d[8] + d[8], d[8] + d[9], d[9] + d[9], d[9] + d[10],
                        d[10] + d[11], d[11] + d[11], d[12] + d[13], 2 * d[15],
                    ];
                case 3:
                    return [
                        3 * d[0], d[3] + d[3] + d[4], d[4] + d[4] + d[5], d[5] + d[5] + d[6],
                        d[5] + d[6] + d[6], d[6] + d[6] + d[7], d[6] + d[7] + d[7], d[7] + d[7] + d[8],
                        d[7] + d[8] + d[8], d[8] + d[8] + d[9], d[8] + d[9] + d[9], d[9] + d[9] + d[10],
                        d[9] + d[10] + d[10], d[10] + d[11] + d[11], d[11] + d[12] + d[12], 3 * d[15],
                    ];
                case 4:
                    return [
                        4 * d[0], 4 * d[4], d[4] + d[5] + d[5] + d[5], d[5] + d[5] + d[6] + d[6],
                        4 * d[6], d[6] + d[6] + d[7] + d[7], 4 * d[7], d[7] + d[7] + d[7] + d[8],
                        d[7] + d[8] + d[8] + d[8], 4 * d[8], d[8] + d[8] + d[9] + d[9], 4 * d[9],
                        d[9] + d[9] + d[10] + d[10], d[10] + d[10] + d[10] + d[11], 4 * d[11], 4 * d[15],
                    ];
                case 5:
                    return [
                        5 * d[0], d[4] + d[4] + d[4] + d[5] + d[5], d[5] + d[5] + d[5] + d[5] + d[6],
                        d[5] + d[6] + d[6] + d[6] + d[6], d[6] + d[6] + d[6] + d[6] + d[7],
                        d[6] + d[6] + d[7] + d[7] + d[7], 5 * d[7], d[7] + d[7] + d[7] + d[8] + d[8],
                        d[7] + d[7] + d[8] + d[8] + d[8], 5 * d[8], d[8] + d[8] + d[8] + d[9] + d[9],
                        d[8] + d[9] + d[9] + d[9] + d[9], d[9] + d[9] + d[9] + d[9] + d[10],
                        d[9] + d[10] + d[10] + d[10] + d[10], d[10] + d[10] + d[11] + d[11] + d[11], 5 * d[15],
                    ];
                case 10:
                    return [
                        10 * d[0], 10 * d[4], 3 * d[4] + 7 * d[5], 5 * d[5] + 5 * d[6], 10 * d[6],
                        5 * d[6] + 5 * d[7], 10 * d[7], 7 * d[7] + 3 * d[8], 3 * d[7] + 7 * d[8], 10 * d[8],
                        5 * d[8] + 5 * d[9], 4 * d[9], 5 * d[9] + 5 * d[10], 7 * d[10] + 3 * d[11], 10 * d[11],
                        10 * d[15],
                    ];
                default:
                    error(err, $"Unexpected # of hits: {JS.str(hits)}");
                    return d;
            }
        }
        else if (d.Length == 39)
        {
            switch (hits)
            {
                case 2:
                    return [
                        2 * d[0], 2 * d[7], 2 * d[10], 2 * d[12], 2 * d[14], d[15] + d[16],
                        2 * d[17], d[18] + d[19], d[19] + d[20], 2 * d[21], d[22] + d[23],
                        2 * d[24], 2 * d[26], 2 * d[28], 2 * d[31], 2 * d[38],
                    ];
                case 3:
                    return [
                        3 * d[0], 3 * d[9], 3 * d[12], 3 * d[13], 3 * d[15], 3 * d[16],
                        3 * d[17], 3 * d[18], 3 * d[20], 3 * d[21], 3 * d[22], 3 * d[23],
                        3 * d[25], 3 * d[26], 3 * d[29], 3 * d[38],
                    ];
                case 4:
                    return [
                        4 * d[0], 2 * d[10] + 2 * d[11], 4 * d[13], 4 * d[14], 2 * d[15] + 2 * d[16],
                        2 * d[16] + 2 * d[17], 2 * d[17] + 2 * d[18], 2 * d[18] + 2 * d[19],
                        2 * d[19] + 2 * d[20], 2 * d[20] + 2 * d[21], 2 * d[21] + 2 * d[22],
                        2 * d[22] + 2 * d[23], 4 * d[24], 4 * d[25], 2 * d[27] + 2 * d[28], 4 * d[38],
                    ];
                case 5:
                    return [
                        5 * d[0], 5 * d[11], 5 * d[13], 5 * d[15], 5 * d[16], 5 * d[17],
                        5 * d[18], 5 * d[19], 5 * d[19], 5 * d[20], 5 * d[21], 5 * d[22],
                        5 * d[23], 5 * d[25], 5 * d[27], 5 * d[38],
                    ];
                case 10:
                    return [
                        10 * d[0], 10 * d[11], 10 * d[13], 10 * d[15], 10 * d[16], 10 * d[17],
                        10 * d[18], 10 * d[19], 10 * d[19], 10 * d[20], 10 * d[21], 10 * d[22],
                        10 * d[23], 10 * d[25], 10 * d[27], 10 * d[38],
                    ];
                default:
                    error(err, $"Unexpected # of hits: {JS.str(hits)}");
                    return d;
            }
        }
        else if (d.Length == 256)
        {
            if (hits > 1)
            {
                error(err, $"Unexpected # of hits for Parental Bond: {JS.str(hits)}");
            }
            // FIXME: Come up with a better Parental Bond approximation
            var r = new double[16];
            for (var i = 0; i < 16; i++)
            {
                double val = 0;
                for (var j = 0; j < 16; j++)
                {
                    val += d[i + j];
                }
                r[i] = JS.round(val / 16);
            }
            return r;
        }
        else
        {
            error(err, $"Unexpected # of possible damage values: {JS.str(d.Length)}");
            return d;
        }
    }

    private static string buildDescription(RawDesc description, Pokemon attacker, Pokemon defender)
    {
        var (attackerLevel, defenderLevel) = getDescriptionLevels(attacker, defender);
        var output = "";
        if (JS.truthy(description.attackBoost))
        {
            if (description.attackBoost > 0)
            {
                output += "+";
            }
            output += JS.str(description.attackBoost.Value) + " ";
        }
        output = appendIfSet(output, attackerLevel);
        output = appendIfSet(output, description.attackEVs);
        output = appendIfSet(output, description.attackerItem);
        output = appendIfSet(output, description.attackerAbility);
        output = appendIfSet(output, description.rivalry);
        if (description.isBurned == true)
        {
            output += "burned ";
        }
        if (JS.truthy(description.alliesFainted))
        {
            output += JS.str(Math.Min(5, description.alliesFainted.Value)) +
                $" {(description.alliesFainted == 1 ? "ally" : "allies")} fainted ";
        }
        if (JS.truthy(description.attackerTera))
        {
            output += $"Tera {description.attackerTera} ";
        }

        if (description.isStellarFirstUse == true)
        {
            output += "(First Use) ";
        }

        if (description.isBeadsOfRuin == true)
        {
            output += "Beads of Ruin ";
        }
        if (description.isSwordOfRuin == true)
        {
            output += "Sword of Ruin ";
        }
        output += description.attackerName + " ";
        if (description.isHelpingHand == true)
        {
            output += "Helping Hand ";
        }
        if (description.isFlowerGiftAttacker == true)
        {
            output += "with an ally's Flower Gift ";
        }
        if (description.isPowerTrickAttacker == true)
        {
            output += "with Power Trick ";
        }
        if (description.isSteelySpiritAttacker == true)
        {
            output += "with an ally's Steely Spirit ";
        }
        if (description.isBattery == true)
        {
            output += "Battery boosted ";
        }
        if (description.isPowerSpot == true)
        {
            output += "Power Spot boosted ";
        }
        if (JS.truthy(description.isSwitching))
        {
            output += "switching boosted ";
        }
        if (description.isCharge == true)
        {
            output += "Charge boosted ";
        }
        output += description.moveName + " ";
        if (JS.truthy(description.moveBP) && JS.truthy(description.moveType))
        {
            output += "(" + JS.str(description.moveBP.Value) + " BP " + description.moveType + ") ";
        }
        else if (JS.truthy(description.moveBP))
        {
            output += "(" + JS.str(description.moveBP.Value) + " BP) ";
        }
        else if (JS.truthy(description.moveType))
        {
            output += "(" + description.moveType + ") ";
        }
        if (JS.truthy(description.hits))
        {
            output += "(" + JS.str(description.hits.Value) + " hits) ";
        }
        output = appendIfSet(output, description.moveTurns);
        output += "vs. ";
        if (JS.truthy(description.defenseBoost))
        {
            if (description.defenseBoost > 0)
            {
                output += "+";
            }
            output += JS.str(description.defenseBoost.Value) + " ";
        }
        output = appendIfSet(output, defenderLevel);
        output = appendIfSet(output, description.HPEVs);
        if (JS.truthy(description.defenseEVs))
        {
            output += "/ " + description.defenseEVs + " ";
        }
        output = appendIfSet(output, description.defenderItem);
        output = appendIfSet(output, description.defenderAbility);
        if (description.isTabletsOfRuin == true)
        {
            output += "Tablets of Ruin ";
        }
        if (description.isVesselOfRuin == true)
        {
            output += "Vessel of Ruin ";
        }
        if (description.isProtected == true)
        {
            output += "protected ";
        }
        if (description.isDefenderDynamaxed == BoolOrGmax.gmax)
        {
            output += "Gigantamax ";
        }
        else if (JS.truthy(description.isDefenderDynamaxed))
        {
            output += "Dynamax ";
        }
        if (JS.truthy(description.defenderTera))
        {
            output += $"Tera {description.defenderTera} ";
        }
        output += description.defenderName;
        if (JS.truthy(description.weather) && JS.truthy(description.terrain))
        {
            output += " in " + description.weather + " and " + description.terrain + " Terrain";
        }
        else if (JS.truthy(description.weather))
        {
            output += " in " + description.weather;
        }
        else if (JS.truthy(description.terrain))
        {
            output += " in " + description.terrain + " Terrain";
        }
        if (description.isReflect == true)
        {
            output += " through Reflect";
        }
        else if (description.isLightScreen == true)
        {
            output += " through Light Screen";
        }
        if (description.isFlowerGiftDefender == true)
        {
            output += " with an ally's Flower Gift";
        }
        if (description.isPowerTrickDefender == true)
        {
            output += " with Power Trick";
        }
        if (description.isFriendGuard == true)
        {
            output += " with an ally's Friend Guard";
        }
        if (description.isAuroraVeil == true)
        {
            output += " with an ally's Aurora Veil";
        }
        if (description.isCritical == true)
        {
            output += " on a critical hit";
        }
        if (description.isWonderRoom == true)
        {
            output += " in Wonder Room";
        }
        return output;
    }

    private static string[] getDescriptionLevels(Pokemon attacker, Pokemon defender)
    {
        if (attacker.level != defender.level)
        {
            return [
                attacker.level == 100 ? "" : $"Lvl {JS.str(attacker.level)}",
                defender.level == 100 ? "" : $"Lvl {JS.str(defender.level)}",
            ];
        }
        // There's an argument for showing any level thats not 100, but VGC and LC players
        // probably would rather not see level cruft in their calcs
        var elide = new double[] { 100, 50, 5 }.Contains(attacker.level);
        var level = elide ? "" : $"Lvl {JS.str(attacker.level)}";
        return [level, level];
    }

    private static string serializeText(string[] arr)
    {
        if (arr.Length == 0)
        {
            return "";
        }
        else if (arr.Length == 1)
        {
            return arr[0];
        }
        else if (arr.Length == 2)
        {
            return arr[0] + " and " + arr[1];
        }
        else
        {
            var text = "";
            for (var i = 0; i < arr.Length - 1; i++)
            {
                text += arr[i] + ", ";
            }
            return text + "and " + arr[arr.Length - 1];
        }
    }

    private static string appendIfSet(string str, string? toAppend = null)
    {
        return JS.truthy(toAppend) ? $"{str}{toAppend} " : str;
    }

    private static double toDisplay(string notation, double a, double b, double f = 1)
    {
        return notation == "%" ? Math.Floor((a * (1000 / f)) / b) / 10 : Math.Floor((a * (48 / f)) / b);
    }
}
