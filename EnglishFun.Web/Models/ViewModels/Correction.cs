namespace EnglishFun.Web.Models;

public record Correction(
    string Original,
    string Suggestion,
    string Reason
);
