namespace ParkovkaGame.Logic;

public sealed class Location
{
    public string Name { get; }
    public int Capacity { get; }
    public string? BackgroundUri { get; } // путь к фону

    public Location(string name, int capacity, string? backgroundUri = null)
    {
        Name = name;
        Capacity = capacity;
        BackgroundUri = backgroundUri;
    }
}
