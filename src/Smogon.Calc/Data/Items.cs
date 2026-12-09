using System.Collections;
using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Util;

namespace Smogon.Calc.Data;

public partial class Items : I.Items
{
    private static readonly OrderedDictionary<string, (string t, double p)> BERRIES = buildBERRIES();

    public static readonly OrderedDictionary<string, OrderedDictionary<string, string>> MEGA_STONES = buildMEGA_STONES();

    public static readonly string[][] ITEMS = buildITEMS();

    private readonly int gen;

    public Items(int gen)
    {
        this.gen = gen;
    }

    public I.Item? get(string id)
    {
        return ITEMS_BY_ID[this.gen].GetValueOrDefault(id);
    }

    public IEnumerator<I.Item> GetEnumerator()
    {
        foreach (var id in ITEMS_BY_ID[this.gen].Keys)
        {
            yield return this.get(id)!;
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private sealed class Item : I.Item
    {
        public string kind { get; }
        public string id { get; }
        public string name { get; }
        public IReadOnlyDictionary<string, string>? megaStone { get; }
        public bool? isBerry { get; }
        public I.ItemNaturalGift? naturalGift { get; }

        public Item(string name, int gen)
        {
            this.kind = "Item";
            this.id = toID(name);
            this.name = name;
            this.megaStone = MEGA_STONES.GetValueOrDefault(name);
            if (BERRIES.TryGetValue(name, out var berry))
            {
                this.isBerry = true;
                this.naturalGift = new I.ItemNaturalGift
                {
                    basePower = gen < 6 ? berry.p - 20 : berry.p,
                    type = berry.t,
                };
            }
        }
    }

    private static readonly List<OrderedDictionary<string, Item>> ITEMS_BY_ID = new();

    static Items()
    {
        var gen = 0;
        foreach (var items in ITEMS)
        {
            var map = new OrderedDictionary<string, Item>();
            foreach (var item in items)
            {
                var i = new Item(item, gen);
                map[i.id] = i;
            }
            ITEMS_BY_ID.Add(map);
            gen++;
        }
    }
}
