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
