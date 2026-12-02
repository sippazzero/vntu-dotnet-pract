namespace ParcelTracker;

public sealed class Parcel : IShipment
{
    public Parcel(string trackingNumber, string recipient, decimal weightKg)
    {
        if (string.IsNullOrWhiteSpace(trackingNumber))
        {
            throw new ArgumentException("Номер відстеження не може бути порожнім.", nameof(trackingNumber));
        }

        if (string.IsNullOrWhiteSpace(recipient))
        {
            throw new ArgumentException("Ім'я одержувача не може бути порожнім.", nameof(recipient));
        }

        if (weightKg <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(weightKg), "Вага має бути більшою за нуль.");
        }

        TrackingNumber = trackingNumber.Trim();
        Recipient = recipient.Trim();
        WeightKg = weightKg;
        Status = ShipmentStatus.Created;
    }

    public string TrackingNumber { get; }
    public string Recipient { get; }
    public decimal WeightKg { get; }
    public ShipmentStatus Status { get; set; }
}
