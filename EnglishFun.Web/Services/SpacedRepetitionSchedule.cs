namespace EnglishFun.Web.Services;

public enum ReviewRating
{
    Again = 1,
    Hard = 2,
    Good = 3,
    Easy = 4
}

public record NextSchedule(DateTime DueAt, double Interval, double Ease, int ReviewCount);

public static class SpacedRepetitionSchedule
{
    public static NextSchedule CalculateNext(
        double currentInterval,
        double currentEase,
        int reviewCount,
        ReviewRating rating,
        DateTime now
    )
    {
        var ease = currentEase <= 0 ? 2.5 : currentEase;

        switch (rating)
        {
            case ReviewRating.Again:
            {
                // Again: 10 phút
                var nextDue = now.AddMinutes(10);
                var nextInterval = 10.0 / 1440.0;
                var nextEase = Math.Max(1.3, ease - 0.20);
                return new NextSchedule(nextDue, nextInterval, nextEase, reviewCount + 1);
            }

            case ReviewRating.Hard:
            {
                // Hard: tối thiểu 1 ngày và tăng chậm
                double nextInterval;
                if (currentInterval < 1.0)
                {
                    nextInterval = 1.0;
                }
                else
                {
                    nextInterval = Math.Max(1.0, Math.Round(currentInterval * 1.2, 2));
                }

                var nextDue = now.AddDays(nextInterval);
                var nextEase = Math.Max(1.3, ease - 0.15);
                return new NextSchedule(nextDue, nextInterval, nextEase, reviewCount + 1);
            }

            case ReviewRating.Good:
            {
                // Good: 1 ngày -> 3 ngày -> nhân ease
                double nextInterval;
                if (reviewCount == 0 || currentInterval < 1.0)
                {
                    nextInterval = 1.0;
                }
                else if (reviewCount == 1 || currentInterval <= 1.0)
                {
                    nextInterval = 3.0;
                }
                else
                {
                    nextInterval = Math.Max(3.0, Math.Round(currentInterval * ease, 2));
                }

                var nextDue = now.AddDays(nextInterval);
                return new NextSchedule(nextDue, nextInterval, ease, reviewCount + 1);
            }

            case ReviewRating.Easy:
            {
                // Easy: tối thiểu 4 ngày và tăng nhanh
                double nextInterval;
                if (reviewCount == 0 || currentInterval < 1.0)
                {
                    nextInterval = 4.0;
                }
                else if (reviewCount == 1 || currentInterval <= 1.0)
                {
                    nextInterval = 7.0;
                }
                else
                {
                    nextInterval = Math.Max(4.0, Math.Round(currentInterval * ease * 1.35, 2));
                }

                var nextEase = Math.Min(3.0, ease + 0.15);
                var nextDue = now.AddDays(nextInterval);
                return new NextSchedule(nextDue, nextInterval, nextEase, reviewCount + 1);
            }

            default:
                throw new ArgumentOutOfRangeException(nameof(rating), rating, "Đánh giá ôn tập không hợp lệ.");
        }
    }
}
