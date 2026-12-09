using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Mechanics.Champions;
using static Smogon.Calc.Mechanics.Gen12;
using static Smogon.Calc.Mechanics.Gen3;
using static Smogon.Calc.Mechanics.Gen4;
using static Smogon.Calc.Mechanics.Gen56;
using static Smogon.Calc.Mechanics.Gen789;

namespace Smogon.Calc;

public static class Calc
{
    private static readonly Func<I.Generation, Pokemon, Pokemon, Move, Field, Result>[] MECHANICS =
    [
        calculateChampions,
        calculateRBYGSC,
        calculateRBYGSC,
        calculateADV,
        calculateDPP,
        calculateBWXY,
        calculateBWXY,
        calculateSMSSSV,
        calculateSMSSSV,
        calculateSMSSSV,
    ];

    public static Result calculate(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field? field = null
    )
    {
        return MECHANICS[gen.num](
            gen,
            attacker.clone(),
            defender.clone(),
            move.clone(),
            field != null ? field.clone() : new Field()
        );
    }
}
