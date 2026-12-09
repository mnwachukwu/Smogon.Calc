using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Util;

namespace Smogon.Calc;

public partial class Pokemon
{
    private static readonly string[] STATS = ["hp", "atk", "def", "spa", "spd", "spe"];
    private static readonly HashSet<string> SPC = ["spc"];

    public I.Generation gen { get; set; }
    public string name { get; set; }
    public I.Specie species { get; set; }

    public string[] types { get; set; }
    public double weightkg { get; set; }

    public double level { get; set; }
    public string? gender { get; set; }
    public string? ability { get; set; }
    public bool? abilityOn { get; set; }
    public BoolOrGmax? isDynamaxed { get; set; }
    public double? dynamaxLevel { get; set; }
    public double? alliesFainted { get; set; }
    public string? boostedStat { get; set; }
    public string? item { get; set; }
    public string? disabledItem { get; set; }
    public string? teraType { get; set; }

    public string nature { get; set; }
    public I.StatsTable ivs { get; set; }
    public I.StatsTable evs { get; set; }
    public I.StatsTable boosts { get; set; }
    public I.StatsTable rawStats { get; set; }
    public I.StatsTable stats { get; set; }

    public double originalCurHP { get; set; }
    public string status { get; set; }
    public double toxicCounter { get; set; }

    public string[] moves { get; set; }

    public Pokemon(I.Generation gen, string name, State.Pokemon? options = null)
    {
        options ??= new();
        this.species = extend(true, new I.PartialSpecie(), gen.species.get(toID(name)), options.overrides);

        this.gen = gen;
        this.name = JS.or(options.name, name);
        this.types = this.species.types;

        this.level = gen.num == 0 ? 50 : JS.or(options.level, 100);
        this.gender = JS.or(JS.or(options.gender, this.species.gender), "M");
        this.ability = JS.or(JS.or(options.ability, this.species.abilities?[0]), null);
        this.abilityOn = JS.truthy(options.abilityOn);

        this.isDynamaxed = options.isDynamaxed;
        this.dynamaxLevel = JS.truthy(this.isDynamaxed)
            ? (options.dynamaxLevel == null ? 10 : options.dynamaxLevel) : null;
        this.weightkg = JS.truthy(this.isDynamaxed) ? 0 : this.species.weightkg;
        this.alliesFainted = options.alliesFainted;
        this.boostedStat = options.boostedStat;
        this.teraType = options.teraType;
        this.item = options.item;
        this.nature = JS.or(options.nature, "Serious");
        this.ivs = Pokemon.withDefault(gen, gen.num == 0 ? new I.PartialStatsTable() : options.ivs, 31);
        this.evs = Pokemon.withDefault(gen, options.evs, gen.num == 0 || gen.num >= 3 ? 0 : 252);
        this.boosts = Pokemon.withDefault(gen, options.boosts, 0, false);

        if (gen.num > 0 && gen.num < 3)
        {
            this.ivs.hp = Stats.DVToIV(
                Stats.getHPDV(new I.PartialStatsTable
                {
                    atk = this.ivs.atk,
                    def = this.ivs.def,
                    spe = this.ivs.spe,
                    spc = this.ivs.spa,
                })
            );
        }

        this.rawStats = new();
        this.stats = new();
        foreach (var stat in STATS)
        {
            var val = this.calcStat(gen, stat);
            this.rawStats[stat] = val;
            this.stats[stat] = val;
        }

        var curHP = JS.or(options.curHP, options.originalCurHP);
        this.originalCurHP = JS.truthy(curHP) && curHP <= this.rawStats.hp ? curHP.Value : this.rawStats.hp;
        this.status = JS.or(options.status, "");
        this.toxicCounter = JS.or(options.toxicCounter, 0);
        this.moves = options.moves ?? [];
    }

    public double maxHP(bool original = false)
    {
        // Shedinja still has 1 max HP during the effect even if its Dynamax Level is maxed (DaWoblefet)
        if (!original && JS.truthy(this.isDynamaxed) && this.species.baseStats.hp != 1)
        {
            return Math.Floor((this.rawStats.hp * (150 + 5 * this.dynamaxLevel!.Value)) / 100);
        }

        return this.rawStats.hp;
    }

    public double curHP(bool original = false)
    {
        // Shedinja still has 1 max HP during the effect even if its Dynamax Level is maxed (DaWoblefet)
        if (!original && JS.truthy(this.isDynamaxed) && this.species.baseStats.hp != 1)
        {
            return Math.Ceiling((this.originalCurHP * (150 + 5 * this.dynamaxLevel!.Value)) / 100);
        }

        return this.originalCurHP;
    }

    public bool hasAbility(params string?[] abilities)
    {
        return JS.truthy(this.ability) && abilities.Contains(this.ability);
    }

