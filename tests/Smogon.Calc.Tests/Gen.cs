using System.Text.Json.Nodes;
using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Util;

namespace Smogon.Calc.Tests;

internal static class Fixture
{
    public static JsonObject load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "pkmn.json");
        return JsonNode.Parse(File.ReadAllText(path))!.AsObject();
    }
}

internal static class Json
{
    public static string? str(JsonNode? node) => node?.GetValue<string>();

    public static double? num(JsonNode? node) => node?.GetValue<double>();

    public static bool? @bool(JsonNode? node) => node?.GetValue<bool>();

    public static string[]? strings(JsonNode? node) =>
        node?.AsArray().Select(s => s!.GetValue<string>()).ToArray();

    public static double[]? numbers(JsonNode? node) =>
        node?.AsArray().Select(n => n!.GetValue<double>()).ToArray();

    public static JsonArray need(JsonObject gen, string kind) =>
        gen[kind]?.AsArray()
        ?? throw new NotSupportedException($"The fixture holds no {kind} for this generation.");

    public static I.PartialStatsTable? partialStats(JsonNode? node)
    {
        if (node == null) return null;
        var o = node.AsObject();
        return new I.PartialStatsTable
        {
            hp = num(o["hp"]),
            atk = num(o["atk"]),
            def = num(o["def"]),
            spa = num(o["spa"]),
            spd = num(o["spd"]),
            spe = num(o["spe"]),
            spc = num(o["spc"]),
        };
    }
}

internal sealed class Generations : I.Generations
{
    private static readonly Dictionary<int, I.Generation> GENERATIONS = [];

    private readonly JsonObject fixture;

    public Generations(JsonObject fixture)
    {
        this.fixture = fixture;
    }

    public I.Generation get(int gen)
    {
        if (GENERATIONS.TryGetValue(gen, out var cached)) return cached;
        var node = fixture["gens"]![JS.str(gen)]!.AsObject();
        return GENERATIONS[gen] = new Generation(gen, node);
    }

    private sealed class Generation : I.Generation
    {
        public I.Abilities abilities { get; }
        public I.Items items { get; }
        public I.Moves moves { get; }
        public I.Species species { get; }
        public I.Types types { get; }
        public I.Natures natures { get; }

        public int num { get; }

        public Generation(int num, JsonObject node)
        {
            this.abilities = new Abilities(node);
            this.items = new Items(node);
            this.moves = new Moves(node);
            this.species = new Species(node);
            this.types = new Types(node);
            this.natures = new Natures(node);
            this.num = num;
        }
    }

    private sealed class Abilities : I.Abilities
    {
        private readonly JsonObject node;

        public Abilities(JsonObject node)
        {
            this.node = node;
        }

        public I.Ability? get(string name)
        {
            return this.Where(a => a.id == name).FirstOrDefault();
        }

