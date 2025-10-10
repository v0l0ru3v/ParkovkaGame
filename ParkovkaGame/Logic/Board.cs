using System.Linq;

namespace ParkovkaGame.Logic;

public sealed class Board
{
    public Location Location { get; }
    public Car?[] Slots { get; }

    public Board(Location location, Car?[] slots)
    {
        Location = location;
        Slots = slots;
    }

    public int TotalSpots => Slots.Length;
    public int FreeSpots  => Slots.Count(c => c is null);
    public int CarsCount  => Slots.Count(c => c is not null);
    public int CountByColor(CarColor color) => Slots.Count(c => c?.Color == color);

    public IEnumerable<CarColor> PresentColors() =>
        Slots.Where(c => c is not null).Select(c => c!.Color).Distinct();
}
