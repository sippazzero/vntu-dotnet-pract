namespace ParcelTracker;

public class Tracker<T>
    where T : IShipment
{
    private readonly List<T> _shipments = [];
    private Func<T, decimal>? _tariff;

    public event EventHandler<StatusChangedEventArgs<T>>? StatusChanged;

    public void Add(T item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_shipments.Any(shipment =>
                string.Equals(shipment.TrackingNumber, item.TrackingNumber, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("Посилка з таким номером уже існує.");
        }

        _shipments.Add(item);
    }

    public bool AdvanceStatus(string trackingNumber)
    {
        int shipmentIndex = _shipments.FindIndex(item =>
            string.Equals(item.TrackingNumber, trackingNumber, StringComparison.OrdinalIgnoreCase));

        if (shipmentIndex < 0)
        {
            return false;
        }

        T shipment = _shipments[shipmentIndex];
        if (shipment.Status == ShipmentStatus.Received)
        {
            return false;
        }

        ShipmentStatus oldStatus = shipment.Status;
        shipment.Status = (ShipmentStatus)((int)oldStatus + 1);
        _shipments[shipmentIndex] = shipment;
        OnStatusChanged(new StatusChangedEventArgs<T>(shipment, oldStatus, shipment.Status));
        return true;
    }

    public decimal GetCost(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return _tariff?.Invoke(item) ?? item.WeightKg * 40m;
    }

    public void ForEach(Action<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        foreach (T shipment in _shipments)
        {
            action(shipment);
        }
    }

    public void SetTariff(Func<T, decimal>? tariff) => _tariff = tariff;

    protected virtual void OnStatusChanged(StatusChangedEventArgs<T> eventArgs) =>
        StatusChanged?.Invoke(this, eventArgs);
}