        public IEnumerator<I.Ability> GetEnumerator()
        {
            foreach (var entry in Json.need(node, "abilities"))
            {
                yield return new Ability(entry!.AsObject());
            }
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class Ability : I.Ability
    {
        public string kind { get; }
        public string id { get; }
        public string name { get; }

        public Ability(JsonObject ability)
        {
            this.kind = "Ability";
            this.id = Json.str(ability["id"])!;
            this.name = Json.str(ability["name"])!;
        }
    }

    private sealed class Items : I.Items
    {
        private readonly List<I.Item> list;

        public Items(JsonObject node)
        {
            list = Json.need(node, "items").Select(i => (I.Item)new Item(i!.AsObject())).ToList();
        }

        public I.Item? get(string name)
        {
            return list.Where(i => i.id == name).FirstOrDefault();
        }

        public IEnumerator<I.Item> GetEnumerator() => list.GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class Item : I.Item
    {
        public string kind { get; }
        public string id { get; }
        public string name { get; }
        public IReadOnlyDictionary<string, string>? megaStone { get; }
        public bool? isBerry { get; }
        public I.ItemNaturalGift? naturalGift { get; }

        public Item(JsonObject item)
        {
            this.kind = "Item";
            this.id = Json.str(item["id"])!;
            this.name = Json.str(item["name"])!;
            if (item["megaStone"] != null)
            {
                var megaStone = new OrderedDictionary<string, string>();
                foreach (var (key, value) in item["megaStone"]!.AsObject())
                {
                    megaStone[key] = value!.GetValue<string>();
                }
                this.megaStone = megaStone;
            }
            this.isBerry = Json.@bool(item["isBerry"]);
            if (item["naturalGift"] != null)
            {
                this.naturalGift = new I.ItemNaturalGift
                {
                    basePower = Json.num(item["naturalGift"]!["basePower"])!.Value,
                    type = Json.str(item["naturalGift"]!["type"])!,
                };
            }
        }
    }

    private sealed class Moves : I.Moves
    {
        private readonly List<I.Move> list;

        public Moves(JsonObject node)
        {
            list = Json.need(node, "moves").Select(m => (I.Move)new Move(m!.AsObject())).ToList();
        }

        public I.Move? get(string name)
        {
            return list.Where(m => m.id == name).FirstOrDefault();
        }

        public IEnumerator<I.Move> GetEnumerator() => list.GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class Move : I.Move
    {
        public string kind { get; }
        public string id { get; }
        public string name { get; }
        public double basePower { get; }
        public string type { get; }
        public string? category { get; }
        public I.MoveFlags flags { get; }
        public bool? secondaries { get; }
        public string? target { get; }
        public double[]? recoil { get; }
        public bool? hasCrashDamage { get; }
        public bool? mindBlownRecoil { get; }
        public bool? struggleRecoil { get; }
        public bool? willCrit { get; }
        public double[]? drain { get; }
        public double? priority { get; }
        public I.SelfOrSecondaryEffect? self { get; }
        public bool? ignoreDefensive { get; }
        public string? overrideOffensiveStat { get; }
        public string? overrideDefensiveStat { get; }
        public string? overrideOffensivePokemon { get; }
        public string? overrideDefensivePokemon { get; }
        public bool? breaksProtect { get; }
        public bool? isZ { get; }
        public I.MoveZMove? zMove { get; }
        public bool? isMax { get; }
        public I.MoveMaxMove? maxMove { get; }
        public object? multihit { get; }
        public bool? multiaccuracy { get; }

        public Move(JsonObject move)
        {
            this.kind = "Move";
            this.id = Json.str(move["id"])!;
            this.name = Json.str(move["name"])!;
            this.basePower = Json.num(move["basePower"])!.Value;
            this.type = Json.str(move["type"])!;
            this.overrideOffensiveStat = Json.str(move["overrideOffensiveStat"]);
            this.overrideDefensiveStat = Json.str(move["overrideDefensiveStat"]);
            this.overrideOffensivePokemon = Json.str(move["overrideOffensivePokemon"]);
            this.overrideDefensivePokemon = Json.str(move["overrideDefensivePokemon"]);
            this.category = Json.str(move["category"]);
            this.recoil = Json.numbers(move["recoil"]);
            this.hasCrashDamage = Json.@bool(move["hasCrashDamage"]);
            this.mindBlownRecoil = Json.@bool(move["mindBlownRecoil"]);
            this.struggleRecoil = Json.@bool(move["struggleRecoil"]);
            if (move["self"] != null)
            {
                this.self = new I.SelfOrSecondaryEffect { boosts = Json.partialStats(move["self"]!["boosts"]) };
            }
            var multihit = move["multihit"];
            if (multihit is JsonArray) this.multihit = Json.numbers(multihit);
            else if (multihit != null) this.multihit = multihit.GetValue<double>();
            this.multiaccuracy = Json.@bool(move["multiaccuracy"]);
            this.drain = Json.numbers(move["drain"]);
            this.willCrit = Json.@bool(move["willCrit"]);
            this.priority = Json.num(move["priority"]);
            var flags = move["flags"]!.AsObject();
            this.flags = new I.MoveFlags
            {
                contact = Json.num(flags["contact"]),
                bite = Json.num(flags["bite"]),
                sound = Json.num(flags["sound"]),
                punch = Json.num(flags["punch"]),
                bullet = Json.num(flags["bullet"]),
                pulse = Json.num(flags["pulse"]),
                slicing = Json.num(flags["slicing"]),
                wind = Json.num(flags["wind"]),
            };
            this.breaksProtect = Json.@bool(move["breaksProtect"]);
            this.target = Json.str(move["target"]);
            this.ignoreDefensive = Json.@bool(move["ignoreDefensive"]);
            this.secondaries = Json.@bool(move["secondaries"]);
            this.isZ = Json.@bool(move["isZ"]);
            if (move["zMove"] != null)
            {
                this.zMove = new I.MoveZMove { basePower = Json.num(move["zMove"]!["basePower"]) };
            }
            this.isMax = Json.@bool(move["isMax"]);
            if (move["maxMove"] != null)
            {
                this.maxMove = new I.MoveMaxMove { basePower = Json.num(move["maxMove"]!["basePower"])!.Value };
            }
        }
    }

    private sealed class Species : I.Species
    {
        private readonly JsonObject node;

        public Species(JsonObject node)
        {
            this.node = node;
        }

        public I.Specie? get(string name)
        {
            return this.Where(s => s.id == name).FirstOrDefault();
        }

        public IEnumerator<I.Specie> GetEnumerator()
        {
            foreach (var entry in Json.need(node, "species"))
            {
                yield return new Specie(entry!.AsObject());
            }
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class Specie : I.Specie
    {
        public string kind { get; }
        public string id { get; }
        public string name { get; }
        public string[] types { get; }
        public I.StatsTable baseStats { get; }
        public double weightkg { get; }
        public string? gender { get; }
        public bool? nfe { get; }
        public string[]? abilities { get; }
        public string? canGigantamax { get; }
        public string[]? otherFormes { get; }
        public string? baseSpecies { get; }

        public Specie(JsonObject species)
        {
            this.kind = "Species";
            this.id = Json.str(species["id"])!;
            this.name = Json.str(species["name"])!;
            this.types = Json.strings(species["types"])!;
            var bs = species["baseStats"]!.AsObject();
            this.baseStats = new I.StatsTable
            {
                hp = Json.num(bs["hp"])!.Value,
                atk = Json.num(bs["atk"])!.Value,
                def = Json.num(bs["def"])!.Value,
                spa = Json.num(bs["spa"])!.Value,
                spd = Json.num(bs["spd"])!.Value,
                spe = Json.num(bs["spe"])!.Value,
            };
            this.weightkg = Json.num(species["weightkg"])!.Value;
            this.gender = Json.str(species["gender"]);
            this.nfe = Json.@bool(species["nfe"]);
            if (species["abilities"] != null) this.abilities = [Json.str(species["abilities"]!["0"])!];
            this.canGigantamax = Json.str(species["canGigantamax"]);
            this.otherFormes = Json.strings(species["otherFormes"]);
            this.baseSpecies = Json.str(species["baseSpecies"]);
        }
    }

    private sealed class Types : I.Types
    {
        private readonly Dictionary<string, I.Type> byID;

        public Types(JsonObject node)
        {
            this.byID = [];
            foreach (var entry in Json.need(node, "types"))
            {
                var type = new Type(entry!.AsObject());
                this.byID[type.id] = type;
            }
        }

        public I.Type? get(string name)
        {
            // toID('???') => '', as do many other things, but returning the '???' type seems appropriate :)
            return this.byID.GetValueOrDefault(toID(name));
        }

        public IEnumerator<I.Type> GetEnumerator() => this.byID.Values.GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class Type : I.Type
    {
        public string kind { get; }
        public string id { get; }
        public string name { get; }
        public IReadOnlyDictionary<string, double> effectiveness { get; }

        public Type(JsonObject type)
        {
            this.kind = "Type";
            this.id = Json.str(type["id"])!;
            this.name = Json.str(type["name"])!;
            var effectiveness = new OrderedDictionary<string, double>();
            foreach (var (key, value) in type["effectiveness"]!.AsObject())
            {
                effectiveness[key] = value!.GetValue<double>();
            }
            this.effectiveness = effectiveness;
        }
    }

    private sealed class Natures : I.Natures
    {
        private readonly List<I.Nature> list;

        public Natures(JsonObject node)
        {
            list = Json.need(node, "natures").Select(n => (I.Nature)new Nature(n!.AsObject())).ToList();
        }

        public I.Nature? get(string name)
        {
            return list.Where(n => n.id == name).FirstOrDefault();
        }

        public IEnumerator<I.Nature> GetEnumerator() => list.GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class Nature : I.Nature
    {
        public string kind { get; }
        public string id { get; }
        public string name { get; }
        public string? plus { get; }
        public string? minus { get; }

        public Nature(JsonObject nature)
        {
            this.kind = "Nature";
            this.id = Json.str(nature["id"])!;
            this.name = Json.str(nature["name"])!;
            this.plus = Json.str(nature["plus"]);
            this.minus = Json.str(nature["minus"]);
        }
    }
}
