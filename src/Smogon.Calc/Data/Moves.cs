using System.Collections;
using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Util;

namespace Smogon.Calc.Data;

public sealed class MoveData
{
    public string? name { get; set; }

    public string type { get; set; } = null!;
    public string? category { get; set; }
    // readonly flags?: I.MoveFlags;
    public bool? secondaries { get; set; }
    public string? target { get; set; }
    public double[]? recoil { get; set; }
    public bool? hasCrashDamage { get; set; }
    public bool? mindBlownRecoil { get; set; }
    public bool? struggleRecoil { get; set; }
    public bool? willCrit { get; set; }
    public double[]? drain { get; set; }
    public double? priority { get; set; }
    public I.SelfOrSecondaryEffect? self { get; set; }
    public bool? ignoreDefensive { get; set; }
    public string? overrideOffensiveStat { get; set; }
    public string? overrideDefensiveStat { get; set; }
    public string? overrideOffensivePokemon { get; set; }
    public string? overrideDefensivePokemon { get; set; }
    public bool? breaksProtect { get; set; }
    public bool? isZ { get; set; }
    public bool? isMax { get; set; }
    public object? multihit { get; set; }
    public bool? multiaccuracy { get; set; }

    public double bp { get; set; } = double.NaN;
    public double? zp { get; set; }
    public double? maxPower { get; set; }

    // FIXME: migrate these to flags (above) instead
    public bool? makesContact { get; set; }
    public bool? isPunch { get; set; }
    public bool? isBite { get; set; }
    public bool? isBullet { get; set; }
    public bool? isSound { get; set; }
    public bool? isPulse { get; set; }
    public bool? isSlicing { get; set; }
    public bool? isWind { get; set; }
}

public partial class Moves : I.Moves
{
    public static readonly OrderedDictionary<string, MoveData>[] MOVES = buildMOVES();

    private readonly int gen;

    public Moves(int gen)
    {
        this.gen = gen;
    }

    public I.Move? get(string id)
    {
        return MOVES_BY_ID[this.gen].GetValueOrDefault(id);
    }

