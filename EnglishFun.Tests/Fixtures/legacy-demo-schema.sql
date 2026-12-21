-- Legacy demo schema only; no user or seed data.
CREATE TABLE "AiLogs" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_AiLogs" PRIMARY KEY,
    "UserId" TEXT NOT NULL,
    "Kind" TEXT NOT NULL,
    "Mode" TEXT NOT NULL,
    "Cefr" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_AiLogs_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Courses" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Courses" PRIMARY KEY,
    "Title" TEXT NOT NULL,
    "Track" TEXT NOT NULL,
    "Cefr" TEXT NOT NULL,
    "Description" TEXT NOT NULL
);

CREATE TABLE "LearningRuns" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_LearningRuns" PRIMARY KEY,
    "UserId" TEXT NOT NULL,
    "LessonId" TEXT NOT NULL,
    "IsReview" INTEGER NOT NULL,
    "Index" INTEGER NOT NULL,
    "AttemptToken" TEXT NOT NULL,
    "CompletedAt" TEXT NULL,
    "XpAwarded" INTEGER NOT NULL,
    "HeartsRestored" INTEGER NOT NULL,
    "Feedback" TEXT NULL,
    "LastCorrect" INTEGER NULL,
    CONSTRAINT "FK_LearningRuns_Lessons_LessonId" FOREIGN KEY ("LessonId") REFERENCES "Lessons" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_LearningRuns_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "LessonAttempts" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_LessonAttempts" PRIMARY KEY,
    "RunId" TEXT NOT NULL,
    "QuestionId" TEXT NOT NULL,
    "Correct" INTEGER NOT NULL,
    CONSTRAINT "FK_LessonAttempts_LearningRuns_RunId" FOREIGN KEY ("RunId") REFERENCES "LearningRuns" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_LessonAttempts_Questions_QuestionId" FOREIGN KEY ("QuestionId") REFERENCES "Questions" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Lessons" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Lessons" PRIMARY KEY,
    "CourseId" TEXT NOT NULL,
    "Title" TEXT NOT NULL,
    "Order" INTEGER NOT NULL,
    CONSTRAINT "FK_Lessons_Courses_CourseId" FOREIGN KEY ("CourseId") REFERENCES "Courses" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "PlacementAnswers" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_PlacementAnswers" PRIMARY KEY,
    "SessionId" TEXT NOT NULL,
    "QuestionId" TEXT NOT NULL,
    "Index" INTEGER NOT NULL,
    "Level" INTEGER NOT NULL,
    "Correct" INTEGER NOT NULL,
    CONSTRAINT "FK_PlacementAnswers_Placements_SessionId" FOREIGN KEY ("SessionId") REFERENCES "Placements" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Placements" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Placements" PRIMARY KEY,
    "UserId" TEXT NOT NULL,
    "QuestionId" TEXT NULL,
    "Level" INTEGER NOT NULL,
    "Index" INTEGER NOT NULL,
    "ResultLevel" INTEGER NULL,
    "CompletedAt" TEXT NULL,
    CONSTRAINT "FK_Placements_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Progress" (
    "UserId" TEXT NOT NULL,
    "LessonId" TEXT NOT NULL,
    "CompletedAt" TEXT NOT NULL,
    CONSTRAINT "PK_Progress" PRIMARY KEY ("UserId", "LessonId"),
    CONSTRAINT "FK_Progress_Lessons_LessonId" FOREIGN KEY ("LessonId") REFERENCES "Lessons" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Progress_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Questions" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Questions" PRIMARY KEY,
    "LessonId" TEXT NULL,
    "Level" INTEGER NOT NULL,
    "Type" TEXT NOT NULL,
    "Prompt" TEXT NOT NULL,
    "OptionsJson" TEXT NOT NULL,
    "PairsJson" TEXT NOT NULL,
    "Answer" TEXT NOT NULL,
    "Explanation" TEXT NOT NULL,
    "AudioText" TEXT NULL,
    "Placement" INTEGER NOT NULL,
    CONSTRAINT "FK_Questions_Lessons_LessonId" FOREIGN KEY ("LessonId") REFERENCES "Lessons" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Users" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Users" PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "Email" TEXT NOT NULL,
    "PasswordHash" TEXT NOT NULL,
    "Role" TEXT NOT NULL,
    "Cefr" TEXT NOT NULL,
    "Xp" INTEGER NOT NULL,
    "Hearts" INTEGER NOT NULL,
    "Streak" INTEGER NOT NULL,
    "HeartUpdatedAt" TEXT NOT NULL,
    "LastStudyDay" TEXT NULL,
    "LastReviewAt" TEXT NULL,
    "Version" TEXT NOT NULL
);

CREATE TABLE "XpEvents" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_XpEvents" PRIMARY KEY,
    "UserId" TEXT NOT NULL,
    "Amount" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_XpEvents_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_AiLogs_UserId" ON "AiLogs" ("UserId");

CREATE INDEX "IX_LearningRuns_LessonId" ON "LearningRuns" ("LessonId");

CREATE INDEX "IX_LearningRuns_UserId" ON "LearningRuns" ("UserId");

CREATE INDEX "IX_LessonAttempts_QuestionId" ON "LessonAttempts" ("QuestionId");

CREATE INDEX "IX_LessonAttempts_RunId" ON "LessonAttempts" ("RunId");

CREATE UNIQUE INDEX "IX_Lessons_CourseId_Order" ON "Lessons" ("CourseId", "Order");

CREATE UNIQUE INDEX "IX_PlacementAnswers_SessionId_Index" ON "PlacementAnswers" ("SessionId", "Index");

CREATE INDEX "IX_Placements_UserId" ON "Placements" ("UserId");

CREATE INDEX "IX_Progress_LessonId" ON "Progress" ("LessonId");

CREATE INDEX "IX_Questions_LessonId" ON "Questions" ("LessonId");

CREATE UNIQUE INDEX "IX_Users_Email" ON "Users" ("Email");

CREATE INDEX "IX_XpEvents_UserId" ON "XpEvents" ("UserId");