    public bool hasItem(params string?[] items)
    {
        return JS.truthy(this.item) && items.Contains(this.item);
    }

    public bool hasStatus(params string?[] statuses)
    {
        return JS.truthy(this.status) && statuses.Contains(this.status);
    }

    public bool hasType(params string?[] types)
    {
        foreach (var type in types)
        {
            if (JS.truthy(this.teraType) && this.teraType != "Stellar"
                ? this.teraType == type : this.types.Contains(type))
            {
                return true;
            }
        }
        return false;
    }

    /* Ignores Tera type */
    public bool hasOriginalType(params string?[] types)
    {
        foreach (var type in types)
        {
            if (this.types.Contains(type)) return true;
        }
        return false;
    }

    public bool named(params string?[] names)
    {
        return names.Contains(this.name);
    }

    public Pokemon clone()
    {
        return new Pokemon(this.gen, this.name, new State.Pokemon
        {
            level = this.level,
            ability = this.ability,
            abilityOn = this.abilityOn,
            isDynamaxed = this.isDynamaxed,
            dynamaxLevel = this.dynamaxLevel,
            alliesFainted = this.alliesFainted,
            boostedStat = this.boostedStat,
            item = this.item,
            gender = this.gender,
            nature = this.nature,
            ivs = extend(true, new I.PartialStatsTable(), this.ivs),
            evs = extend(true, new I.PartialStatsTable(), this.evs),
            boosts = extend(true, new I.PartialStatsTable(), this.boosts),
            originalCurHP = this.originalCurHP,
            status = this.status,
            teraType = this.teraType,
            toxicCounter = this.toxicCounter,
            moves = [.. this.moves],
            overrides = extend(true, new I.PartialSpecie(), this.species),
        });
    }

    private double calcStat(I.Generation gen, string stat)
    {
        return Stats.calcStat(
            gen,
            stat,
            this.species.baseStats[stat],
            this.ivs[stat],
            this.evs[stat],
            this.level,
            this.nature
        );
    }

    public static string getForme(
        I.Generation gen,
        string speciesName,
        string? item = null,
        string? moveName = null
    )
    {
        var species = gen.species.get(toID(speciesName));
        if (species?.otherFormes == null)
        {
            return speciesName;
        }

        var i = 0;
        if (
            (JS.truthy(item) &&
                ((item.Contains("ite", StringComparison.Ordinal) && !item.Contains("ite Y", StringComparison.Ordinal)) ||
                    (speciesName == "Groudon" && item == "Red Orb") ||
                    (speciesName == "Kyogre" && item == "Blue Orb"))) ||
            (JS.truthy(moveName) && speciesName == "Meloetta" && moveName == "Relic Song") ||
            (speciesName == "Rayquaza" && moveName == "Dragon Ascent")
        )
        {
            i = 1;
        }
        else if (item?.Contains("ite Y", StringComparison.Ordinal) == true)
        {
            i = 2;
        }

        return i != 0 ? species.otherFormes![i - 1] : species.name;
    }

    public static implicit operator State.Pokemon(Pokemon pokemon)
    {
        return new State.Pokemon
        {
            name = pokemon.name,
            level = pokemon.level,
            ability = pokemon.ability,
            abilityOn = pokemon.abilityOn,
            isDynamaxed = pokemon.isDynamaxed,
            dynamaxLevel = pokemon.dynamaxLevel,
            alliesFainted = pokemon.alliesFainted,
            boostedStat = pokemon.boostedStat,
            item = pokemon.item,
            gender = pokemon.gender,
            nature = pokemon.nature,
            ivs = extend(true, new I.PartialStatsTable(), pokemon.ivs),
            evs = extend(true, new I.PartialStatsTable(), pokemon.evs),
            boosts = extend(true, new I.PartialStatsTable(), pokemon.boosts),
            originalCurHP = pokemon.originalCurHP,
            status = pokemon.status,
            teraType = pokemon.teraType,
            toxicCounter = pokemon.toxicCounter,
            moves = pokemon.moves,
        };
    }

    private static I.StatsTable withDefault(
        I.Generation gen,
        I.PartialStatsTable? current,
        double val,
        bool match = true
    )
    {
        var cur = new I.PartialStatsTable();
        if (current != null)
        {
            assignWithout(cur, current, SPC);
            if (current.spc != null)
            {
                cur.spa = current.spc;
                cur.spd = current.spc;
            }
            if (match && gen.num > 0 && gen.num <= 2 && current.spa != current.spd)
            {
                throw new InvalidOperationException("Special Attack and Special Defense must match in Gen 1 and Gen 2");
            }
        }
        return new I.StatsTable
        {
            hp = cur.hp ?? val,
            atk = cur.atk ?? val,
            def = cur.def ?? val,
            spa = cur.spa ?? val,
            spd = cur.spd ?? val,
            spe = cur.spe ?? val,
        };
    }
}
