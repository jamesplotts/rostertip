using Model;

namespace RosterTip
{
    internal static class Consist
    {
        // A steam engine's tender: the tender car coupled directly to it.
        public static bool IsTenderOf(Car tender, Car engine)
        {
            return tender != null && engine is SteamLocomotive && tender.CarType.IsTender
                && (engine.CoupledTo(Car.LogicalEnd.A) == tender || engine.CoupledTo(Car.LogicalEnd.B) == tender);
        }

        // The engine/tender partner of a car, or null.
        public static Car Partner(Car car)
        {
            foreach (Car.LogicalEnd end in new[] { Car.LogicalEnd.A, Car.LogicalEnd.B })
            {
                Car other = car.CoupledTo(end);
                if (other == null)
                    continue;
                if (IsTenderOf(other, car) || IsTenderOf(car, other))
                    return other;
            }
            return null;
        }
    }
}
