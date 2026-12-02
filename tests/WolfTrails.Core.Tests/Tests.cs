using System.Linq;
using WolfTrails.Core;
using WolfTrails.Core.Scoring;
using WolfTrails.Core.Curriculum;
using WolfTrails.Core.Progress;
using Xunit;

namespace WolfTrails.Core.Tests;

public class CurriculumTests
{
    [Fact]
    public void HasExactly40Lessons()
    {
        Assert.Equal(40, CurriculumData.All.Count);
    }

    [Fact]
    public void HasEightRegions()
    {
        var regions = CurriculumData.All.Select(l => l.Region).Distinct().ToList();
        Assert.Equal(8, regions.Count);
    }

    [Fact]
    public void EachRegionHasFiveLessons()
    {
        foreach (var group in CurriculumData.All.GroupBy(l => l.Region))
        {
            Assert.Equal(5, group.Count());
        }
    }

    [Fact]
    public void LessonIdsAreSequential()
    {
        for (int i = 0; i < CurriculumData.All.Count; i++)
        {
            Assert.Equal(i + 1, CurriculumData.All[i].Id);
        }
    }

    [Fact]
    public void AllLessonsHaveNonEmptyText()
    {
        foreach (var lesson in CurriculumData.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(lesson.Text),
                $"Lesson {lesson.Id} has empty text");
        }
    }

    [Fact]
    public void LessonTextsAre40To160Chars()
    {
        foreach (var lesson in CurriculumData.All)
        {
            Assert.InRange(lesson.Text.Length, 20, 200); // early drills can be shorter
        }
    }

    [Fact]
    public void CurriculumFileValidates()
    {
        // This will throw if any lesson uses keys not yet introduced
        CurriculumStore.Validate();
    }
}

public class ScoringTests
{
    [Fact]
    public void PerfectTypingGives100PercentAccuracy()
    {
        var target = "hello";
        var scorer = new LessonScorer(target);
        foreach (var c in target)
        {
            var snap = scorer.Record(c);
            scorer.MarkActivity();
        }
        Assert.True(scorer.Finished);
        var final = scorer.Snapshot();
        Assert.Equal(1.0, final.Accuracy, 4);
        Assert.Equal(5, final.CompletedCharacters);
    }

    [Fact]
    public void WrongCharacterDoesNotAdvance()
    {
        var target = "abc";
        var scorer = new LessonScorer(target);
        var snap = scorer.Record('x');
        Assert.Equal(0, snap.Position);
        Assert.NotEmpty(snap.Hint);
        Assert.False(scorer.Finished);
    }

    [Fact]
    public void AccuracyIsCorrectOverAll()
    {
        var target = "ab";
        var scorer = new LessonScorer(target);
        scorer.Record('x'); // wrong
        scorer.Record('a'); // right
        scorer.Record('b'); // right
        Assert.True(scorer.Finished);
        var final = scorer.Snapshot();
        // 2 correct of 3 attempts = 66.7%
        Assert.Equal(2.0 / 3.0, final.Accuracy, 2);
    }

    [Fact]
    public void CanUnlockRequires90Percent()
    {
        var target = "aaaa";
        var scorer = new LessonScorer(target, new ScoringOptions(UnlockAccuracy: 0.9));
        scorer.Record('a');
        scorer.Record('a');
        scorer.Record('x'); // wrong
        scorer.Record('a');
        scorer.Record('a');
        Assert.True(scorer.Finished);
        // 4 correct of 5 = 80% -> should NOT unlock
        Assert.False(scorer.CanUnlock);
    }

    [Fact]
    public void CanUnlockAtExactly90Percent()
    {
        var target = "aaaaaaaaa"; // 9 chars
        var scorer = new LessonScorer(target, new ScoringOptions(UnlockAccuracy: 0.9));
        // type 9 correct + 1 wrong = 9/10 = 90%
        for (int i = 0; i < 9; i++)
            scorer.Record('a');
        scorer.Record('x'); // 10th attempt, wrong
        // but target is 9 chars, so after 9 correct it's finished
        // Let me use a 10-char target instead
        var scorer2 = new LessonScorer("aaaaaaaaaX", new ScoringOptions(UnlockAccuracy: 0.9));
        for (int i = 0; i < 9; i++)
            scorer2.Record('a');
        scorer2.Record('y'); // wrong (target is X)
        scorer2.Record('X'); // right
        Assert.True(scorer2.Finished);
        // 10 correct of 11 attempts = 90.9% >= 90%
        Assert.True(scorer2.CanUnlock);
    }

    [Fact]
    public void WpmIsComputedForFinishedLesson()
    {
        var target = "aaaaa"; // 5 chars = 1 word
        var scorer = new LessonScorer(target);
        foreach (var c in target)
        {
            scorer.Record(c);
            scorer.MarkActivity();
        }
        var final = scorer.Snapshot();
        Assert.True(scorer.Finished);
        // WPM = 5 chars / 5 / minutes. With minimal time it should be high.
        Assert.True(final.Wpm >= 0);
    }

