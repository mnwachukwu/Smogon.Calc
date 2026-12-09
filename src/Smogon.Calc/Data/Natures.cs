using System.Collections;
using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Util;

namespace Smogon.Calc.Data;

public partial class Natures : I.Natures
{
    public static readonly OrderedDictionary<string, string[]> NATURES = buildNATURES();

    public I.Nature? get(string id)
    {
        return NATURES_BY_ID.GetValueOrDefault(id);
    }

    public IEnumerator<I.Nature> GetEnumerator()
    {
        foreach (var id in NATURES_BY_ID.Keys)
        {
            yield return this.get(id)!;
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private sealed class Nature : I.Nature
    {
        public string kind { get; }
        public string id { get; }
        public string name { get; }
        public string? plus { get; }
        public string? minus { get; }

        public Nature(string name, string[] stats)
        {
            var (plus, minus) = stats;
            this.kind = "Nature";
            this.id = toID(name);
            this.name = name;
            this.plus = plus;
            this.minus = minus;
        }
    }

    private static readonly OrderedDictionary<string, Nature> NATURES_BY_ID = new();

    static Natures()
    {
        foreach (var nature in NATURES.Keys)
        {
            var n = new Nature(nature, NATURES[nature]);
            NATURES_BY_ID[n.id] = n;
        }
    }
}
