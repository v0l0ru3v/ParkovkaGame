namespace ParkovkaGame.Logic;

public enum Difficulty { Easy = 1, Medium = 2, Hard = 3 }

public static class Generators
{
    public static List<Location> CreateLocations(Difficulty diff)
    {
        var (minCap, maxCap) = diff switch
        {
            Difficulty.Easy   => (8, 12),
            Difficulty.Medium => (12, 18),
            Difficulty.Hard   => (16, 24),
            _ => (10, 16)
        };

        return new List<Location>
        {
            new("Город", Random.Shared.Next(minCap, maxCap + 1), "Assets/backgrounds/beton.png"),
            new("Пляж",  Random.Shared.Next(minCap, maxCap + 1), "Assets/backgrounds/sand.png"),
            new("Дача",  Random.Shared.Next(minCap, maxCap + 1), "Assets/backgrounds/grass.png"),
        };
    }

    public static List<Car> CreateCarCatalog(Difficulty diff)
    {
        var colors = new[] { CarColor.Green, CarColor.Red, CarColor.Yellow, CarColor.White };
        var catalog = new List<Car>();
        int perColor = diff switch { Difficulty.Easy => 3, Difficulty.Medium => 4, Difficulty.Hard => 5, _ => 3 };
        foreach (var c in colors)
            for (int i = 0; i < perColor; i++)
                catalog.Add(new Car(c));
        return catalog;
    }

    public static Board GenerateBoard(Location location, List<Car> catalog, Difficulty diff)
    {
        var rnd = Random.Shared;
        var slots = new Car?[location.Capacity];

        double emptyRatio = diff switch
        {
            Difficulty.Easy => 0.45,
            Difficulty.Medium => 0.35,
            Difficulty.Hard => 0.25,
            _ => 0.35
        };

        int empties = (int)Math.Round(location.Capacity * emptyRatio);
        int filled  = location.Capacity - empties;

        var positions = Enumerable.Range(0, location.Capacity).OrderBy(_ => rnd.Next()).ToArray();
        for (int i = 0; i < filled; i++)
        {
            var pos = positions[i];
            var car = catalog[rnd.Next(catalog.Count)];
            slots[pos] = new Car(car.Color);
        }

        return new Board(location, slots);
    }
}
