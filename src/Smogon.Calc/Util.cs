using System.Globalization;
using System.Text.RegularExpressions;
using I = Smogon.Calc.Data.Interface;

namespace Smogon.Calc;

public static class Util
{
    private static readonly Regex nonAlphanumeric = new("[^a-z0-9]+");

    public static string toID(string? text)
    {
        var lcase = JS.str(text).ToLowerInvariant();
        if (lcase == "flabébé")
        {
            return "flabebe";
        }
        return nonAlphanumeric.Replace(lcase, "");
    }

    public static void error(bool err, string msg)
    {
        if (err)
        {
            throw new InvalidOperationException(msg);
        }
        else
        {
            Console.WriteLine(msg);
        }
    }

    public static void assignWithout(
        IDictionary<string, object?> a, IDictionary<string, object?> b, ISet<string> exclude
    )
    {
        foreach (var key in b.Keys)
        {
            if (!exclude.Contains(key))
            {
                a[key] = b[key];
            }
        }
    }

    // jQuery JavaScript Library v2.0.3
    // Copyright 2005, 2013 jQuery Foundation, Inc. and other contributors
    private static bool isFunction(object? obj)
    {
        return getType(obj) == "function";
    }

    private static bool isWindow(object? obj)
    {
        return false;
    }

    private static string getType(object? obj)
    {
        if (obj == null)
        {
            return "null";
        }
        return obj switch
        {
            bool => "boolean",
            double or float or decimal or int or uint or long or ulong or short or ushort or byte or sbyte => "number",
            string => "string",
            Delegate => "function",
            IList<object?> => "array",
            DateTime or DateTimeOffset => "date",
            Regex => "regexp",
            Exception => "error",
            _ => "object",
        };
    }

    private static bool isPlainObject(object? obj)
    {
        if (getType(obj) != "object" || isWindow(obj))
        {
            return false;
        }

        return obj is IDictionary<string, object?>;
    }

    private static object? orEmpty(object? value)
    {
        return value switch
        {
            null or false or "" or 0d or double.NaN => new OrderedDictionary<string, object?>(),
            _ => value,
        };
    }

    private static IEnumerable<string> namesOf(object? obj)
    {
        if (obj is IDictionary<string, object?> dictionary)
        {
            return dictionary.Keys.ToArray();
        }
        if (obj is IList<object?> list)
        {
            return Enumerable.Range(0, list.Count).Select(i => JS.str(i)).ToArray();
        }
        return [];
    }

