using System.Diagnostics;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace ServerMonitor;

internal static class Program
{
    private const string ReportFileName = "server-report.json";
    private static readonly ServerInfo[] Servers =
    [
        new("web-01", "Центр", 500),
        new("web-02", "Захід", 600),
        new("web-03", "Схід", 700),
        new("web-04", "Резервний", 400)
    ];

    private static readonly (string Name, int DelayMs)[] Sources =
    [
        ("web-01", 1800),
        ("web-02", 1400),
        ("web-03", 1000),
        ("web-04", 700)
    ];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    private static List<LogEntry> _logs = [];

    private static async Task Main()
    {
        bool isRunning = true;

        while (isRunning)
        {
            ShowMenu();
            int choice = ReadInteger("Ваш вибір: ", 0, 8);

            isRunning = choice switch
            {
                1 => await LoadLogsAsync(parallel: true),
                2 => await LoadLogsAsync(parallel: false),
                3 => ShowServerStatistics(),
                4 => ShowSlaViolations(),
                5 => ShowEndpointErrors(),
                6 => CheckServerSla(),
                7 => await SaveReportAsync(),
                0 => false,
                _ => true
            };
        }

        Console.WriteLine("Роботу завершено.");
    }

    private static void ShowMenu()
    {
        Console.WriteLine();
        Console.WriteLine("=== Моніторинг вебсерверів ===");
        Console.WriteLine("0 — Вихід");
        Console.WriteLine("1 — Завантажити журнали (одночасно)");
        Console.WriteLine("2 — Завантажити журнали (послідовно)");
        Console.WriteLine("3 — Статистика по серверах");
        Console.WriteLine("4 — Порушення SLA");
        Console.WriteLine("5 — Помилки за ендпоінтом");
        Console.WriteLine("6 — Перевірити SLA сервера");
        Console.WriteLine("7 — Зберегти статистику у JSON");
    }

    private static async Task<bool> LoadLogsAsync(bool parallel)
    {
        Console.WriteLine(parallel ? "Завантаження журналів одночасно..." : "Завантаження журналів послідовно...");
        Stopwatch stopwatch = Stopwatch.StartNew();
        List<LogEntry> combinedLogs = [];

        if (parallel)
        {
            Task<List<LogEntry>>[] tasks = Sources
                .Select(source => LogDataSource.LoadLogsAsync(source.Name, source.DelayMs))
                .ToArray();
            List<LogEntry>[] parts = await Task.WhenAll(tasks);
            combinedLogs = parts.SelectMany(part => part).ToList();
        }
        else
        {
            foreach ((string name, int delayMs) in Sources)
            {
                List<LogEntry> part = await LogDataSource.LoadLogsAsync(name, delayMs);
                combinedLogs.AddRange(part);
            }
        }

        stopwatch.Stop();
        _logs = combinedLogs;
        Console.WriteLine($"Завантажено записів: {_logs.Count}; час: {stopwatch.ElapsedMilliseconds} мс.");
        return true;
    }

    private static bool ShowServerStatistics()
    {
        if (!HasLogs())
        {
            return true;
        }

        Console.WriteLine("Статистика по серверах:");
        foreach (ServerStatistics stats in GetServerStatistics())
        {
            if (stats.AverageResponseMs is null || stats.MaxResponseMs is null)
            {
                Console.WriteLine($"{stats.Name} ({stats.Region}): немає запитів.");
                continue;
            }

            Console.WriteLine(
                $"{stats.Name} ({stats.Region}): INFO {stats.InfoCount}, WARN {stats.WarnCount}, "
                + $"ERROR {stats.ErrorCount}; середній час {stats.AverageResponseMs.Value:F1} мс, "
                + $"максимальний {stats.MaxResponseMs} мс.");
        }

        return true;
    }

    private static List<ServerStatistics> GetServerStatistics()
    {
        var stats =
            from server in Servers
            join log in _logs on server.Name equals log.Server into serverLogs
            select new ServerStatistics(
                server.Name,
                server.Region,
                serverLogs.Count(entry => entry.Level == "INFO"),
                serverLogs.Count(entry => entry.Level == "WARN"),
                serverLogs.Count(entry => entry.Level == "ERROR"),
                serverLogs.Any() ? serverLogs.Average(entry => entry.ResponseMs) : null,
                serverLogs.Any() ? serverLogs.Max(entry => entry.ResponseMs) : null);

        return stats.ToList();
    }

