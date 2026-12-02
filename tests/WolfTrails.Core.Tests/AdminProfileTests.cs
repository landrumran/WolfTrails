using WolfTrails.Core.Progress;
using Xunit;

namespace WolfTrails.Core.Tests;

public class AdminProfileTests
{
    [Theory]
    [InlineData("ADMIN", true)]
    [InlineData("admin", true)]
    [InlineData(" Admin ", true)]
    [InlineData("ADMIN2", false)]
    [InlineData("Administrator", false)]
    [InlineData("Learner", false)]
    [InlineData("", false)]
    public void OnlyTheExactAdminNameEnablesTestAccess(string name, bool expected)
        => Assert.Equal(expected, new ChildProgress { Name = name }.IsTestProfile);

    [Fact]
    public void TestAccessSurvivesSaveAndResetWithoutFabricatingProgress()
    {
        var ordinary = ProgressStore.CreateProfile("Ordinary test learner");
        var admin = ProgressStore.CreateProfile("ADMIN");
        var loaded = ProgressStore.LoadProfile(admin.ProfileId);
        Assert.True(loaded.IsTestProfile);
        Assert.Empty(loaded.CompletedLessons);
        Assert.Empty(loaded.EarnedBadges);
        Assert.Empty(loaded.QuestBest);
        Assert.DoesNotContain("IsTestProfile", File.ReadAllText(ProgressStore.PathFor(admin.ProfileId)));
        ProgressStore.Reset(loaded);
        Assert.True(ProgressStore.LoadProfile(admin.ProfileId).IsTestProfile);
        Assert.False(ProgressStore.LoadProfile(ordinary.ProfileId).IsTestProfile);
        Assert.Empty(ProgressStore.LoadProfile(ordinary.ProfileId).CompletedLessons);
    }
}
