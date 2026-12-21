namespace EnglishFun.Web.Models;

public record LessonPageModel(
    LearningRun Run,
    Question? Question,
    int Total,
    AppUser User
);
