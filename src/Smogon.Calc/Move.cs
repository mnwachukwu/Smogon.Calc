using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Util;

namespace Smogon.Calc;

public partial class Move
{
    private static readonly string[] SPECIAL = ["Fire", "Water", "Grass", "Electric", "Ice", "Psychic", "Dark", "Dragon"];

    public I.Generation gen { get; set; }
    public string name { get; set; }

    public string originalName { get; set; }
    public string? ability { get; set; }
    public string? item { get; set; }
    public bool? useZ { get; set; }
    public BoolOrGmax? useMax { get; set; }
    public string? overrideMove { get; set; }
    public I.PartialMove? overrides { get; set; }

    public double hits { get; set; }
    public double? timesUsed { get; set; }
    public double? timesUsedWithMetronome { get; set; }
    public double bp { get; set; }
    public string type { get; set; }
    public string category { get; set; }
    public I.MoveFlags flags { get; set; }
    public bool? secondaries { get; set; }
    public string target { get; set; }
    public double[]? recoil { get; set; }
    public bool hasCrashDamage { get; set; }
    public bool mindBlownRecoil { get; set; }
    public bool struggleRecoil { get; set; }
    public bool isCrit { get; set; }
    public bool isStellarFirstUse { get; set; }
    public double[]? drain { get; set; }
    public double priority { get; set; }
    public double? dropsStats { get; set; }
    public bool ignoreDefensive { get; set; }
    public string? overrideOffensiveStat { get; set; }
    public string? overrideDefensiveStat { get; set; }
    public string? overrideOffensivePokemon { get; set; }
    public string? overrideDefensivePokemon { get; set; }
    public bool breaksProtect { get; set; }
    public bool isZ { get; set; }
    public bool isMax { get; set; }
    public bool multiaccuracy { get; set; }

