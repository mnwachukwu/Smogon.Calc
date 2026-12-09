using System.Collections;
using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Util;

namespace Smogon.Calc.Data;

public partial class Types : I.Types
{
    public static readonly OrderedDictionary<string, OrderedDictionary<string, double>>[] TYPE_CHART = buildTYPE_CHART();

    private readonly int gen;

    public Types(int gen)
    {
        this.gen = gen;
    }

    public I.Type? get(string id)
    {
        // toID('???') => '', as do many other things, but returning the '???' type seems appropriate :)
        return TYPES_BY_ID[this.gen].GetValueOrDefault(id);
    }

    public IEnumerator<I.Type> GetEnumerator()
    {
        foreach (var id in TYPES_BY_ID[this.gen].Keys)
        {
            yield return this.get(id)!;
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private sealed class Type : I.Type
    {
        public string kind { get; }
        public string id { get; }
        public string name { get; }
        public IReadOnlyDictionary<string, double> effectiveness { get; }

        public Type(string name, OrderedDictionary<string, double> effectiveness)
        {
            this.kind = "Type";
            this.id = toID(name);
            this.name = name;
            this.effectiveness = effectiveness;
        }
    }

    private static readonly List<OrderedDictionary<string, Type>> TYPES_BY_ID = new();

    static Types()
    {
        foreach (var typeChart in TYPE_CHART)
        {
            var map = new OrderedDictionary<string, Type>();
            foreach (var type in typeChart.Keys)
            {
                var t = new Type(type, new OrderedDictionary<string, double>(typeChart[type]));
                map[t.id] = t;
            }
            TYPES_BY_ID.Add(map);
        }
    }
}
