namespace ServerMonitor;

public sealed record LogEntry(
    string Server,
    DateTime Time,
    string Level,
    string Endpoint,
    int ResponseMs);

public sealed record ServerInfo(string Name, string Region, int SlaMs);

public sealed record ServerStatistics(
    string Name,
    string Region,
    int InfoCount,
    int WarnCount,
    int ErrorCount,
    double? AverageResponseMs,
    int? MaxResponseMs);
