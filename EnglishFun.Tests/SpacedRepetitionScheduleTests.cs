using EnglishFun.Web.Services;

namespace EnglishFun.Tests;

public class SpacedRepetitionScheduleTests
{
    private readonly DateTime fixedNow = new(2026, 11, 7, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void AgainRatingSchedulesFor10MinutesAndReducesEase()
    {
        var result = SpacedRepetitionSchedule.CalculateNext(
            currentInterval: 3.0,
            currentEase: 2.5,
            reviewCount: 2,
            rating: ReviewRating.Again,
            now: fixedNow
        );

        Assert.Equal(fixedNow.AddMinutes(10), result.DueAt);
        Assert.True(result.Interval < 1.0); // Fractional day for 10 minutes
        Assert.Equal(2.3, result.Ease, precision: 2);
        Assert.Equal(3, result.ReviewCount);
    }

    [Fact]
    public void AgainRatingClampsEaseAtMinimum1Point3()
    {
        var result = SpacedRepetitionSchedule.CalculateNext(
            currentInterval: 1.0,
            currentEase: 1.35,
            reviewCount: 5,
            rating: ReviewRating.Again,
            now: fixedNow
        );

        Assert.Equal(1.3, result.Ease);
    }

    [Fact]
    public void HardRatingEnforcesMinimum1DayAndGrowsSlowly()
    {
        // Boundary: When current interval is less than 1 day (e.g. freshly created or failed card)
        var firstHard = SpacedRepetitionSchedule.CalculateNext(
            currentInterval: 0.007,
            currentEase: 2.5,
            reviewCount: 0,
            rating: ReviewRating.Hard,
            now: fixedNow
        );

        Assert.True(firstHard.Interval >= 1.0, "Hard interval must be at least 1 day.");
        Assert.Equal(fixedNow.AddDays(1.0), firstHard.DueAt);
        Assert.Equal(2.35, firstHard.Ease, precision: 2);

        // Boundary: When current interval is 1.0 day -> grows slowly with factor 1.2
        var nextHard = SpacedRepetitionSchedule.CalculateNext(
            currentInterval: 1.0,
            currentEase: 2.35,
            reviewCount: 1,
            rating: ReviewRating.Hard,
            now: fixedNow
        );

        Assert.Equal(1.2, nextHard.Interval);
        Assert.Equal(fixedNow.AddDays(1.2), nextHard.DueAt);
    }

    [Fact]
    public void GoodRatingFollows1DayThen3DaysThenMultipliesByEase()
    {
        // Step 1: First review -> 1 day
        var step1 = SpacedRepetitionSchedule.CalculateNext(
            currentInterval: 0.0,
            currentEase: 2.5,
            reviewCount: 0,
            rating: ReviewRating.Good,
            now: fixedNow
        );
        Assert.Equal(1.0, step1.Interval);
        Assert.Equal(fixedNow.AddDays(1.0), step1.DueAt);
        Assert.Equal(2.5, step1.Ease);

        // Step 2: Second review -> 3 days
        var step2 = SpacedRepetitionSchedule.CalculateNext(
            currentInterval: step1.Interval,
            currentEase: step1.Ease,
            reviewCount: step1.ReviewCount,
            rating: ReviewRating.Good,
            now: fixedNow
        );
        Assert.Equal(3.0, step2.Interval);
        Assert.Equal(fixedNow.AddDays(3.0), step2.DueAt);

        // Step 3: Third review -> 3.0 * ease (2.5) = 7.5 days
        var step3 = SpacedRepetitionSchedule.CalculateNext(
            currentInterval: step2.Interval,
            currentEase: step2.Ease,
            reviewCount: step2.ReviewCount,
            rating: ReviewRating.Good,
            now: fixedNow
        );
        Assert.Equal(7.5, step3.Interval);
        Assert.Equal(fixedNow.AddDays(7.5), step3.DueAt);
    }

    [Fact]
    public void EasyRatingEnforcesMinimum4DaysAndGrowsRapidly()
    {
        // Step 1: Initial review on Easy -> minimum 4 days
        var step1 = SpacedRepetitionSchedule.CalculateNext(
            currentInterval: 0.0,
            currentEase: 2.5,
            reviewCount: 0,
            rating: ReviewRating.Easy,
            now: fixedNow
        );
        Assert.True(step1.Interval >= 4.0, "Easy must be at least 4 days initially.");
        Assert.Equal(fixedNow.AddDays(4.0), step1.DueAt);
        Assert.Equal(2.65, step1.Ease, precision: 2); // Ease increases

        // Step 2: Second review -> 7 days
        var step2 = SpacedRepetitionSchedule.CalculateNext(
            currentInterval: 1.0,
            currentEase: 2.65,
            reviewCount: 1,
            rating: ReviewRating.Easy,
            now: fixedNow
        );
        Assert.Equal(7.0, step2.Interval);
        Assert.Equal(fixedNow.AddDays(7.0), step2.DueAt);

        // Step 3: Rapid multiplier on subsequent reviews
        var step3 = SpacedRepetitionSchedule.CalculateNext(
            currentInterval: 7.0,
            currentEase: 2.8,
            reviewCount: 2,
            rating: ReviewRating.Easy,
            now: fixedNow
        );
        Assert.True(step3.Interval > 20.0, "Easy interval grows rapidly on subsequent steps.");
    }
}