    public Move(I.Generation gen, string name, State.Move? options = null)
    {
        options ??= new();
        name = JS.or(options.name, name);
        this.originalName = name;
        I.Move data = extend(true, new I.PartialMove { name = name }, gen.moves.get(toID(name)), options.overrides);

        this.hits = 1;
        if (JS.truthy(options.useMax) && data.maxMove != null)
        {
        // only useMax if the corresponding max move exists
            string maxMoveName = getMaxMoveName(
                gen,
                data.type,
                data.name,
                data.category == "Status",
                options.ability,
                options.overrideMove
            );
            var maxMove = gen.moves.get(toID(maxMoveName));
            double maxPower()
            {
                if (JS.includes(["G-Max Drum Solo", "G-Max Fire Ball", "G-Max Hydrosnipe"], maxMoveName))
                {
                    return 160;
                }
                // TODO: checking basePower === 10 is fragile (what if the maxMove's basePower is
                // overridden?) and also fails for Max Flare, which is strangely 100 BP in the game data
                if (maxMove!.basePower == 10 || maxMoveName == "Max Flare")
                {
                    return data.maxMove!.basePower;
                }
                return maxMove!.basePower;
            }
            data = extend(true, new I.PartialMove(), maxMove, new I.PartialMove
            {
                name = maxMoveName,
                basePower = maxPower(),
                category = data.category,
            });
        }
        if (options.useZ == true && JS.truthy(data.zMove?.basePower))
        {
        // only useZ if the corresponding Z-Move exists
            string zMoveName = getZMoveName(data.name, data.type, options.item);
            var zMove = gen.moves.get(toID(zMoveName));
            data = extend(true, new I.PartialMove(), zMove, new I.PartialMove
            {
                name = zMoveName,
                basePower = zMove!.basePower == 1 ? data.zMove!.basePower : zMove!.basePower,
                category = data.category,
            });
        }
        else
        {
            if (data.multihit != null)
            {
                if (data.multiaccuracy == true && data.multihit is double)
                {
                    this.hits = JS.or(options.hits, (double)data.multihit);
                }
                else
                {
                    if (data.multihit is double)
                    {
                        this.hits = (double)data.multihit;
                    }
                    else if (JS.truthy(options.hits))
                    {
                        this.hits = options.hits.Value;
                    }
                    else
                    {
                        this.hits = (options.ability == "Skill Link")
                            ? ((double[])data.multihit)[1]
                            : ((double[])data.multihit)[0] + 1;
                    }
                }
            }
            this.timesUsedWithMetronome = options.timesUsedWithMetronome;
        }
        this.gen = gen;
        this.name = data.name;
        this.ability = options.ability;
        this.item = options.item;
        this.useZ = options.useZ;
        this.useMax = options.useMax;
        this.overrideMove = options.overrideMove;
        this.overrides = options.overrides;

        this.bp = data.basePower;
        // These moves have a type, but the damage they deal is typeless so we override it
        var typelessDamage =
            ((gen.num == 0 || gen.num >= 2) && data.id == "struggle") ||
            ((gen.num > 0 && gen.num <= 4) && JS.includes(["futuresight", "doomdesire"], data.id));
        this.type = typelessDamage ? "???" : data.type;
        this.category = JS.or(data.category,
            (gen.num > 0 && gen.num < 4
                ? (SPECIAL.Contains(data.type) ? "Special" : "Physical")
                : "Status"));

        var stat = this.category == "Special" ? "spa" : "atk";
        if (data.self?.boosts != null && JS.truthy(data.self.boosts![stat]) && data.self.boosts![stat]!.Value < 0)
        {
            this.dropsStats = Math.Abs(data.self.boosts![stat]!.Value);
        }
        this.timesUsed = JS.or(options.timesUsed, 1);
        this.secondaries = data.secondaries;
        // For the purposes of the damage formula only 'allAdjacent' and 'allAdjacentFoes' matter, so we
        // simply default to 'any' for the others even though they may not actually be 'any'-target
        this.target = JS.or(data.target, "any");
        this.recoil = data.recoil;
        this.hasCrashDamage = JS.truthy(data.hasCrashDamage);
        this.mindBlownRecoil = JS.truthy(data.mindBlownRecoil);
        this.struggleRecoil = JS.truthy(data.struggleRecoil);
        this.isCrit = JS.truthy(options.isCrit) || JS.truthy(data.willCrit) ||
            // These don't *always* crit (255/256 chance), but for the purposes of the calc they do
            (gen.num == 1 && JS.includes(["crabhammer", "razorleaf", "slash", "karate chop"], data.id));
        this.isStellarFirstUse = JS.truthy(options.isStellarFirstUse);
        this.drain = data.drain;
        this.flags = data.flags;
        // The calc doesn't currently care about negative priority moves so we simply default to 0
        this.priority = JS.or(data.priority, 0);

        this.ignoreDefensive = JS.truthy(data.ignoreDefensive);
        this.overrideOffensiveStat = data.overrideOffensiveStat;
        this.overrideDefensiveStat = data.overrideDefensiveStat;
        this.overrideOffensivePokemon = data.overrideOffensivePokemon;
        this.overrideDefensivePokemon = data.overrideDefensivePokemon;
        this.breaksProtect = JS.truthy(data.breaksProtect);
        this.isZ = JS.truthy(data.isZ);
        this.isMax = JS.truthy(data.isMax);
        this.multiaccuracy = JS.truthy(data.multiaccuracy);

        if (!JS.truthy(this.bp))
        {
            // Assume max happiness for these moves because the calc doesn't support happiness
            if (JS.includes(["return", "frustration", "pikapapow", "veeveevolley"], data.id))
            {
                this.bp = 102;
            }
        }
    }

    public bool named(params string?[] names)
    {
        return names.Contains(this.name);
    }

    public bool hasType(params string?[] types)
    {
        return types.Contains(this.type);
    }

    public Move clone()
    {
        return new Move(this.gen, this.originalName, new State.Move
        {
            ability = this.ability,
            item = this.item,
            useZ = this.useZ,
            useMax = this.useMax,
            overrideMove = this.overrideMove,
            isCrit = this.isCrit,
            isStellarFirstUse = this.isStellarFirstUse,
            hits = this.hits,
            timesUsed = this.timesUsed,
            timesUsedWithMetronome = this.timesUsedWithMetronome,
            overrides = this.overrides,
        });
    }

