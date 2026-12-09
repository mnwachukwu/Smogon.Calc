using I = Smogon.Calc.Data.Interface;
using static Smogon.Calc.Desc;

namespace Smogon.Calc;

public sealed class Damage
{
    private readonly double? numberValue;
    private readonly double[]? arrayValue;
    private readonly double[][]? matrixValue;

    private Damage(double number)
    {
        this.numberValue = number;
    }

    private Damage(double[] array)
    {
        this.arrayValue = array;
    }

    private Damage(double[][] matrix)
    {
        this.matrixValue = matrix;
    }

    public bool isNumber => this.numberValue != null;
    public bool isArray => this.arrayValue != null;
    public bool isMatrix => this.matrixValue != null;

    public double number => this.numberValue ?? throw new InvalidOperationException("Damage is not a number");
    public double[] array => this.arrayValue ?? throw new InvalidOperationException("Damage is not an array");
    public double[][] matrix => this.matrixValue ?? throw new InvalidOperationException("Damage is not a matrix");

    public int length
    {
        get
        {
            if (this.arrayValue != null) return this.arrayValue.Length;
            if (this.matrixValue != null) return this.matrixValue.Length;
            throw new InvalidOperationException("Damage is a number");
        }
    }

    public static implicit operator Damage(double number)
    {
        return new Damage(number);
    }

    public static implicit operator Damage(double[] array)
    {
        return new Damage(array);
    }

    public static implicit operator Damage(double[][] matrix)
    {
        return new Damage(matrix);
    }

    public override string ToString()
    {
        if (this.numberValue != null) return JS.str(this.numberValue.Value);
        if (this.arrayValue != null) return "[" + string.Join(",", this.arrayValue.Select(x => JS.str(x))) + "]";
        return "[" + string.Join(",", this.matrixValue!.Select(row => "[" + string.Join(",", row.Select(x => JS.str(x))) + "]")) + "]";
    }
}

public class Result
{
    public I.Generation gen { get; set; }
    public Pokemon attacker { get; set; }
    public Pokemon defender { get; set; }
    public Move move { get; set; }
    public Field field { get; set; }
    public Damage damage { get; set; }
    public RawDesc rawDesc { get; set; }

    public Result(
        I.Generation gen,
        Pokemon attacker,
        Pokemon defender,
        Move move,
        Field field,
        Damage damage,
        RawDesc rawDesc
    )
    {
        this.gen = gen;
        this.attacker = attacker;
        this.defender = defender;
        this.move = move;
        this.field = field;
        this.damage = damage;
        this.rawDesc = rawDesc;
    }

    /* get */ public string desc()
    {
        return this.fullDesc();
    }

    public double[] range()
    {
        var (min, max) = damageRange(this.damage);
        return [min, max];
    }

    public string fullDesc(string notation = "%", bool err = true)
    {
        return display(
            this.gen,
            this.attacker,
            this.defender,
            this.move,
            this.field,
            this.damage,
            this.rawDesc,
            notation,
            err
        );
    }

    public string moveDesc(string notation = "%")
    {
        return displayMove(this.gen, this.attacker, this.defender, this.move, this.damage, notation);
    }

    public (double[] recovery, string text) recovery(string notation = "%")
    {
        return getRecovery(this.gen, this.attacker, this.defender, this.move, this.damage, notation);
    }

    public (Damage recoil, string text) recoil(string notation = "%")
    {
        return getRecoil(this.gen, this.attacker, this.defender, this.move, this.damage, notation);
    }

    public (double? chance, double n, string text) kochance(bool err = true)
    {
        return getKOChance(
            this.gen,
            this.attacker,
            this.defender,
            this.move,
            this.field,
            this.damage,
            err
        );
    }

    public static double[] damageRange(Damage damage)
    {
        var range = multiDamageRange(damage);
        if (range.isArray) return range.array;
        var d = range.matrix;
        double[] summedRange = [0, 0];
        for (var i = 0; i < d[0].Length; i++)
        {
            summedRange[0] += d[0][i];
            summedRange[1] += d[1][i];
        }
        return summedRange;
    }

    public static Damage multiDamageRange(Damage damage)
    {
        // Fixed Damage
        if (damage.isNumber) return new double[] { damage.number, damage.number };
        // Multihit Damage
        if (damage.isMatrix)
        {
            var ranges = new List<double>[] { new(), new() };
            foreach (var damageList in damage.matrix)
            {
                ranges[0].Add(damageList[0]);
                ranges[1].Add(damageList[damageList.Length - 1]);
            }
            return new double[][] { ranges[0].ToArray(), ranges[1].ToArray() };
        }
        var d = damage.array;
        // Fixed Multihit
        if (d.Length < 16)
        {
            return new double[][] { d, d };
        }
        // Standard Damage
        return new double[] { d[0], d[d.Length - 1] };
    }
}
