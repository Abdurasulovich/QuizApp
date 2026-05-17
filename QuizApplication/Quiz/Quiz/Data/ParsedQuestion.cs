namespace Quiz.Data;

public record ParsedOption(string Text, bool IsCorrect);

public record ParsedQuestion(string Text, List<ParsedOption> Options);