    private static object? getMember(object? obj, string name)
    {
        if (obj is IDictionary<string, object?> dictionary)
        {
            return dictionary.TryGetValue(name, out var value) ? value : null;
        }
        if (obj is IList<object?> list && int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out var index))
        {
            return index < list.Count ? list[index] : null;
        }
        return null;
    }

    private static void setMember(object? obj, string name, object? value)
    {
        if (obj is IDictionary<string, object?> dictionary)
        {
            dictionary[name] = value;
        }
        else if (obj is IList<object?> list && int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out var index))
        {
            while (list.Count <= index)
            {
                list.Add(null);
            }
            list[index] = value;
        }
        else
        {
            throw new InvalidOperationException("Cannot set property '" + name + "' of " + getType(obj));
        }
    }

    public static object? extend(params object?[] args)
    {
        object? options;
        object? src;
        object? copy;
        var copyIsArray = false;
        object? clone;
        var target = orEmpty(args.Length > 0 ? args[0] : null);
        var i = 1;
        var deep = false;
        var length = args.Length;

        if (target is bool)
        {
            deep = (bool)target;
            target = orEmpty(args.Length > 1 ? args[1] : null);
            i = 2;
        }

        if (getType(target) != "object" && getType(target) != "array" && !isFunction(target))
        {
            target = new OrderedDictionary<string, object?>();
        }

        if (length == i)
        {
            target = null;
            --i;
        }

        for (; i < length; i++)
        {
            if ((options = args[i]) != null)
            {
                foreach (var name in namesOf(options))
                {
                    src = getMember(target, name);
                    copy = getMember(options, name);

                    if (ReferenceEquals(target, copy))
                    {
                        continue;
                    }

                    if (deep && copy != null && (isPlainObject(copy) || (copyIsArray = copy is IList<object?>)))
                    {
                        if (copyIsArray)
                        {
                            copyIsArray = false;
                            clone = src is IList<object?> ? src : new List<object?>();
                        }
                        else
                        {
                            clone = src != null && isPlainObject(src) ? src : new OrderedDictionary<string, object?>();
                        }

                        setMember(target, name, extend(deep, clone, copy));
                    }
                    else if (copy != null)
                    {
                        setMember(target, name, copy);
                    }
                }
            }
        }

        return target;
    }

    public static I.PartialSpecie extend(bool deep, I.PartialSpecie target, I.Specie? source, I.PartialSpecie? overrides = null)
    {
        if (source != null)
        {
            assignSpecie(deep, target, source);
        }
        if (overrides != null)
        {
            assignSpecie(deep, target, overrides);
        }
        return target;
    }

    public static I.PartialMove extend(bool deep, I.PartialMove target, I.Move? source, I.PartialMove? overrides = null)
    {
        if (source != null)
        {
            assignMove(deep, target, source);
        }
        if (overrides != null)
        {
            assignMove(deep, target, overrides);
        }
        return target;
    }

    public static I.PartialStatsTable extend(bool deep, I.PartialStatsTable target, I.StatsTable source)
    {
        target.hp = source.hp;
        target.atk = source.atk;
        target.def = source.def;
        target.spa = source.spa;
        target.spd = source.spd;
        target.spe = source.spe;
        return target;
    }

    public static void assignWithout(I.PartialStatsTable a, I.PartialStatsTable b, ISet<string> exclude)
    {
        foreach (var key in b.keys())
        {
            if (!exclude.Contains(key))
            {
                a[key] = b[key];
            }
        }
    }

    private static void assignSpecie(bool deep, I.PartialSpecie target, I.Specie source)
    {
        var weightkg = source is I.PartialSpecie partialSource ? partialSource.weightkg : source.weightkg;

        if (source.kind != null) target.kind = source.kind;
        if (source.id != null) target.id = source.id;
        if (source.name != null) target.name = source.name;
        if (source.types != null) target.types = deep ? mergeArray(target.types, source.types) : source.types;
        if (source.baseStats != null) target.baseStats = deep ? source.baseStats with { } : source.baseStats;
        if (weightkg != null) target.weightkg = weightkg;
        if (source.gender != null) target.gender = source.gender;
        if (source.nfe != null) target.nfe = source.nfe;
        if (source.abilities != null) target.abilities = deep ? mergeArray(target.abilities, source.abilities) : source.abilities;
        if (source.canGigantamax != null) target.canGigantamax = source.canGigantamax;
        if (source.otherFormes != null) target.otherFormes = deep ? mergeArray(target.otherFormes, source.otherFormes) : source.otherFormes;
        if (source.baseSpecies != null) target.baseSpecies = source.baseSpecies;
    }

    private static void assignMove(bool deep, I.PartialMove target, I.Move source)
    {
        var basePower = source is I.PartialMove partialSource ? partialSource.basePower : source.basePower;

        if (source.kind != null) target.kind = source.kind;
        if (source.id != null) target.id = source.id;
        if (source.name != null) target.name = source.name;
        if (basePower != null) target.basePower = basePower;
        if (source.type != null) target.type = source.type;
        if (source.category != null) target.category = source.category;
        if (source.flags != null) target.flags = deep ? mergeFlags(target.flags, source.flags) : source.flags;
        if (source.secondaries != null) target.secondaries = source.secondaries;
        if (source.target != null) target.target = source.target;
        if (source.recoil != null) target.recoil = deep ? mergeArray(target.recoil, source.recoil) : source.recoil;
        if (source.hasCrashDamage != null) target.hasCrashDamage = source.hasCrashDamage;
        if (source.mindBlownRecoil != null) target.mindBlownRecoil = source.mindBlownRecoil;
        if (source.struggleRecoil != null) target.struggleRecoil = source.struggleRecoil;
        if (source.willCrit != null) target.willCrit = source.willCrit;
        if (source.drain != null) target.drain = deep ? mergeArray(target.drain, source.drain) : source.drain;
        if (source.priority != null) target.priority = source.priority;
        if (source.self != null) target.self = deep ? mergeSelf(target.self, source.self) : source.self;
        if (source.ignoreDefensive != null) target.ignoreDefensive = source.ignoreDefensive;
        if (source.overrideOffensiveStat != null) target.overrideOffensiveStat = source.overrideOffensiveStat;
        if (source.overrideDefensiveStat != null) target.overrideDefensiveStat = source.overrideDefensiveStat;
        if (source.overrideOffensivePokemon != null) target.overrideOffensivePokemon = source.overrideOffensivePokemon;
        if (source.overrideDefensivePokemon != null) target.overrideDefensivePokemon = source.overrideDefensivePokemon;
        if (source.breaksProtect != null) target.breaksProtect = source.breaksProtect;
        if (source.isZ != null) target.isZ = source.isZ;
        if (source.zMove != null) target.zMove = deep ? new I.MoveZMove { basePower = source.zMove.basePower ?? target.zMove?.basePower } : source.zMove;
        if (source.isMax != null) target.isMax = source.isMax;
        if (source.maxMove != null) target.maxMove = deep ? new I.MoveMaxMove { basePower = source.maxMove.basePower } : source.maxMove;
        if (source.multihit != null) target.multihit = deep ? mergeMultihit(target.multihit, source.multihit) : source.multihit;
        if (source.multiaccuracy != null) target.multiaccuracy = source.multiaccuracy;
    }

    private static T[] mergeArray<T>(T[]? target, T[] source)
    {
        var merged = new T[Math.Max(target?.Length ?? 0, source.Length)];
        for (var i = 0; i < merged.Length; i++)
        {
            merged[i] = i < source.Length ? source[i] : target![i];
        }
        return merged;
    }

    private static object mergeMultihit(object? target, object source)
    {
        if (source is double[] array)
        {
            return mergeArray(target as double[], array);
        }
        return source;
    }

    private static I.MoveFlags mergeFlags(I.MoveFlags? target, I.MoveFlags source)
    {
        return new I.MoveFlags
        {
            contact = source.contact ?? target?.contact,
            bite = source.bite ?? target?.bite,
            sound = source.sound ?? target?.sound,
            punch = source.punch ?? target?.punch,
            bullet = source.bullet ?? target?.bullet,
            pulse = source.pulse ?? target?.pulse,
            slicing = source.slicing ?? target?.slicing,
            wind = source.wind ?? target?.wind,
        };
    }

    private static I.SelfOrSecondaryEffect mergeSelf(I.SelfOrSecondaryEffect? target, I.SelfOrSecondaryEffect source)
    {
        return new I.SelfOrSecondaryEffect { boosts = mergeBoosts(target?.boosts, source.boosts) };
    }

    private static I.PartialStatsTable? mergeBoosts(I.PartialStatsTable? target, I.PartialStatsTable? source)
    {
        if (target == null && source == null)
        {
            return null;
        }
        var merged = target != null ? target with { } : new I.PartialStatsTable();
        if (source != null)
        {
            foreach (var key in source.keys())
            {
                merged[key] = source[key];
            }
        }
        return merged;
    }
}
