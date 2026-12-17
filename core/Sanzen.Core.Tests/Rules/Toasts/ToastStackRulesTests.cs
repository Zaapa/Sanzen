using Sanzen.Core.Rules.Toasts;
using Xunit;

namespace Sanzen.Core.Tests.Rules.Toasts;

public sealed class ToastStackRulesTests
{
    [Theory]
    [InlineData(0, 4, 0, 0)]
    [InlineData(3, 4, 3, 0)]
    [InlineData(4, 4, 4, 0)]
    public void Plan_FitsInTheStack_ShowsEveryOne(int total, int most, int shown, int hidden) =>
        Assert.Equal(new ToastPlan(shown, hidden), ToastStackRules.Plan(total, most));

    [Theory]
    [InlineData(5, 4, 3, 2)]
    [InlineData(9, 4, 3, 6)]
    [InlineData(2, 1, 0, 2)]
    public void Plan_TooMany_LeavesOneLineForTheSummary(int total, int most, int shown, int hidden)
    {
        var plan = ToastStackRules.Plan(total, most);

        Assert.Equal(new ToastPlan(shown, hidden), plan);
        Assert.True(plan.Shown + (plan.Hidden > 0 ? 1 : 0) <= most);
    }

    [Fact]
    public void Plan_NoRoomAtAll_IsRefused() => Assert.Throws<ArgumentOutOfRangeException>(() => ToastStackRules.Plan(3, 0));
}
