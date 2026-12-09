using NUnit.Framework;
using static Smogon.Calc.Tests.Jest;

namespace Smogon.Calc.Tests;

[TestFixture]
public sealed class MoveTest
{
    [TestCaseSource(nameof(cases))]
    public void run(Action body) => body();

    private static IEnumerable<TestCaseData> cases() => collect(register);

    private static void register()
    {
        describe("Move", () =>
        {
            test("clone", () =>
            {
                var m = new Move(7, "Blizzard", new() { useZ = true });
                expect(m.name).toBe("Subzero Slammer");
                expect(m.bp).toBe(185);

                var clone = m.clone();
                expect(clone.name).toBe("Subzero Slammer");
                expect(clone.bp).toBe(185);
            });
        });
    }
}
