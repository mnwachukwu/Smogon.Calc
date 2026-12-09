namespace Smogon.Calc.Data.Interface;

public interface Generations
{
    Generation get(int gen);
}

public interface Generation
{
    int num { get; }
    Abilities abilities { get; }
    Items items { get; }
    Moves moves { get; }
    Species species { get; }
    Types types { get; }
    Natures natures { get; }
}

public interface Data
{
    string id { get; }
    string name { get; }
    string kind { get; }
}

public interface Abilities : IEnumerable<Ability>
{
    Ability? get(string id);
}

public interface Ability : Data
{
}

public interface Items : IEnumerable<Item>
{
    Item? get(string id);
}

public interface Item : Data
{
    IReadOnlyDictionary<string, string>? megaStone { get; }
    bool? isBerry { get; }
    ItemNaturalGift? naturalGift { get; }
}

public sealed class ItemNaturalGift
{
    public double basePower { get; set; }
    public string type { get; set; } = null!;
}

public interface Moves : IEnumerable<Move>
{
    Move? get(string id);
}

public sealed class MoveFlags
{
    public double? contact { get; set; }
    public double? bite { get; set; }
    public double? sound { get; set; }
    // TODO: heal?: 1 | 0;
    public double? punch { get; set; }
    public double? bullet { get; set; }
    public double? pulse { get; set; }
    public double? slicing { get; set; }
    public double? wind { get; set; }
}

public sealed class SelfOrSecondaryEffect
{
    public PartialStatsTable? boosts { get; set; }
}

public sealed class MoveZMove
{
    public double? basePower { get; set; }
}

public sealed class MoveMaxMove
{
    public double basePower { get; set; }
}

public interface Move : Data
{
    double basePower { get; }
    string type { get; }
    string? category { get; }
    MoveFlags flags { get; }
    bool? secondaries { get; }
    string? target { get; }
    double[]? recoil { get; }
    bool? hasCrashDamage { get; }
    bool? mindBlownRecoil { get; }
    bool? struggleRecoil { get; }
    bool? willCrit { get; }
    double[]? drain { get; }
    double? priority { get; }
    SelfOrSecondaryEffect? self { get; }
    bool? ignoreDefensive { get; }
    string? overrideOffensiveStat { get; }
    string? overrideDefensiveStat { get; }
    string? overrideOffensivePokemon { get; }
    string? overrideDefensivePokemon { get; }
    bool? breaksProtect { get; }
    bool? isZ { get; }
    MoveZMove? zMove { get; }
    bool? isMax { get; }
    MoveMaxMove? maxMove { get; }
    object? multihit { get; }
    bool? multiaccuracy { get; }
}

public interface Species : IEnumerable<Specie>
{
    Specie? get(string id);
}

public interface Specie : Data
{
    string[] types { get; }
    StatsTable baseStats { get; }
    double weightkg { get; }
    string? gender { get; }
    bool? nfe { get; }
    string[]? abilities { get; }
    string? canGigantamax { get; }
    string[]? otherFormes { get; }
    string? baseSpecies { get; }
}

public interface Types : IEnumerable<Type>
{
    Type? get(string id);
}

public interface Type : Data
{
    IReadOnlyDictionary<string, double> effectiveness { get; }
}

public interface Natures : IEnumerable<Nature>
{
    Nature? get(string id);
}

public interface Nature : Data
{
    string? plus { get; }
    string? minus { get; }
}

public sealed record StatsTable
{
    public double hp { get; set; }
    public double atk { get; set; }
    public double def { get; set; }
    public double spa { get; set; }
    public double spd { get; set; }
    public double spe { get; set; }

    public double this[string stat]
    {
        get
        {
            return stat switch
            {
                "hp" => hp,
                "atk" => atk,
                "def" => def,
                "spa" => spa,
                "spd" => spd,
                "spe" => spe,
                _ => throw new KeyNotFoundException(stat),
            };
        }
        set
        {
            switch (stat)
            {
                case "hp":
                    hp = value;
                    break;
                case "atk":
                    atk = value;
                    break;
                case "def":
                    def = value;
                    break;
                case "spa":
                    spa = value;
                    break;
                case "spd":
                    spd = value;
                    break;
                case "spe":
                    spe = value;
                    break;
                default:
                    throw new KeyNotFoundException(stat);
            }
        }
    }

