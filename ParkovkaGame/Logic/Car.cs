namespace ParkovkaGame.Logic;

public enum CarColor { Green, Red, Yellow, White }

public sealed class Car
{
    public CarColor Color { get; }
    public Car(CarColor color) => Color = color;
}
