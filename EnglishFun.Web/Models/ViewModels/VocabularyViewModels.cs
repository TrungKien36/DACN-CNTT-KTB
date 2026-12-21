namespace EnglishFun.Web.Models;

public record VocabularyListViewModel(
    List<VocabularyWord> Words,
    HashSet<Guid> SavedWordIds,
    string? CurrentTopic,
    string? SearchQuery,
    string? CurrentCefr,
    int Page,
    int TotalPages,
    int TotalWords,
    List<string> Topics,
    List<string> CefrLevels
);

public record VocabularyDetailViewModel(
    VocabularyWord Word,
    bool IsSaved,
    UserVocabulary? UserVocab
);