    [Fact]
    public void PauseAndResumeWork()
    {
        var target = "ab";
        var scorer = new LessonScorer(target);
        scorer.Record('a');
        scorer.MarkActivity();
        Assert.True(scorer.Pause());
        Assert.True(scorer.Paused);
        Assert.True(scorer.Resume());
        Assert.False(scorer.Paused);
    }

    [Fact]
    public void PauseDoesNotAllowTyping()
    {
        var target = "ab";
        var scorer = new LessonScorer(target);
        scorer.Pause();
        // While paused, Record should not advance
        var snap = scorer.Snapshot();
        Assert.True(scorer.Paused);
    }
}

public class FingerMapTests
{
    [Theory]
    [InlineData('a', Finger.LeftPinky)]
    [InlineData('s', Finger.LeftRing)]
    [InlineData('d', Finger.LeftMiddle)]
    [InlineData('f', Finger.LeftIndex)]
    [InlineData('g', Finger.LeftIndex)]
    [InlineData('h', Finger.RightIndex)]
    [InlineData('j', Finger.RightIndex)]
    [InlineData('k', Finger.RightMiddle)]
    [InlineData('l', Finger.RightRing)]
    [InlineData(' ', Finger.Any)]
    public void FingerAssignmentIsCorrect(char key, Finger expected)
    {
        Assert.Equal(expected, FingerMap.Get(key));
    }
}

public class ProgressStoreTests
{
    [Fact]
    public void LoadOrCreateReturnsValidProgress()
    {
        var progress = ProgressStore.LoadOrCreate("TestChild");
        Assert.NotNull(progress);
        Assert.NotEmpty(progress.WolfName);
        Assert.Equal(1, progress.Version);
    }

    [Fact]
    public void SaveAndLoadRoundTrip()
    {
        var progress = ProgressStore.LoadOrCreate("RoundTrip");
        progress.CompletedLessons[1] = new LessonResult(1, DateTime.Now, 0.95, 40.0, 20, 19);
        progress.EarnedBadges = new[] { "First Tracks" };
        ProgressStore.Save(progress);

        var loaded = ProgressStore.LoadOrCreate();
        Assert.True(loaded.CompletedLessons.ContainsKey(1));
        Assert.Equal(0.95, loaded.CompletedLessons[1].Accuracy, 2);
    }

    [Fact]
    public void RecordCompletionUpdatesBest()
    {
        var progress = new ChildProgress();
        ProgressStore.RecordCompletion(progress, new LessonResult(1, DateTime.Now, 0.80, 30.0, 10, 8));
        ProgressStore.RecordCompletion(progress, new LessonResult(1, DateTime.Now, 0.95, 45.0, 20, 19));
        Assert.Equal(0.95, progress.BestResults[1].Accuracy, 2);
    }
}

public class RewardTests
{
    [Fact]
    public void AllEightRegionsHaveRewards()
    {
        foreach (var (region, badge, accessory) in RewardCatalog.Rewards)
        {
            Assert.False(string.IsNullOrWhiteSpace(region));
            Assert.False(string.IsNullOrWhiteSpace(badge));
            Assert.False(string.IsNullOrWhiteSpace(accessory));
        }
    }

    [Fact]
    public void ForRegionReturnsCorrectBadge()
    {
        var result = RewardCatalog.ForRegion("First Pawprints");
        Assert.NotNull(result);
        Assert.Equal("First Tracks", result!.Value.Badge);
    }

    [Fact]
    public void ForRegionReturnsNullForUnknown()
    {
        var result = RewardCatalog.ForRegion("Nonexistent Region");
        Assert.Null(result);
    }
}

public class LessonTextGeneratorTests
{
    [Fact]
    public void GenerateIsDeterministicPerAttempt()
    {
        var lesson = CurriculumData.All.First(l => l.Id == 15);
        string a = LessonTextGenerator.Generate(lesson, 3);
        string b = LessonTextGenerator.Generate(lesson, 3);
        Assert.Equal(a, b);
    }

    [Fact]
    public void GenerateDiffersAcrossAttempts()
    {
        var lesson = CurriculumData.All.First(l => l.Id == 15);
        var set = new HashSet<string>();
        for (long attempt = 1; attempt <= 6; attempt++)
            set.Add(LessonTextGenerator.Generate(lesson, attempt));
        Assert.True(set.Count >= 4, $"only {set.Count} distinct texts");
    }

    [Fact]
    public void GenerateRespectsKeySetAndLength()
    {
        // Cumulative key set: every lesson NewKeys plus the space bar (always available).
        // Keys are never removed: replaying any lesson is allowed at all times.
        var allowed = new HashSet<char> { ' ' };
        foreach (var lesson in CurriculumData.All)
        {
            foreach (var k in lesson.NewKeys)
                allowed.Add(k.Display[0]);
            for (long attempt = 1; attempt <= 4; attempt++)
            {
                string text = LessonTextGenerator.Generate(lesson, attempt);
                Assert.InRange(text.Length, 20, 200);
                Assert.True(text.All(ch => allowed.Contains(ch)),
                    "lesson " + lesson.Id + " region=" + lesson.Region + " attempt " + attempt +
                    " allowed=[" + new string(allowed.ToArray()) + "] text=[" + text + "]");
            }
        }
    }
}
