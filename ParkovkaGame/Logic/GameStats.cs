namespace ParkovkaGame.Logic;

public sealed class GameStats
{
    public int TotalRounds { get; set; }
    public int CorrectAnswers { get; set; }
    public int BestStreak { get; set; }
    public double TotalSecondsPlayed { get; set; }
    public double Accuracy => TotalRounds == 0 ? 0 : (double)CorrectAnswers / TotalRounds;
}
