using System.Text.Json;
using EnglishFun.Web.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Tests;

public class LearningContentSeederTests
{
    [Fact]
    public async Task SeederMeetsContentThresholdsAndIsIdempotent()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        // Run Seeder first time
        await LearningContentSeeder.SeedAsync(db);

        // Verify Vocabulary requirements:
        // - At least 48 words
        // - 6 distinct topics
        // - Non-empty Vietnamese definition, part of speech, English example, Vietnamese translation
        var words = await db.VocabularyWords.ToListAsync();
        Assert.True(words.Count >= 48, $"Expected >= 48 words, actual {words.Count}");

        var topics = words.Select(w => w.Topic).Distinct().ToList();
        Assert.True(topics.Count >= 6, $"Expected >= 6 topics, actual {topics.Count}");

        foreach (var word in words)
        {
            Assert.False(string.IsNullOrWhiteSpace(word.Word));
            Assert.False(string.IsNullOrWhiteSpace(word.VietnameseDefinition));
            Assert.False(string.IsNullOrWhiteSpace(word.PartOfSpeech));
            Assert.False(string.IsNullOrWhiteSpace(word.EnglishExample));
            Assert.False(string.IsNullOrWhiteSpace(word.VietnameseTranslation));
            Assert.False(string.IsNullOrWhiteSpace(word.Cefr));
        }

        // Verify Grammar requirements:
        // - At least 8 topics across A1-B2
        // - Each topic has exactly 3 MCQ questions
        // - Each question has prompt, options (>= 2 choices), answer in options, explanation
        var grammarTopics = await db.GrammarTopics
            .Include(t => t.Questions)
            .OrderBy(t => t.Order)
            .ToListAsync();

        Assert.True(grammarTopics.Count >= 8, $"Expected >= 8 grammar topics, actual {grammarTopics.Count}");

        foreach (var topic in grammarTopics)
        {
            Assert.False(string.IsNullOrWhiteSpace(topic.Title));
            Assert.False(string.IsNullOrWhiteSpace(topic.Cefr));
            Assert.False(string.IsNullOrWhiteSpace(topic.Summary));
            Assert.False(string.IsNullOrWhiteSpace(topic.Explanation));
            Assert.False(string.IsNullOrWhiteSpace(topic.Examples));

            Assert.Equal(3, topic.Questions.Count);
            foreach (var q in topic.Questions)
            {
                Assert.False(string.IsNullOrWhiteSpace(q.Prompt));
                Assert.False(string.IsNullOrWhiteSpace(q.Answer));
                Assert.False(string.IsNullOrWhiteSpace(q.Explanation));

                var optionsList = JsonSerializer.Deserialize<List<string>>(q.OptionsJson);
                Assert.NotNull(optionsList);
                Assert.True(optionsList.Count >= 2);
                Assert.Contains(q.Answer, optionsList);
            }
        }

        // Run Seeder second time (Idempotency check)
        var wordsCountBefore = words.Count;
        var topicsCountBefore = grammarTopics.Count;

        await LearningContentSeeder.SeedAsync(db);

        var wordsCountAfter = await db.VocabularyWords.CountAsync();
        var topicsCountAfter = await db.GrammarTopics.CountAsync();

        Assert.Equal(wordsCountBefore, wordsCountAfter);
        Assert.Equal(topicsCountBefore, topicsCountAfter);
    }
}
