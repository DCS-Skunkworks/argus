using System.Reflection;
using Xunit.v3;

namespace ArgusTests;

public class SkipInCiAttribute : BeforeAfterTestAttribute
{
    private readonly bool _isCi =
        bool.TryParse(Environment.GetEnvironmentVariable("CI"), out var isCi) && isCi;

    public override void Before(MethodInfo methodUnderTest, IXunitTest test)
    {
        Assert.SkipWhen(_isCi, "Skipped in CI");

        base.Before(methodUnderTest, test);
    }
}
