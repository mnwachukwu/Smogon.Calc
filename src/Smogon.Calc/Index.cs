// When using this library in the browser, a bundler like Webpack should be
// used to encapsulate the various interdependencies between internal packages.
// However, if you are requiring contents of this package in HTML <script>
// tags, the following loading order is required:
//
//   - util.js
//   - stats.js
//
//   - data/species.js
//   - data/types.js
//   - data/natures.js
//   - data/abilities.js
//   - data/moves.js
//   - data/items.js
//   - data/index.js
//
//   - pokemon.js
//   - field.js
//   - move.js
//   - items.js
//
//   - mechanics/util.js
//   - mechanics/gen789.js
//   - mechanics/gen56.js
//   - mechanics/gen4.js
//   - mechanics/gen3.js
//   - mechanics/gen12.js
//
//   - calc.js
//   - desc.js
//   - result.js
//
//   - adaptable.js
//   - index.js
//
// Furthermore, before anything is loaded, the following is required:
//
// <script type="text/javascript">
//		var calc = exports = {};
//		function require() { return exports; };
//	</script>

// If we're not being used as a module we're just going to rely on globals and
// that the correct loading order being followed.

using Generations = Smogon.Calc.Data.Generations;
using I = Smogon.Calc.Data.Interface;

namespace Smogon.Calc;

public static class Index
{
    public static Result calculate(
        int gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field? field = null
    )
    {
        return Calc.calculate(
            Generations.get(gen),
            attacker,
            defender,
            move,
            field
        );
    }

    public static Result calculate(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field? field = null
    )
    {
        return Calc.calculate(
            gen,
            attacker,
            defender,
            move,
            field
        );
    }

    public static double calcStat(
        int gen,
        string stat,
        double @base,
        double iv,
        double ev,
        double level,
        string? nature = null
    )
    {
        return Stats.calcStat(
            Generations.get(gen),
            stat == "spc" ? "spa" : stat,
            @base,
            iv,
            ev,
            level,
            nature
        );
    }

    public static double calcStat(
        I.Generation gen,
        string stat,
        double @base,
        double iv,
        double ev,
        double level,
        string? nature = null
    )
    {
        return Stats.calcStat(
            gen,
            stat == "spc" ? "spa" : stat,
            @base,
            iv,
            ev,
            level,
            nature
        );
    }
}

public partial class Move
{
    public Move(int gen, string name, State.Move? options = null)
        : this(Generations.get(gen), name, options)
    {
    }
}

public partial class Pokemon
{
    public Pokemon(int gen, string name, State.Pokemon? options = null)
        : this(Generations.get(gen), name, options)
    {
    }

    public static string getForme(
        int gen,
        string speciesName,
        string? item = null,
        string? moveName = null
    )
    {
        return getForme(
            Generations.get(gen),
            speciesName,
            item,
            moveName
        );
    }
}
