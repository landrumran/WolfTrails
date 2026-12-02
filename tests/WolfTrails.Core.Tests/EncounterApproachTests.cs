using WolfTrails.Core;
using Xunit;

namespace WolfTrails.Core.Tests;

public class EncounterApproachTests
{
    [Fact]
    public void ApproachCountsDownAndRetriesWithoutChangingItsBudget()
    {
        var approach = new EncounterApproach(14, 1);
        Assert.Equal(22, approach.DurationSeconds);
        Assert.False(approach.Advance(5));
        Assert.Equal(17, approach.RemainingSeconds);
        Assert.True(approach.Advance(30));
        Assert.Equal(0, approach.FractionRemaining);
        approach.Retry();
        Assert.Equal(22, approach.RemainingSeconds);
        Assert.Equal(1, approach.FractionRemaining);
    }

    [Fact]
    public void HigherLevelsApproachFasterAndLongerPromptsAllowMoreTime()
    {
        Assert.True(new EncounterApproach(14, 5).DurationSeconds < new EncounterApproach(14, 1).DurationSeconds);
        Assert.True(new EncounterApproach(20, 1).DurationSeconds > new EncounterApproach(14, 1).DurationSeconds);
        Assert.Equal(new EncounterApproach(14, 10).DurationSeconds, new EncounterApproach(14, 100).DurationSeconds);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidElapsedTimeIsRejected(double seconds)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new EncounterApproach(14, 1).Advance(seconds));
}
