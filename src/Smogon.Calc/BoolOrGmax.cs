namespace Smogon.Calc;

public sealed class BoolOrGmax
{
    private static readonly BoolOrGmax trueValue = new(true, "true");
    private static readonly BoolOrGmax falseValue = new(false, "false");

    public static readonly BoolOrGmax gmax = new(true, "gmax");

    private readonly string text;

    private BoolOrGmax(bool truthy, string text)
    {
        this.truthy = truthy;
        this.text = text;
    }

    public bool truthy { get; }

    public static implicit operator BoolOrGmax(bool value)
    {
        return value ? trueValue : falseValue;
    }

    public override string ToString()
    {
        return text;
    }
}
