using System.Collections;
using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Util;

namespace Smogon.Calc.Data;

public sealed class SpeciesDataBs
{
    public double hp { get; set; }
    public double at { get; set; }
    public double df { get; set; }
    public double? sa { get; set; }
    public double? sd { get; set; }
    public double? sl { get; set; }
    public double sp { get; set; }
}

public sealed class SpeciesData
{
    public string[] types { get; set; } = null!;
    // TODO: replace with baseStats
    public SpeciesDataBs bs { get; set; } = null!;
    public double weightkg { get; set; }
    public string? gender { get; set; }
    public bool? nfe { get; set; }
    public string[]? abilities { get; set; }
    public string? canGigantamax { get; set; }
    public string[]? otherFormes { get; set; }
    public string? baseSpecies { get; set; }
}

public partial class Species : I.Species
{
    public static readonly OrderedDictionary<string, SpeciesData>[] SPECIES = buildSPECIES();

    private readonly int gen;

    public Species(int gen)
    {
        this.gen = gen;
    }

    public I.Specie? get(string id)
    {
        return SPECIES_BY_ID[this.gen].GetValueOrDefault(id);
    }

    public IEnumerator<I.Specie> GetEnumerator()
    {
        foreach (var id in SPECIES_BY_ID[this.gen].Keys)
        {
            yield return this.get(id)!;
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private sealed class Specie : I.Specie
    {
        public string kind { get; }
        public string id { get; }
        public string name { get; }
        public string[] types { get; set; } = null!;
        public I.StatsTable baseStats { get; }
        public double weightkg { get; set; } // weight
        public string? gender { get; set; }
        public bool? nfe { get; set; }
        public string[]? abilities { get; set; }
        public string? canGigantamax { get; set; }
        public string[]? otherFormes { get; set; }
        public string? baseSpecies { get; set; }

        private static readonly HashSet<string> EXCLUDE = ["bs"];

        public Specie(string name, SpeciesData data)
        {
            this.kind = "Species";
            this.id = toID(name);
            this.name = name;

            var baseStats = new I.StatsTable();
            baseStats.hp = data.bs.hp;
            baseStats.atk = data.bs.at;
            baseStats.def = data.bs.df;
            baseStats.spa = (buildGen == 0 || buildGen >= 2 ? data.bs.sa : data.bs.sl) ?? double.NaN;
            baseStats.spd = (buildGen == 0 || buildGen >= 2 ? data.bs.sd : data.bs.sl) ?? double.NaN;
            baseStats.spe = data.bs.sp;
            this.baseStats = baseStats;
            assignWithout(this, data, Specie.EXCLUDE);
        }

        private static void assignWithout(Specie a, SpeciesData b, ISet<string> exclude)
        {
            if (b.types != null && !exclude.Contains("types")) a.types = b.types;
            if (!exclude.Contains("weightkg")) a.weightkg = b.weightkg;
            if (b.gender != null && !exclude.Contains("gender")) a.gender = b.gender;
            if (b.nfe != null && !exclude.Contains("nfe")) a.nfe = b.nfe;
            if (b.abilities != null && !exclude.Contains("abilities")) a.abilities = b.abilities;
            if (b.canGigantamax != null && !exclude.Contains("canGigantamax")) a.canGigantamax = b.canGigantamax;
            if (b.otherFormes != null && !exclude.Contains("otherFormes")) a.otherFormes = b.otherFormes;
            if (b.baseSpecies != null && !exclude.Contains("baseSpecies")) a.baseSpecies = b.baseSpecies;
        }
    }

    private static readonly List<OrderedDictionary<string, Specie>> SPECIES_BY_ID = new();

    private static int buildGen;

    static Species()
    {
        buildGen = 0;
        foreach (var species in SPECIES)
        {
            var map = new OrderedDictionary<string, Specie>();
            foreach (var specie in species.Keys)
            {
                if (buildGen >= 2 && JS.truthy(species[specie].bs.sl)) species[specie].bs.sl = null;
                var m = new Specie(specie, species[specie]);
                map[m.id] = m;
            }
            SPECIES_BY_ID.Add(map);
            buildGen++;
        }
    }
}
