using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.Extensions.Configuration;
namespace EnglishFun.Tests;

public class CoachTests
{
    [Fact]
    public async Task FallbackIsLabeledAndNeverInventsSpeechMeasurements()
    {
        var service = new CoachService(new HttpClient(), new ConfigurationBuilder().Build());
        var result = await service.EvaluateAsync(new CoachInput { Kind = "speaking", Text = "I is learning English every day." }, CancellationToken.None);
        Assert.Equal("mock", result.Mode); Assert.Null(result.EstimatedBand); Assert.Null(result.Scores["pronunciation"]); Assert.Null(result.Scores["fluency"]); Assert.Contains("I am", result.Rewrite); Assert.Contains("minh họa", result.Disclaimer);
    }
}
