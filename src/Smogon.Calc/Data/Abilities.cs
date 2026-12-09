using System.Collections;
using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Util;

namespace Smogon.Calc.Data;

public partial class Abilities : I.Abilities
{
    public static readonly string[][] ABILITIES = buildABILITIES();

    private readonly int gen;

    public Abilities(int gen)
    {
        this.gen = gen;
    }

    public I.Ability? get(string id)
    {
        return ABILITIES_BY_ID[this.gen].GetValueOrDefault(id);
    }

    public IEnumerator<I.Ability> GetEnumerator()
    {
        foreach (var id in ABILITIES_BY_ID[this.gen].Keys)
        {
            yield return this.get(id)!;
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private sealed class Ability : I.Ability
    {
        public string kind { get; }
        public string id { get; }
        public string name { get; }

        public Ability(string name)
        {
            this.kind = "Ability";
            this.id = toID(name);
            this.name = name;
        }
    }

    private static readonly List<OrderedDictionary<string, Ability>> ABILITIES_BY_ID = new();

    static Abilities()
    {
        foreach (var abilities in ABILITIES)
        {
            var map = new OrderedDictionary<string, Ability>();
            foreach (var ability in abilities)
            {
                var a = new Ability(ability);
                map[a.id] = a;
            }
            ABILITIES_BY_ID.Add(map);
        }
    }
}
