namespace ParcelTracker;

public sealed class StatusChangedEventArgs<T> : EventArgs
    where T : IShipment
{
    public StatusChangedEventArgs(T shipment, ShipmentStatus oldStatus, ShipmentStatus newStatus)
    {
        Shipment = shipment;
        OldStatus = oldStatus;
        NewStatus = newStatus;
    }

    public T Shipment { get; }
    public ShipmentStatus OldStatus { get; }
    public ShipmentStatus NewStatus { get; }
}
