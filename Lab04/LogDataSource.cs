namespace ServerMonitor;

public static class LogDataSource
{
    public static async Task<List<LogEntry>> LoadLogsAsync(string server, int delayMs)
    {
        await Task.Delay(delayMs);
        DateTime now = DateTime.Now;

        return server switch
        {
            "web-01" =>
            [
                new(server, now.AddMinutes(-2), "INFO", "/api/orders", 120),
                new(server, now.AddMinutes(-4), "WARN", "/api/products", 480),
                new(server, now.AddMinutes(-6), "ERROR", "/api/login", 920),
                new(server, now.AddMinutes(-8), "INFO", "/api/orders", 180),
                new(server, now.AddMinutes(-10), "INFO", "/api/products", 210),
                new(server, now.AddMinutes(-12), "WARN", "/api/login", 650),
                new(server, now.AddMinutes(-14), "ERROR", "/api/orders", 1100),
                new(server, now.AddMinutes(-16), "INFO", "/api/health", 35)
            ],
            "web-02" =>
            [
                new(server, now.AddMinutes(-1), "INFO", "/api/orders", 300),
                new(server, now.AddMinutes(-3), "ERROR", "/api/products", 1250),
                new(server, now.AddMinutes(-5), "WARN", "/api/login", 740),
                new(server, now.AddMinutes(-7), "INFO", "/api/orders", 260),
                new(server, now.AddMinutes(-9), "INFO", "/api/products", 340),
                new(server, now.AddMinutes(-11), "ERROR", "/api/login", 980),
                new(server, now.AddMinutes(-13), "WARN", "/api/orders", 590),
                new(server, now.AddMinutes(-15), "INFO", "/api/health", 40)
            ],
            "web-03" =>
            [
                new(server, now.AddMinutes(-2), "INFO", "/api/products", 95),
                new(server, now.AddMinutes(-4), "WARN", "/api/orders", 510),
                new(server, now.AddMinutes(-6), "ERROR", "/api/login", 1500),
                new(server, now.AddMinutes(-8), "INFO", "/api/products", 130),
                new(server, now.AddMinutes(-10), "INFO", "/api/orders", 220),
                new(server, now.AddMinutes(-12), "WARN", "/api/login", 680),
                new(server, now.AddMinutes(-14), "ERROR", "/api/products", 1050),
                new(server, now.AddMinutes(-16), "INFO", "/api/health", 30)
            ],
            "web-04" => [],
            _ => throw new ArgumentException($"Невідомий сервер: {server}", nameof(server))
        };
    }
}
