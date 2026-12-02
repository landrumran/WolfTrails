using WolfTrails.Core;
using WolfTrails.Core.Progress;
using WolfTrails.Core.Scoring;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace WolfTrails.Core.Tests;

public class RecoveryTests
{
    [Fact]
    public void TimingStartsAtFirstAttemptAndExcludesPausedTime()
    {
        double time = 0;
        var scorer = new LessonScorer("a b", clock: () => time);
        time = 100; Assert.Equal(0, scorer.Snapshot().ActiveSeconds);
        scorer.Record('a'); time += 12; scorer.Record(' ');
        Assert.Equal(2, scorer.Snapshot().Wpm);
        scorer.Pause(); time += 90;
        Assert.Equal(2, scorer.Record('b').Position);
        scorer.Resume(); time += 6; var final = scorer.Record('b');
        Assert.True(final.Finished); Assert.Equal(18, final.ActiveSeconds);
        Assert.Equal(2, final.Wpm); Assert.Equal(3, final.Attempts);
        time += 60; Assert.Equal(18, scorer.Snapshot().ActiveSeconds);
    }

    [Fact]
    public void QuestKeysRoundTripAndSaveRecoversBackup()
    {
        var progress = new ChildProgress();
        progress.QuestBest[("Frozen Mountain", 3)] = new QuestBestResult(true, 150, .95, 19, 20);
        ProgressStore.Save(progress); ProgressStore.Save(progress);
        Assert.Equal(150, ProgressStore.LoadOrCreate().QuestBest[("Frozen Mountain", 3)].Points);
        File.WriteAllText(ProgressStore.PrimaryPath, "invalid");
        Assert.Equal(150, ProgressStore.LoadOrCreate().QuestBest[("Frozen Mountain", 3)].Points);
    }

    [Fact]
    public void QuestPromptsRespectRestrictionAndCoverShiftedSymbols()
    {
        string all = "";
        for (int i = 0; i < 500; i++)
        {
            Assert.All(QuestTextGenerator.GenerateFor(QuestKind.Rival, i, "fj "), c => Assert.Contains(c, "fj "));
            all += QuestTextGenerator.GenerateFor(QuestKind.Rival, i);
        }
        Assert.Contains('+', all); Assert.Contains('{', all); Assert.Contains('A', all);
    }
    [Fact]
    public void ProfilesAreIsolatedAndResetKeepsOtherAdventurers()
    {
        var first = ProgressStore.CreateProfile("Avery");
        var second = ProgressStore.CreateProfile("Robin");
        first.CompletedLessons[1] = new LessonResult(1, DateTime.Now, 1, 10, 40, 40);
        first.QuestBest[("First Pawprints", 1)] = new QuestBestResult(true, 100, 1, 10, 10);
        ProgressStore.Save(first); ProgressStore.Save(second);
        Assert.Single(ProgressStore.LoadProfile(first.ProfileId).CompletedLessons);
        Assert.Empty(ProgressStore.LoadProfile(second.ProfileId).CompletedLessons);
        ProgressStore.Reset(first);
        Assert.Empty(ProgressStore.LoadProfile(first.ProfileId).CompletedLessons);
        Assert.Empty(ProgressStore.LoadProfile(first.ProfileId).QuestBest);
        File.WriteAllText(ProgressStore.PathFor(first.ProfileId), "broken");
        Assert.Empty(ProgressStore.LoadProfile(first.ProfileId).CompletedLessons);
        Assert.Equal("Robin", ProgressStore.LoadProfile(second.ProfileId).Name);
        Assert.Throws<ArgumentException>(() => ProgressStore.CreateProfile(" "));
        Assert.Throws<ArgumentException>(() => ProgressStore.PathFor("../outside"));
    }

    [Fact]
    public void EveryRegionQuestUsesOnlyIntroducedKeys()
    {
        foreach (var region in CurriculumData.All.Select(l => l.Region).Distinct())
        {
            string keys = QuestTextGenerator.KeysForRegion(region)!;
            foreach (var kind in Enum.GetValues<QuestKind>())
                for (int seed = 0; seed < 100; seed++)
                    Assert.All(QuestTextGenerator.GenerateFor(kind, seed, keys), c => Assert.Contains(c, keys));
        }
        Assert.DoesNotContain('A', QuestTextGenerator.KeysForRegion("First Pawprints")!);
        Assert.DoesNotContain('+', QuestTextGenerator.KeysForRegion("First Pawprints")!);
    }

    [Fact]
    public void LongerTrailPromptsHaveExactLengthAndUseOnlyLearnedKeys()
    {
        foreach (string region in CurriculumData.All.Select(l => l.Region).Distinct())
            foreach (var kind in Enum.GetValues<QuestKind>())
                foreach (int length in new[] { 14, 18, 26 })
                {
                    var keys = QuestTextGenerator.KeysForRegion(region)!;
                    string prompt = QuestTextGenerator.GenerateTrailPrompt(kind, 42, keys, length);
                    Assert.Equal(length, prompt.Length);
                    Assert.All(prompt, c => Assert.Contains(c, keys));
                }
    }

}
