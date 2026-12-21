IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE TABLE [Courses] (
        [Id] uniqueidentifier NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [Track] nvarchar(max) NOT NULL,
        [Cefr] nvarchar(max) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        CONSTRAINT [PK_Courses] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Email] nvarchar(254) NOT NULL,
        [PasswordHash] nvarchar(max) NOT NULL,
        [Role] nvarchar(20) NOT NULL,
        [Cefr] nvarchar(2) NOT NULL,
        [Xp] int NOT NULL,
        [Hearts] int NOT NULL,
        [Streak] int NOT NULL,
        [HeartUpdatedAt] datetime2 NOT NULL,
        [LastStudyDay] datetime2 NULL,
        [LastReviewAt] datetime2 NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE TABLE [Lessons] (
        [Id] uniqueidentifier NOT NULL,
        [CourseId] uniqueidentifier NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [Order] int NOT NULL,
        CONSTRAINT [PK_Lessons] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Lessons_Courses_CourseId] FOREIGN KEY ([CourseId]) REFERENCES [Courses] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE TABLE [AiLogs] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(max) NOT NULL,
        [Mode] nvarchar(max) NOT NULL,
        [Cefr] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AiLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AiLogs_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE TABLE [Placements] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [QuestionId] uniqueidentifier NULL,
        [Level] int NOT NULL,
        [Index] int NOT NULL,
        [ResultLevel] int NULL,
        [CompletedAt] datetime2 NULL,
        CONSTRAINT [PK_Placements] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Placements_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE TABLE [XpEvents] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Amount] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_XpEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_XpEvents_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE TABLE [LearningRuns] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [LessonId] uniqueidentifier NOT NULL,
        [IsReview] bit NOT NULL,
        [Index] int NOT NULL,
        [AttemptToken] uniqueidentifier NOT NULL,
        [CompletedAt] datetime2 NULL,
        [XpAwarded] int NOT NULL,
        [HeartsRestored] int NOT NULL,
        [Feedback] nvarchar(max) NULL,
        [LastCorrect] bit NULL,
        CONSTRAINT [PK_LearningRuns] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LearningRuns_Lessons_LessonId] FOREIGN KEY ([LessonId]) REFERENCES [Lessons] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LearningRuns_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE TABLE [Progress] (
        [UserId] uniqueidentifier NOT NULL,
        [LessonId] uniqueidentifier NOT NULL,
        [CompletedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Progress] PRIMARY KEY ([UserId], [LessonId]),
        CONSTRAINT [FK_Progress_Lessons_LessonId] FOREIGN KEY ([LessonId]) REFERENCES [Lessons] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Progress_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE TABLE [Questions] (
        [Id] uniqueidentifier NOT NULL,
        [LessonId] uniqueidentifier NULL,
        [Level] int NOT NULL,
        [Type] nvarchar(max) NOT NULL,
        [Prompt] nvarchar(2000) NOT NULL,
        [OptionsJson] nvarchar(max) NOT NULL,
        [PairsJson] nvarchar(max) NOT NULL,
        [Answer] nvarchar(4000) NOT NULL,
        [Explanation] nvarchar(2000) NOT NULL,
        [AudioText] nvarchar(2000) NULL,
        [Placement] bit NOT NULL,
        CONSTRAINT [PK_Questions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Questions_Lessons_LessonId] FOREIGN KEY ([LessonId]) REFERENCES [Lessons] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE TABLE [PlacementAnswers] (
        [Id] uniqueidentifier NOT NULL,
        [SessionId] uniqueidentifier NOT NULL,
        [QuestionId] uniqueidentifier NOT NULL,
        [Index] int NOT NULL,
        [Level] int NOT NULL,
        [Correct] bit NOT NULL,
        CONSTRAINT [PK_PlacementAnswers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PlacementAnswers_Placements_SessionId] FOREIGN KEY ([SessionId]) REFERENCES [Placements] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE TABLE [LessonAttempts] (
        [Id] uniqueidentifier NOT NULL,
        [RunId] uniqueidentifier NOT NULL,
        [QuestionId] uniqueidentifier NOT NULL,
        [Correct] bit NOT NULL,
        CONSTRAINT [PK_LessonAttempts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LessonAttempts_LearningRuns_RunId] FOREIGN KEY ([RunId]) REFERENCES [LearningRuns] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_LessonAttempts_Questions_QuestionId] FOREIGN KEY ([QuestionId]) REFERENCES [Questions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE INDEX [IX_AiLogs_UserId] ON [AiLogs] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE INDEX [IX_LearningRuns_LessonId] ON [LearningRuns] ([LessonId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE INDEX [IX_LearningRuns_UserId] ON [LearningRuns] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE INDEX [IX_LessonAttempts_QuestionId] ON [LessonAttempts] ([QuestionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE INDEX [IX_LessonAttempts_RunId] ON [LessonAttempts] ([RunId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Lessons_CourseId_Order] ON [Lessons] ([CourseId], [Order]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PlacementAnswers_SessionId_Index] ON [PlacementAnswers] ([SessionId], [Index]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE INDEX [IX_Placements_UserId] ON [Placements] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE INDEX [IX_Progress_LessonId] ON [Progress] ([LessonId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE INDEX [IX_Questions_LessonId] ON [Questions] ([LessonId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    CREATE INDEX [IX_XpEvents_UserId] ON [XpEvents] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106084200_InitialMvc'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261106084200_InitialMvc', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE TABLE [GrammarTopics] (
        [Id] uniqueidentifier NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [Cefr] nvarchar(2) NOT NULL,
        [Summary] nvarchar(300) NOT NULL,
        [Explanation] nvarchar(max) NOT NULL,
        [Examples] nvarchar(max) NOT NULL,
        [Order] int NOT NULL,
        [IsArchived] bit NOT NULL,
        CONSTRAINT [PK_GrammarTopics] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE TABLE [VocabularyWords] (
        [Id] uniqueidentifier NOT NULL,
        [Word] nvarchar(100) NOT NULL,
        [Topic] nvarchar(60) NOT NULL,
        [VietnameseDefinition] nvarchar(300) NOT NULL,
        [PartOfSpeech] nvarchar(30) NOT NULL,
        [Ipa] nvarchar(60) NULL,
        [EnglishExample] nvarchar(500) NOT NULL,
        [VietnameseTranslation] nvarchar(500) NOT NULL,
        [Cefr] nvarchar(2) NOT NULL,
        [IsArchived] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_VocabularyWords] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE TABLE [GrammarAttempts] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [TopicId] uniqueidentifier NOT NULL,
        [Nonce] nvarchar(64) NOT NULL,
        [Score] int NOT NULL,
        [Total] int NOT NULL,
        [Percentage] int NOT NULL,
        [AnswersJson] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_GrammarAttempts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GrammarAttempts_GrammarTopics_TopicId] FOREIGN KEY ([TopicId]) REFERENCES [GrammarTopics] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GrammarAttempts_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE TABLE [GrammarQuestions] (
        [Id] uniqueidentifier NOT NULL,
        [TopicId] uniqueidentifier NOT NULL,
        [Prompt] nvarchar(500) NOT NULL,
        [OptionsJson] nvarchar(max) NOT NULL,
        [Answer] nvarchar(200) NOT NULL,
        [Explanation] nvarchar(1000) NOT NULL,
        [Order] int NOT NULL,
        CONSTRAINT [PK_GrammarQuestions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GrammarQuestions_GrammarTopics_TopicId] FOREIGN KEY ([TopicId]) REFERENCES [GrammarTopics] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE TABLE [ReviewLogs] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [WordId] uniqueidentifier NOT NULL,
        [Rating] nvarchar(20) NOT NULL,
        [ReviewedAt] datetime2 NOT NULL,
        [ScheduledDueAt] datetime2 NOT NULL,
        [Interval] float NOT NULL,
        [Ease] float NOT NULL,
        [Nonce] nvarchar(64) NOT NULL,
        CONSTRAINT [PK_ReviewLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReviewLogs_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ReviewLogs_VocabularyWords_WordId] FOREIGN KEY ([WordId]) REFERENCES [VocabularyWords] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE TABLE [UserVocabularies] (
        [UserId] uniqueidentifier NOT NULL,
        [WordId] uniqueidentifier NOT NULL,
        [DueAt] datetime2 NOT NULL,
        [LastReviewedAt] datetime2 NULL,
        [Interval] float NOT NULL,
        [Ease] float NOT NULL,
        [ReviewCount] int NOT NULL,
        [Revision] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_UserVocabularies] PRIMARY KEY ([UserId], [WordId]),
        CONSTRAINT [FK_UserVocabularies_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UserVocabularies_VocabularyWords_WordId] FOREIGN KEY ([WordId]) REFERENCES [VocabularyWords] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE INDEX [IX_GrammarAttempts_TopicId] ON [GrammarAttempts] ([TopicId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GrammarAttempts_UserId_TopicId_Nonce] ON [GrammarAttempts] ([UserId], [TopicId], [Nonce]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE INDEX [IX_GrammarQuestions_TopicId_Order] ON [GrammarQuestions] ([TopicId], [Order]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE INDEX [IX_GrammarTopics_Order] ON [GrammarTopics] ([Order]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE INDEX [IX_ReviewLogs_UserId_ReviewedAt] ON [ReviewLogs] ([UserId], [ReviewedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE INDEX [IX_ReviewLogs_WordId] ON [ReviewLogs] ([WordId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE INDEX [IX_UserVocabularies_UserId_DueAt] ON [UserVocabularies] ([UserId], [DueAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE INDEX [IX_UserVocabularies_WordId] ON [UserVocabularies] ([WordId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    CREATE INDEX [IX_VocabularyWords_Topic_Word] ON [VocabularyWords] ([Topic], [Word]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107024720_AddR2VocabularyAndGrammar'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107024720_AddR2VocabularyAndGrammar', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    CREATE TABLE [AccountSecurities] (
        [UserId] uniqueidentifier NOT NULL,
        [SecurityStamp] nvarchar(max) NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AccountSecurities] PRIMARY KEY ([UserId]),
        CONSTRAINT [FK_AccountSecurities_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    CREATE TABLE [PasswordResetTokens] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [TokenHash] nvarchar(450) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [UsedAt] datetime2 NULL,
        CONSTRAINT [PK_PasswordResetTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PasswordResetTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    CREATE TABLE [PracticeSets] (
        [Id] uniqueidentifier NOT NULL,
        [Title] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [Cefr] nvarchar(450) NOT NULL,
        [DurationMinutes] int NOT NULL,
        [IsArchived] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PracticeSets] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    CREATE TABLE [PracticeExamAttempts] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [PracticeSetId] uniqueidentifier NOT NULL,
        [StartedAt] datetime2 NOT NULL,
        [DeadlineUtc] datetime2 NOT NULL,
        [CompletedAt] datetime2 NULL,
        [Status] nvarchar(max) NOT NULL,
        [Score] int NOT NULL,
        [TotalQuestions] int NOT NULL,
        [SnapshotJson] nvarchar(max) NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PracticeExamAttempts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PracticeExamAttempts_PracticeSets_PracticeSetId] FOREIGN KEY ([PracticeSetId]) REFERENCES [PracticeSets] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PracticeExamAttempts_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    CREATE TABLE [PracticeQuestions] (
        [Id] uniqueidentifier NOT NULL,
        [PracticeSetId] uniqueidentifier NOT NULL,
        [Order] int NOT NULL,
        [Prompt] nvarchar(max) NOT NULL,
        [QuestionType] nvarchar(max) NOT NULL,
        [OptionsJson] nvarchar(max) NOT NULL,
        [CorrectAnswer] nvarchar(max) NOT NULL,
        [Explanation] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PracticeQuestions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PracticeQuestions_PracticeSets_PracticeSetId] FOREIGN KEY ([PracticeSetId]) REFERENCES [PracticeSets] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    CREATE TABLE [PracticeExamAnswers] (
        [Id] uniqueidentifier NOT NULL,
        [AttemptId] uniqueidentifier NOT NULL,
        [QuestionId] uniqueidentifier NOT NULL,
        [SelectedAnswer] nvarchar(max) NULL,
        [AnsweredAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PracticeExamAnswers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PracticeExamAnswers_PracticeExamAttempts_AttemptId] FOREIGN KEY ([AttemptId]) REFERENCES [PracticeExamAttempts] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PasswordResetTokens_TokenHash] ON [PasswordResetTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PasswordResetTokens_UserId_ExpiresAt] ON [PasswordResetTokens] ([UserId], [ExpiresAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PracticeExamAnswers_AttemptId_QuestionId] ON [PracticeExamAnswers] ([AttemptId], [QuestionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PracticeExamAttempts_PracticeSetId] ON [PracticeExamAttempts] ([PracticeSetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PracticeExamAttempts_UserId_StartedAt] ON [PracticeExamAttempts] ([UserId], [StartedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PracticeQuestions_PracticeSetId_Order] ON [PracticeQuestions] ([PracticeSetId], [Order]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    CREATE INDEX [IX_PracticeSets_Cefr_IsArchived] ON [PracticeSets] ([Cefr], [IsArchived]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107073824_AddR3PracticeAndAccounts'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107073824_AddR3PracticeAndAccounts', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107082035_AddR4CoachQueueAndQuotas'
)
BEGIN
    CREATE TABLE [CoachJobs] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Nonce] nvarchar(64) NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Exam] nvarchar(20) NOT NULL,
        [InputText] nvarchar(max) NULL,
        [AudioRelativePath] nvarchar(260) NULL,
        [AudioContentType] nvarchar(50) NULL,
        [AudioSizeBytes] bigint NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [RetryCount] int NOT NULL,
        [LeaseToken] nvarchar(64) NULL,
        [LeaseExpiresAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [StartedAtUtc] datetime2 NULL,
        [CompletedAtUtc] datetime2 NULL,
        [ErrorMessage] nvarchar(2000) NULL,
        [ResultJson] nvarchar(max) NULL,
        [CleanedAtUtc] datetime2 NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_CoachJobs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CoachJobs_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107082035_AddR4CoachQueueAndQuotas'
)
BEGIN
    CREATE TABLE [CoachQuotaSlots] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [DateUtc] datetime2 NOT NULL,
        [SlotIndex] int NOT NULL,
        [JobId] uniqueidentifier NOT NULL,
        [ReservedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CoachQuotaSlots] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CoachQuotaSlots_CoachJobs_JobId] FOREIGN KEY ([JobId]) REFERENCES [CoachJobs] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CoachQuotaSlots_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107082035_AddR4CoachQueueAndQuotas'
)
BEGIN
    CREATE INDEX [IX_CoachJobs_Status_CreatedAtUtc] ON [CoachJobs] ([Status], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107082035_AddR4CoachQueueAndQuotas'
)
BEGIN
    CREATE INDEX [IX_CoachJobs_UserId_CreatedAtUtc] ON [CoachJobs] ([UserId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107082035_AddR4CoachQueueAndQuotas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CoachJobs_UserId_Nonce] ON [CoachJobs] ([UserId], [Nonce]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107082035_AddR4CoachQueueAndQuotas'
)
BEGIN
    CREATE INDEX [IX_CoachQuotaSlots_JobId] ON [CoachQuotaSlots] ([JobId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107082035_AddR4CoachQueueAndQuotas'
)
BEGIN
    CREATE INDEX [IX_CoachQuotaSlots_UserId_DateUtc] ON [CoachQuotaSlots] ([UserId], [DateUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107082035_AddR4CoachQueueAndQuotas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CoachQuotaSlots_UserId_DateUtc_SlotIndex] ON [CoachQuotaSlots] ([UserId], [DateUtc], [SlotIndex]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107082035_AddR4CoachQueueAndQuotas'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107082035_AddR4CoachQueueAndQuotas', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107135430_R3Fix1InvalidateResetLinks'
)
BEGIN
    ALTER TABLE [PasswordResetTokens] ADD [SecurityStampAtIssue] nvarchar(max) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107135430_R3Fix1InvalidateResetLinks'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107135430_R3Fix1InvalidateResetLinks', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055000_AddCoachTopicsAndTopicLink'
)
BEGIN
    ALTER TABLE [CoachJobs] ADD [TopicId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055000_AddCoachTopicsAndTopicLink'
)
BEGIN
    CREATE TABLE [CoachTopics] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Exam] nvarchar(20) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Prompt] nvarchar(2000) NOT NULL,
        [SuggestedOutlineJson] nvarchar(4000) NOT NULL,
        [TimeLimitMinutes] int NOT NULL,
        [MinWords] int NOT NULL,
        [MaxWords] int NOT NULL,
        [Order] int NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_CoachTopics] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055000_AddCoachTopicsAndTopicLink'
)
BEGIN
    CREATE INDEX [IX_CoachTopics_Kind_Exam_Order] ON [CoachTopics] ([Kind], [Exam], [Order]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055000_AddCoachTopicsAndTopicLink'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261128055000_AddCoachTopicsAndTopicLink', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205033000_AddAdvancedPlacementAndDailyQuests'
)
BEGIN
    ALTER TABLE [Placements] ADD [Mode] nvarchar(20) NOT NULL DEFAULT N'standard';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205033000_AddAdvancedPlacementAndDailyQuests'
)
BEGIN
    ALTER TABLE [Placements] ADD [QuestionStartedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205033000_AddAdvancedPlacementAndDailyQuests'
)
BEGIN
    CREATE TABLE [DailyQuestClaims] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [DateUtc] datetime2 NOT NULL,
        [QuestKey] nvarchar(50) NOT NULL,
        [XpReward] int NOT NULL,
        [ClaimedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_DailyQuestClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DailyQuestClaims_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205033000_AddAdvancedPlacementAndDailyQuests'
)
BEGIN
    CREATE INDEX [IX_DailyQuestClaims_UserId_DateUtc] ON [DailyQuestClaims] ([UserId], [DateUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205033000_AddAdvancedPlacementAndDailyQuests'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DailyQuestClaims_UserId_DateUtc_QuestKey] ON [DailyQuestClaims] ([UserId], [DateUtc], [QuestKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205033000_AddAdvancedPlacementAndDailyQuests'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205033000_AddAdvancedPlacementAndDailyQuests', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205040000_AddWordSprintScores'
)
BEGIN
    CREATE TABLE [WordSprintScores] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Mode] nvarchar(20) NOT NULL,
        [Score] int NOT NULL,
        [CorrectCount] int NOT NULL,
        [WrongCount] int NOT NULL,
        [CurrentCombo] int NOT NULL,
        [BestCombo] int NOT NULL,
        [DurationSeconds] int NOT NULL,
        [StartedAtUtc] datetime2 NOT NULL,
        [CompletedAtUtc] datetime2 NULL,
        [IsFinished] bit NOT NULL,
        CONSTRAINT [PK_WordSprintScores] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WordSprintScores_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205040000_AddWordSprintScores'
)
BEGIN
    CREATE INDEX [IX_WordSprintScores_Mode_IsFinished_Score] ON [WordSprintScores] ([Mode], [IsFinished], [Score]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205040000_AddWordSprintScores'
)
BEGIN
    CREATE INDEX [IX_WordSprintScores_UserId_CompletedAtUtc] ON [WordSprintScores] ([UserId], [CompletedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205040000_AddWordSprintScores'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205040000_AddWordSprintScores', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209170000_AddCoinsAndGamificationShop'
)
BEGIN
    CREATE TABLE [UserWallets] (
        [UserId] uniqueidentifier NOT NULL,
        [Coins] int NOT NULL,
        [StreakFreezes] int NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_UserWallets] PRIMARY KEY ([UserId]),
        CONSTRAINT [FK_UserWallets_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209170000_AddCoinsAndGamificationShop'
)
BEGIN
    CREATE TABLE [ShopPurchaseLogs] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [ItemKey] nvarchar(50) NOT NULL,
        [ItemName] nvarchar(120) NOT NULL,
        [CoinsSpent] int NOT NULL,
        [EffectSummary] nvarchar(300) NOT NULL,
        [PurchasedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ShopPurchaseLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ShopPurchaseLogs_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209170000_AddCoinsAndGamificationShop'
)
BEGIN
    CREATE INDEX [IX_ShopPurchaseLogs_UserId_ItemKey_PurchasedAtUtc] ON [ShopPurchaseLogs] ([UserId], [ItemKey], [PurchasedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209170000_AddCoinsAndGamificationShop'
)
BEGIN
    CREATE INDEX [IX_ShopPurchaseLogs_UserId_PurchasedAtUtc] ON [ShopPurchaseLogs] ([UserId], [PurchasedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209170000_AddCoinsAndGamificationShop'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209170000_AddCoinsAndGamificationShop', N'10.0.14');
END;

COMMIT;
GO