    public IEnumerator<I.Move> GetEnumerator()
    {
        foreach (var id in MOVES_BY_ID[this.gen].Keys)
        {
            yield return this.get(id)!;
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private sealed class Move : I.Move
    {
        public string kind { get; }
        public string id { get; }
        public string name { get; set; }
        public double basePower { get; set; }
        public string type { get; set; } = null!;
        public string? category { get; set; }
        public I.MoveFlags flags { get; }
        public bool? secondaries { get; set; }
        public string? target { get; set; }
        public double[]? recoil { get; set; }
        public bool? hasCrashDamage { get; set; }
        public bool? mindBlownRecoil { get; set; }
        public bool? struggleRecoil { get; set; }
        public bool? willCrit { get; set; }
        public double[]? drain { get; set; }
        public double? priority { get; set; }
        public I.SelfOrSecondaryEffect? self { get; set; }
        public bool? ignoreDefensive { get; set; }
        public string? overrideOffensiveStat { get; set; }
        public string? overrideDefensiveStat { get; set; }
        public string? overrideOffensivePokemon { get; set; }
        public string? overrideDefensivePokemon { get; set; }
        public bool? breaksProtect { get; set; }
        public bool? isZ { get; set; }
        public I.MoveZMove? zMove { get; set; }
        public bool? isMax { get; set; }
        public I.MoveMaxMove? maxMove { get; set; }
        public double? zp { get; set; }
        public double? maxPower { get; set; }
        public object? multihit { get; set; }
        public bool? multiaccuracy { get; set; }

        private static readonly HashSet<string> FLAGS =
        [
            "bp",
            "makesContact",
            "isPunch",
            "isBite",
            "isBullet",
            "isSound",
            "isPulse",
            "zp",
            "maxPower",
            "isSlicing",
            "isWind",
        ];

        public Move(string name, MoveData data, int gen)
        {
            this.kind = "Move";
            this.id = toID(name);
            this.name = name;

            // TODO: remove this once MoveData is migrated to flags and Object.assign just handles this
            this.flags = new I.MoveFlags();
            if (data.makesContact == true) this.flags.contact = 1;
            if (data.isPunch == true) this.flags.punch = 1;
            if (data.isBite == true) this.flags.bite = 1;
            if (data.isBullet == true) this.flags.bullet = 1;
            if (data.isSound == true) this.flags.sound = 1;
            if (data.isPulse == true) this.flags.pulse = 1;
            if (data.isSlicing == true) this.flags.slicing = 1;
            if (data.isWind == true) this.flags.wind = 1;

            assignWithout(this, data, Move.FLAGS);

            this.basePower = data.bp;
            if (JS.truthy(data.zp)) this.zMove = new I.MoveZMove { basePower = data.zp };
            if (JS.truthy(data.maxPower)) this.maxMove = new I.MoveMaxMove { basePower = data.maxPower.Value };

            if (!JS.truthy(this.category) && gen >= 4) this.category = "Status";
            if (this.struggleRecoil == true) this.recoil = null;
        }

        private static void assignWithout(Move a, MoveData b, ISet<string> exclude)
        {
            if (b.name != null && !exclude.Contains("name")) a.name = b.name;
            if (b.type != null && !exclude.Contains("type")) a.type = b.type;
            if (b.category != null && !exclude.Contains("category")) a.category = b.category;
            if (b.secondaries != null && !exclude.Contains("secondaries")) a.secondaries = b.secondaries;
            if (b.target != null && !exclude.Contains("target")) a.target = b.target;
            if (b.recoil != null && !exclude.Contains("recoil")) a.recoil = b.recoil;
            if (b.hasCrashDamage != null && !exclude.Contains("hasCrashDamage")) a.hasCrashDamage = b.hasCrashDamage;
            if (b.mindBlownRecoil != null && !exclude.Contains("mindBlownRecoil")) a.mindBlownRecoil = b.mindBlownRecoil;
            if (b.struggleRecoil != null && !exclude.Contains("struggleRecoil")) a.struggleRecoil = b.struggleRecoil;
            if (b.willCrit != null && !exclude.Contains("willCrit")) a.willCrit = b.willCrit;
            if (b.drain != null && !exclude.Contains("drain")) a.drain = b.drain;
            if (b.priority != null && !exclude.Contains("priority")) a.priority = b.priority;
            if (b.self != null && !exclude.Contains("self")) a.self = b.self;
            if (b.ignoreDefensive != null && !exclude.Contains("ignoreDefensive")) a.ignoreDefensive = b.ignoreDefensive;
            if (b.overrideOffensiveStat != null && !exclude.Contains("overrideOffensiveStat")) a.overrideOffensiveStat = b.overrideOffensiveStat;
            if (b.overrideDefensiveStat != null && !exclude.Contains("overrideDefensiveStat")) a.overrideDefensiveStat = b.overrideDefensiveStat;
            if (b.overrideOffensivePokemon != null && !exclude.Contains("overrideOffensivePokemon")) a.overrideOffensivePokemon = b.overrideOffensivePokemon;
            if (b.overrideDefensivePokemon != null && !exclude.Contains("overrideDefensivePokemon")) a.overrideDefensivePokemon = b.overrideDefensivePokemon;
            if (b.breaksProtect != null && !exclude.Contains("breaksProtect")) a.breaksProtect = b.breaksProtect;
            if (b.isZ != null && !exclude.Contains("isZ")) a.isZ = b.isZ;
            if (b.isMax != null && !exclude.Contains("isMax")) a.isMax = b.isMax;
            if (b.multihit != null && !exclude.Contains("multihit")) a.multihit = b.multihit;
            if (b.multiaccuracy != null && !exclude.Contains("multiaccuracy")) a.multiaccuracy = b.multiaccuracy;
        }
    }

    private static readonly List<OrderedDictionary<string, Move>> MOVES_BY_ID = new();

    static Moves()
    {
        var gen = 0;
        foreach (var moves in MOVES)
        {
            var map = new OrderedDictionary<string, Move>();
            foreach (var move in moves.Keys)
            {
                var data = moves[move];
                var m = new Move(move, data, gen);
                map[m.id] = m;
            }
            MOVES_BY_ID.Add(map);
            gen++;
        }
    }
}
