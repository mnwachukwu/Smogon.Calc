using NUnit.Framework;
using static Smogon.Calc.Tests.Jest;
using static Smogon.Calc.Util;

namespace Smogon.Calc.Tests;

[TestFixture]
public sealed class UtilsTest
{
    [TestCaseSource(nameof(cases))]
    public void run(Action body) => body();

    private static IEnumerable<TestCaseData> cases() => collect(register);

    private static void register()
    {
        describe("util", () =>
        {
            test("extend", () =>
            {
                var obj1 = new OrderedDictionary<string, object?>
                {
                    ["a"] = 1.0,
                    ["b"] = new OrderedDictionary<string, object?> { ["c"] = 2.0 },
                    ["d"] = new OrderedDictionary<string, object?> { ["e"] = 3.0 },
                    ["f"] = 4.0,
                };
                var obj2 = new OrderedDictionary<string, object?>
                {
                    ["a"] = 2.0,
                    ["b"] = new OrderedDictionary<string, object?> { ["c"] = 3.0 },
                    ["d"] = 4.0,
                    ["e"] = new OrderedDictionary<string, object?> { ["f"] = 5.0 },
                };

                expect(extend(true, new OrderedDictionary<string, object?>(), obj1)).toEqual(obj1);
                expect(extend(true, new OrderedDictionary<string, object?>(), obj1, obj2)).toEqual(
                    new OrderedDictionary<string, object?>
                    {
                        ["a"] = 2.0,
                        ["b"] = new OrderedDictionary<string, object?> { ["c"] = 3.0 },
                        ["d"] = 4.0,
                        ["e"] = new OrderedDictionary<string, object?> { ["f"] = 5.0 },
                        ["f"] = 4.0,
                    }
                );
                expect(extend(true, new OrderedDictionary<string, object?>(), obj2, obj1)).toEqual(
                    new OrderedDictionary<string, object?>
                    {
                        ["a"] = 1.0,
                        ["b"] = new OrderedDictionary<string, object?> { ["c"] = 2.0 },
                        ["d"] = new OrderedDictionary<string, object?> { ["e"] = 3.0 },
                        ["e"] = new OrderedDictionary<string, object?> { ["f"] = 5.0 },
                        ["f"] = 4.0,
                    }
                );
            });

            test("toID converts Flabébé to flabebe", () =>
            {
                expect(toID("Flabébé")).toBe("flabebe");
            });
        });
    }
}
