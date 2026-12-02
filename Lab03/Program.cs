namespace ParcelTracker;

internal static class Program
{
    private static void Main()
    {
        Tracker<Parcel> tracker = new();
        tracker.Add(new Parcel("UA-1001", "Олена", 2m));
        tracker.Add(new Parcel("UA-1002", "Андрій", 1.5m));
        tracker.Add(new Parcel("UA-1003", "Марія", 0.75m));

        new Menu(tracker).Run();
    }
}
