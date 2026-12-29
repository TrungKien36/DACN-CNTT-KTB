using System.Text.Json;
using EnglishFun.Web.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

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
        // - Exactly 88 words from LearningContentSeeder (8 topics x 11 words)
        // - At least 8 distinct topics
        // - Distinct Word values (case-insensitive)
        // - Non-empty IPA, Vietnamese definition, part of speech, English example, Vietnamese translation, CEFR
        var words = await db.VocabularyWords.ToListAsync();
        Assert.Equal(88, words.Count);

        var topics = words.Select(w => w.Topic).Distinct().ToList();
        Assert.True(topics.Count >= 8, $"Expected >= 8 topics, actual {topics.Count}");

        var distinctWords = words.Select(w => w.Word.ToLowerInvariant()).Distinct(StringComparer.Ordinal).ToList();
        Assert.Equal(words.Count, distinctWords.Count);

        foreach (var word in words)
        {
            Assert.False(string.IsNullOrWhiteSpace(word.Word));
            Assert.False(string.IsNullOrWhiteSpace(word.Ipa));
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

    [Fact]
    public async Task FullSeedProvidesOneHundredDistinctVocabularyWordsAcrossAllCefrLevelsAndIsIdempotent()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var config = new ConfigurationBuilder().Build();
        await SeedData.InitializeAsync(db, demo: false, config);

        var words = await db.VocabularyWords.ToListAsync();
        Assert.Equal(100, words.Count);

        var distinctWords = words.Select(w => w.Word.ToLowerInvariant()).Distinct(StringComparer.Ordinal).ToList();
        Assert.Equal(100, distinctWords.Count);

        var levels = words.Select(w => w.Cefr).Distinct(StringComparer.OrdinalIgnoreCase).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var expected in new[] { "A1", "A2", "B1", "B2", "C1", "C2" })
        {
            Assert.Contains(expected, levels);
        }

        // Simulate a legacy database that only had the original 66 words
        var newlyAddedWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "schedule", "convenient", "collaborate", "negotiate",
            "accommodation", "departure", "scholarship", "curriculum",
            "hydration", "immunity", "cybersecurity", "automation",
            "budget", "invoice", "revenue", "investment", "transaction",
            "expense", "profit", "contract", "strategy", "stakeholder", "benchmark",
            "sustainable", "renewable", "pollution", "climate", "heritage",
            "tradition", "festival", "community", "volunteer", "biodiversity", "conservation"
        };

        var toRemove = words.Where(w => newlyAddedWords.Contains(w.Word)).ToList();
        Assert.Equal(34, toRemove.Count);
        db.VocabularyWords.RemoveRange(toRemove);
        await db.SaveChangesAsync();
        Assert.Equal(66, await db.VocabularyWords.CountAsync());

        // Re-running LearningContentSeeder restores all 34 missing words without duplicates
        await LearningContentSeeder.SeedAsync(db);
        var restored = await db.VocabularyWords.ToListAsync();
        Assert.Equal(100, restored.Count);
        Assert.Equal(100, restored.Select(w => w.Word.ToLowerInvariant()).Distinct(StringComparer.Ordinal).Count());
    }
}
