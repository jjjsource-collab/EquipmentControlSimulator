namespace EquipmentControlSimulator.ViewModels;

public sealed class LogEntryViewModel
{
    public LogEntryViewModel(DateTime timestamp, string level, string message)
    {
        Timestamp = timestamp;
        Level = level;
        Message = message;
    }

    public DateTime Timestamp { get; }

    public string TimeText => Timestamp.ToString("HH:mm:ss");

    public string Level { get; }

    public string Message { get; }
}