    private static bool ShowSlaViolations()
    {
        if (!HasLogs())
        {
            return true;
        }

        var violations =
            (from log in _logs
             join server in Servers on log.Server equals server.Name
             where log.ResponseMs > server.SlaMs
             orderby log.Server, log.ResponseMs descending
             select new
             {
                 log.Server,
                 log.Time,
                 log.Endpoint,
                 log.ResponseMs,
                 server.SlaMs
             }).ToList();

        if (!violations.Any())
        {
            Console.WriteLine("Порушень SLA не знайдено.");
            return true;
        }

        foreach (var violation in violations)
        {
            Console.WriteLine(
                $"{violation.Server}: {violation.Endpoint}, {violation.ResponseMs} мс "
                + $"(SLA {violation.SlaMs} мс), {violation.Time:HH:mm:ss}");
        }

        return true;
    }

    private static bool ShowEndpointErrors()
    {
        if (!HasLogs())
        {
            return true;
        }

        string? endpoint = ReadNonEmpty("Ендпоінт (наприклад, /api/orders): ");
        if (endpoint is null)
        {
            return false;
        }

        var errors = _logs
            .Where(log => log.Level == "ERROR"
                && string.Equals(log.Endpoint, endpoint, StringComparison.OrdinalIgnoreCase))
            .OrderBy(log => log.Time)
            .Select(log => new { log.Time, log.Server, log.Endpoint, log.ResponseMs })
            .ToList();

        if (errors.Count == 0)
        {
            Console.WriteLine("Помилок для цього ендпоінта не знайдено.");
            return true;
        }

        foreach (var error in errors)
        {
            Console.WriteLine($"{error.Time:yyyy-MM-dd HH:mm:ss} {error.Server} {error.Endpoint}: {error.ResponseMs} мс");
        }

        return true;
    }

    private static bool CheckServerSla()
    {
        if (!HasLogs())
        {
            return true;
        }

        string? name = ReadNonEmpty("Назва сервера: ");
        if (name is null)
        {
            return false;
        }

        ServerInfo? server = Servers.FirstOrDefault(item =>
            string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));

        if (server is null)
        {
            Console.WriteLine("Сервер не знайдено.");
            return true;
        }

        List<LogEntry> serverLogs = _logs
            .Where(log => string.Equals(log.Server, server.Name, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (!serverLogs.Any())
        {
            Console.WriteLine($"{server.Name}: немає даних для перевірки.");
            return true;
        }

        bool allWithinSla = serverLogs.All(log => log.ResponseMs <= server.SlaMs);
        Console.WriteLine(allWithinSla
            ? $"{server.Name}: усі запити вклалися в SLA ({server.SlaMs} мс)."
            : $"{server.Name}: є порушення SLA ({server.SlaMs} мс).");
        return true;
    }

    private static async Task<bool> SaveReportAsync()
    {
        if (!HasLogs())
        {
            return true;
        }

        var report = new
        {
            GeneratedAt = DateTime.Now,
            TotalLogEntries = _logs.Count,
            Servers = GetServerStatistics()
        };
        string json = JsonSerializer.Serialize(report, JsonOptions);

        try
        {
            await File.WriteAllTextAsync(ReportFileName, json);
            Console.WriteLine($"Звіт збережено у файл {ReportFileName}.");
        }
        catch (IOException exception)
        {
            Console.WriteLine($"Не вдалося зберегти звіт: {exception.Message}");
        }

        return true;
    }

    private static bool HasLogs()
    {
        if (_logs.Count > 0)
        {
            return true;
        }

        Console.WriteLine("Немає даних. Спочатку завантажте журнали (пункт 1 або 2).");
        return false;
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

    private static int ReadInteger(string prompt, int minimum, int maximum)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (input is null)
            {
                return 0;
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
}
