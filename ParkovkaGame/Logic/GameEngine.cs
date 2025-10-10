namespace ParkovkaGame.Logic;

public sealed class GameEngine
{
    public Difficulty Difficulty { get; }
    private readonly List<Location> _locations;
    private readonly List<Car> _catalog;

    public GameStats Stats { get; }
    private int _currentStreak;
    public int TimePerQuestion { get; }

    public GameEngine(Difficulty difficulty)
    {
        Difficulty = difficulty;
        _locations = Generators.CreateLocations(difficulty);
        _catalog   = Generators.CreateCarCatalog(difficulty);
        Stats      = StatsStorage.Load();

        TimePerQuestion = difficulty switch
        {
            Difficulty.Easy   => 25,
            Difficulty.Medium => 18,
            Difficulty.Hard   => 12,
            _ => 20
        };
    }

    public Board CreateBoard()
    {
        var loc = _locations[Random.Shared.Next(_locations.Count)];
        return Generators.GenerateBoard(loc, _catalog, Difficulty);
    }

    public Question CreateQuestion(Board board) => Question.Create(board, Difficulty);

    public void CommitAnswer(bool correct, double elapsedSeconds)
    {
        Stats.TotalRounds++;
        Stats.TotalSecondsPlayed += Math.Min(elapsedSeconds, TimePerQuestion);

        if (correct)
        {
            Stats.CorrectAnswers++;
            _currentStreak++;
            Stats.BestStreak = Math.Max(Stats.BestStreak, _currentStreak);
        }
        else
        {
            _currentStreak = 0;
        }
        StatsStorage.Save(Stats);
    }
}
