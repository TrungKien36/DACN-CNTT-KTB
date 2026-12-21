namespace EnglishFun.Web.Models;

public class PlacementAnswer
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid SessionId { get; set; }

    public PlacementSession Session { get; set; } = null!;

    public Guid QuestionId { get; set; }

    public int Index { get; set; }

    public int Level { get; set; }

    public bool Correct { get; set; }
}