    public static string getZMoveName(string moveName, string moveType, string? item = null)
    {
        item = JS.or(item, "");
        if (moveName.Contains("Hidden Power", StringComparison.Ordinal)) return "Breakneck Blitz";
        if (moveName == "Clanging Scales" && item == "Kommonium Z") return "Clangorous Soulblaze";
        if (moveName == "Darkest Lariat" && item == "Incinium Z") return "Malicious Moonsault";
        if (moveName == "Giga Impact" && item == "Snorlium Z") return "Pulverizing Pancake";
        if (moveName == "Moongeist Beam" && item == "Lunalium Z") return "Menacing Moonraze Maelstrom";
        if (moveName == "Photon Geyser" && item == "Ultranecrozium Z")
        {
            return "Light That Burns the Sky";
        }
        if (moveName == "Play Rough" && item == "Mimikium Z") return "Let's Snuggle Forever";
        if (moveName == "Psychic" && item == "Mewnium Z") return "Genesis Supernova";
        if (moveName == "Sparkling Aria" && item == "Primarium Z") return "Oceanic Operetta";
        if (moveName == "Spectral Thief" && item == "Marshadium Z")
        {
            return "Soul-Stealing 7-Star Strike";
        }
        if (moveName == "Spirit Shackle" && item == "Decidium Z") return "Sinister Arrow Raid";
        if (moveName == "Stone Edge" && item == "Lycanium Z") return "Splintered Stormshards";
        if (moveName == "Sunsteel Strike" && item == "Solganium Z") return "Searing Sunraze Smash";
        if (moveName == "Volt Tackle" && item == "Pikanium Z") return "Catastropika";
        if (moveName == "Nature's Madness" && item == "Tapunium Z") return "Guardian of Alola";
        if (moveName == "Thunderbolt")
        {
            if (item == "Aloraichium Z") return "Stoked Sparksurfer";
            if (item == "Pikashunium Z") return "10,000,000 Volt Thunderbolt";
        }
        return ZMOVES_TYPING.GetValueOrDefault(moveType)!;
    }

    private static readonly OrderedDictionary<string, string> ZMOVES_TYPING = new()
    {
        ["Bug"] = "Savage Spin-Out",
        ["Dark"] = "Black Hole Eclipse",
        ["Dragon"] = "Devastating Drake",
        ["Electric"] = "Gigavolt Havoc",
        ["Fairy"] = "Twinkle Tackle",
        ["Fighting"] = "All-Out Pummeling",
        ["Fire"] = "Inferno Overdrive",
        ["Flying"] = "Supersonic Skystrike",
        ["Ghost"] = "Never-Ending Nightmare",
        ["Grass"] = "Bloom Doom",
        ["Ground"] = "Tectonic Rage",
        ["Ice"] = "Subzero Slammer",
        ["Normal"] = "Breakneck Blitz",
        ["Poison"] = "Acid Downpour",
        ["Psychic"] = "Shattered Psyche",
        ["Rock"] = "Continental Crush",
        ["Steel"] = "Corkscrew Crash",
        ["Water"] = "Hydro Vortex",
    };

    public static string getMaxMoveName(
        I.Generation gen,
        string moveType,
        string? moveName = null,
        bool? isStatus = null,
        string? pokemonAbility = null,
        string? isGmax = null
    )
    {
        if (isStatus == true) return "Max Guard";
        if (pokemonAbility == "Normalize") moveType = "Normal";
        if (moveType == "Normal" && !(moveName == "Weather Ball" || moveName == "Terrain Pulse"))
        {
            if (pokemonAbility == "Pixilate") moveType = "Fairy";
            if (pokemonAbility == "Aerilate") moveType = "Flying";
            if (pokemonAbility == "Refrigerate") moveType = "Ice";
            if (pokemonAbility == "Galvanize") moveType = "Electric";
        }
        if (JS.truthy(isGmax) && moveType == gen.moves.get(toID(isGmax))!.type)
        {
            return isGmax;
        }
        return "Max " + JS.str(MAXMOVES_TYPING.GetValueOrDefault(moveType));
    }

    private static readonly OrderedDictionary<string, string> MAXMOVES_TYPING = new()
    {
        ["Bug"] = "Flutterby",
        ["Dark"] = "Darkness",
        ["Dragon"] = "Wyrmwind",
        ["Electric"] = "Lightning",
        ["Fairy"] = "Starfall",
        ["Fighting"] = "Knuckle",
        ["Fire"] = "Flare",
        ["Flying"] = "Airstream",
        ["Ghost"] = "Phantasm",
        ["Grass"] = "Overgrowth",
        ["Ground"] = "Quake",
        ["Ice"] = "Hailstorm",
        ["Normal"] = "Strike",
        ["Poison"] = "Ooze",
        ["Psychic"] = "Mindstorm",
        ["Rock"] = "Rockfall",
        ["Steel"] = "Steelspike",
        ["Water"] = "Geyser",
    };
}
