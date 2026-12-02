using System.Globalization;

namespace ParcelTracker;

public sealed class Menu
{
    private readonly Tracker<Parcel> _tracker;
    private readonly List<string> _history = [];
    private string _tariffName = "стандартний";

    public Menu(Tracker<Parcel> tracker)
    {
        _tracker = tracker;
        _tracker.StatusChanged += SendStatusSms;
        _tracker.StatusChanged += (_, eventArgs) =>
            _history.Add(
                $"{eventArgs.Shipment.TrackingNumber}: {eventArgs.OldStatus} → {eventArgs.NewStatus}");
    }

    public void Run()
    {
        while (true)
        {
            ShowMenu();
            int? choice = ReadInteger("Ваш вибір: ", 0, 5);

            if (!choice.HasValue || choice.Value == 0)
            {
                Console.WriteLine("Роботу завершено.");
                return;
            }

            switch (choice.Value)
            {
                case 1:
                    AddParcel();
                    break;
                case 2:
                    ShowParcels();
                    break;
                case 3:
                    AdvanceStatus();
                    break;
                case 4:
                    ChooseTariff();
                    break;
                case 5:
                    ShowHistory();
                    break;
            }
        }
    }

    private static void ShowMenu()
    {
        Console.WriteLine();
        Console.WriteLine("0 — Вихід");
        Console.WriteLine("1 — Додати посилку");
        Console.WriteLine("2 — Показати посилки");
        Console.WriteLine("3 — Оновити статус посилки");
        Console.WriteLine("4 — Обрати тариф");
        Console.WriteLine("5 — Показати історію статусів");
    }

    private void AddParcel()
    {
        string? trackingNumber = ReadNonEmpty("Номер відстеження: ");
        string? recipient = ReadNonEmpty("Одержувач: ");
        decimal? weightKg = ReadPositiveDecimal("Вага (кг): ");

        if (trackingNumber is null || recipient is null || !weightKg.HasValue)
        {
            return;
        }

        try
        {
            _tracker.Add(new Parcel(trackingNumber, recipient, weightKg.Value));
            Console.WriteLine("Посилку додано.");
        }
        catch (ArgumentException exception)
        {
            Console.WriteLine($"Не вдалося додати посилку: {exception.Message}");
        }
    }

    private void ShowParcels()
    {
        Console.WriteLine($"Посилки (тариф: {_tariffName})");
        bool hasShipments = false;

        _tracker.ForEach(parcel =>
        {
            hasShipments = true;
            Console.WriteLine(
                $"{parcel.TrackingNumber}: {parcel.Status}, {FormatDecimal(parcel.WeightKg)} кг, "
                + $"{FormatDecimal(_tracker.GetCost(parcel))} грн, одержувач: {parcel.Recipient}");
        });

        if (!hasShipments)
        {
            Console.WriteLine("Посилок поки немає.");
        }
    }

    private void AdvanceStatus()
    {
        string? trackingNumber = ReadNonEmpty("Номер відстеження: ");
        if (trackingNumber is null)
        {
            return;
        }

        if (!_tracker.AdvanceStatus(trackingNumber))
        {
            Console.WriteLine("Посилку не знайдено або вона вже отримана.");
        }
    }

    private void ChooseTariff()
    {
        Console.WriteLine("0 — Стандартний (40 грн/кг)");
        Console.WriteLine("1 — Фіксований (70 грн)");
        Console.WriteLine("2 — Експрес (100 грн + 60 грн/кг)");
        Console.WriteLine("3 — Акційний (знижка 20% від стандартного)");
        int? choice = ReadInteger("Ваш вибір: ", 0, 3);

        if (!choice.HasValue)
        {
            return;
        }

        switch (choice.Value)
        {
            case 0:
                _tracker.SetTariff(null);
                _tariffName = "стандартний";
                break;
            case 1:
                _tracker.SetTariff(_ => 70m);
                _tariffName = "фіксований";
                break;
            case 2:
                _tracker.SetTariff(parcel => 100m + parcel.WeightKg * 60m);
                _tariffName = "експрес";
                break;
            case 3:
                _tracker.SetTariff(parcel => parcel.WeightKg * 40m * 0.8m);
                _tariffName = "акційний";
                break;
        }

        Console.WriteLine($"Обрано тариф: {_tariffName}.");
    }

    private void ShowHistory()
    {
        if (_history.Count == 0)
        {
            Console.WriteLine("Історія статусів порожня.");
            return;
        }

        Console.WriteLine("Історія статусів:");
        foreach (string entry in _history)
        {
            Console.WriteLine(entry);
        }
    }

    private static void SendStatusSms(object? sender, StatusChangedEventArgs<Parcel> eventArgs)
    {
        string statusMessage = eventArgs.NewStatus switch
        {
            ShipmentStatus.InTransit => "у дорозі",
            ShipmentStatus.Arrived => "прибула до пункту видачі",
            ShipmentStatus.Received => "отримана",
            _ => eventArgs.NewStatus.ToString()
        };

        Console.WriteLine(
            $"SMS для {eventArgs.Shipment.Recipient}: посилка {eventArgs.Shipment.TrackingNumber} {statusMessage}.");
    }

    private static string? ReadNonEmpty(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (input is null)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(input))
            {
                return input.Trim();
            }

            Console.WriteLine("Значення не може бути порожнім.");
        }
    }

    private static int? ReadInteger(string prompt, int minimum, int maximum)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (input is null)
            {
                return null;
            }

            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                && value >= minimum
                && value <= maximum)
            {
                return value;
            }

            Console.WriteLine($"Введіть ціле число від {minimum} до {maximum}.");
        }
    }

    private static decimal? ReadPositiveDecimal(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (input is null)
            {
                return null;
            }

            string normalizedInput = input.Trim().Replace(',', '.');
            const NumberStyles numberStyles = NumberStyles.AllowLeadingSign
                | NumberStyles.AllowDecimalPoint
                | NumberStyles.AllowLeadingWhite
                | NumberStyles.AllowTrailingWhite;

            if (decimal.TryParse(
                    normalizedInput,
                    numberStyles,
                    CultureInfo.InvariantCulture,
                    out decimal weightKg)
                && weightKg > 0)
            {
                return weightKg;
            }

            Console.WriteLine("Введіть коректну вагу, більшу за нуль (можна використати кому або крапку).");
        }
    }

    private static string FormatDecimal(decimal value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);
}
