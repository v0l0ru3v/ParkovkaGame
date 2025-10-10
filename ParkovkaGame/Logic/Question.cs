namespace ParkovkaGame.Logic;

public enum QuestionType { TotalCars, FreeSpots, TotalSpots, CountByRandomColor }

public sealed class Question
{
    public QuestionType Type { get; }
    public CarColor? Color { get; }
    public string Text { get; }
    public int CorrectAnswer { get; }

    private Question(QuestionType type, string text, int correct, CarColor? color = null)
    {
        Type = type; Text = text; CorrectAnswer = correct; Color = color;
    }

    public static Question Create(Board board, Difficulty diff)
    {
        var rnd = Random.Shared;
        var pool = diff switch
        {
            Difficulty.Easy   => new[] { QuestionType.TotalCars, QuestionType.FreeSpots, QuestionType.TotalSpots, QuestionType.CountByRandomColor },
            Difficulty.Medium => new[] { QuestionType.TotalCars, QuestionType.FreeSpots, QuestionType.TotalSpots, QuestionType.CountByRandomColor },
            Difficulty.Hard   => new[] { QuestionType.TotalCars, QuestionType.FreeSpots, QuestionType.CountByRandomColor, QuestionType.CountByRandomColor },
            _ => new[] { QuestionType.TotalCars }
        };
        var chosen = pool[rnd.Next(pool.Length)];

        return chosen switch
        {
            QuestionType.TotalCars  => new Question(chosen, "Сколько всего машин на площадке?", board.CarsCount),
            QuestionType.FreeSpots  => new Question(chosen, "Сколько свободных мест на площадке?", board.FreeSpots),
            QuestionType.TotalSpots => new Question(chosen, "Сколько всего мест (занятые + свободные)?", board.TotalSpots),
            QuestionType.CountByRandomColor => CreateByPresentColor(board),
            _ => new Question(QuestionType.TotalCars, "Сколько всего машин на площадке?", board.CarsCount)
        };
    }

    private static Question CreateByPresentColor(Board board)
    {
        var present = board.PresentColors().ToList();
        if (present.Count == 0)
            return new Question(QuestionType.TotalCars, "Сколько всего машин на площадке?", 0);

        var rnd = Random.Shared;
        var color = present[rnd.Next(present.Count)];
        int count = board.CountByColor(color);
        string text = color switch
        {
            CarColor.Green  => "Сколько зелёных машинок?",
            CarColor.Red    => "Сколько красных машинок?",
            CarColor.Yellow => "Сколько жёлтых машинок?",
            CarColor.White  => "Сколько белых машинок?",
            _ => $"Сколько машин цвета {color}?"
        };
        return new Question(QuestionType.CountByRandomColor, text, count, color);
    }
}