    public string[] keys()
    {
        return ["hp", "atk", "def", "spa", "spd", "spe"];
    }
}

public sealed record PartialStatsTable
{
    public double? hp { get; set; }
    public double? atk { get; set; }
    public double? def { get; set; }
    public double? spa { get; set; }
    public double? spd { get; set; }
    public double? spe { get; set; }
    public double? spc { get; set; }

    public double? this[string stat]
    {
        get
        {
            return stat switch
            {
                "hp" => hp,
                "atk" => atk,
                "def" => def,
                "spa" => spa,
                "spd" => spd,
                "spe" => spe,
                "spc" => spc,
                _ => throw new KeyNotFoundException(stat),
            };
        }
        set
        {
            switch (stat)
            {
                case "hp":
                    hp = value;
                    break;
                case "atk":
                    atk = value;
                    break;
                case "def":
                    def = value;
                    break;
                case "spa":
                    spa = value;
                    break;
                case "spd":
                    spd = value;
                    break;
                case "spe":
                    spe = value;
                    break;
                case "spc":
                    spc = value;
                    break;
                default:
                    throw new KeyNotFoundException(stat);
            }
        }
    }

    public string[] keys()
    {
        var keys = new List<string>();
        if (hp != null)
        {
            keys.Add("hp");
        }
        if (atk != null)
        {
            keys.Add("atk");
        }
        if (def != null)
        {
            keys.Add("def");
        }
        if (spa != null)
        {
            keys.Add("spa");
        }
        if (spd != null)
        {
            keys.Add("spd");
        }
        if (spe != null)
        {
            keys.Add("spe");
        }
        if (spc != null)
        {
            keys.Add("spc");
        }
        return keys.ToArray();
    }
}

public sealed class PartialSpecie : Specie
{
    public string? kind { get; set; }
    public string? id { get; set; }
    public string? name { get; set; }
    public string[]? types { get; set; }
    public StatsTable? baseStats { get; set; }
    public double? weightkg { get; set; }
    public string? gender { get; set; }
    public bool? nfe { get; set; }
    public string[]? abilities { get; set; }
    public string? canGigantamax { get; set; }
    public string[]? otherFormes { get; set; }
    public string? baseSpecies { get; set; }

    string Data.kind => kind!;
    string Data.id => id!;
    string Data.name => name!;
    string[] Specie.types => types!;
    StatsTable Specie.baseStats => baseStats!;
    double Specie.weightkg => weightkg ?? double.NaN;
}

public sealed class PartialMove : Move
{
    public string? kind { get; set; }
    public string? id { get; set; }
    public string? name { get; set; }
    public double? basePower { get; set; }
    public string? type { get; set; }
    public string? category { get; set; }
    public MoveFlags? flags { get; set; }
    public bool? secondaries { get; set; }
    public string? target { get; set; }
    public double[]? recoil { get; set; }
    public bool? hasCrashDamage { get; set; }
    public bool? mindBlownRecoil { get; set; }
    public bool? struggleRecoil { get; set; }
    public bool? willCrit { get; set; }
    public double[]? drain { get; set; }
    public double? priority { get; set; }
    public SelfOrSecondaryEffect? self { get; set; }
    public bool? ignoreDefensive { get; set; }
    public string? overrideOffensiveStat { get; set; }
    public string? overrideDefensiveStat { get; set; }
    public string? overrideOffensivePokemon { get; set; }
    public string? overrideDefensivePokemon { get; set; }
    public bool? breaksProtect { get; set; }
    public bool? isZ { get; set; }
    public MoveZMove? zMove { get; set; }
    public bool? isMax { get; set; }
    public MoveMaxMove? maxMove { get; set; }
    public object? multihit { get; set; }
    public bool? multiaccuracy { get; set; }

    string Data.kind => kind!;
    string Data.id => id!;
    string Data.name => name!;
    double Move.basePower => basePower ?? double.NaN;
    string Move.type => type!;
    MoveFlags Move.flags => flags!;
}
