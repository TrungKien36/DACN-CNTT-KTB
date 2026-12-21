namespace EnglishFun.Web.Models;

public record AdminModel(
    List<Course> Courses,
    List<Question> Questions,
    int Users,
    int Completions
);
