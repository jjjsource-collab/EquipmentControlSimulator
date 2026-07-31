using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EquipmentControlSimulator.Models;
using EquipmentControlSimulator.Services;

namespace EquipmentControlSimulator.ViewModels;

public partial class MainViewModel : ObservableObject, IDisposable
{
    private const double MinimumStageX = 105;
    private const double MaximumStageX = 535;

    private readonly IEquipmentSimulationService _simulationService;
    private CancellationTokenSource? _sequenceCancellation;
    private string _lastFrameMessage = string.Empty;
    private bool _isDisposed;

    public MainViewModel(IEquipmentSimulationService simulationService)
    {
        _simulationService = simulationService;

        InitializeIoPoints();
        InitializeSequenceSteps();
        AddLog("INFO", "Simulation controller is ready.");
    }

    public ObservableCollection<IoPointViewModel> IoPoints { get; } = [];

    public ObservableCollection<SequenceStepViewModel> SequenceSteps { get; } = [];

    public ObservableCollection<LogEntryViewModel> Logs { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    [NotifyCanExecuteChangedFor(nameof(StopCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand))]
    [NotifyCanExecuteChangedFor(nameof(JogLeftCommand))]
    [NotifyCanExecuteChangedFor(nameof(JogRightCommand))]
    private bool isRunning;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand))]
    [NotifyCanExecuteChangedFor(nameof(JogLeftCommand))]
    [NotifyCanExecuteChangedFor(nameof(JogRightCommand))]
    private bool hasEmergency;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    [NotifyCanExecuteChangedFor(nameof(JogLeftCommand))]
    [NotifyCanExecuteChangedFor(nameof(JogRightCommand))]
    private bool isAutoMode = true;

    [ObservableProperty]
    private string machineState = "IDLE";

    [ObservableProperty]
    private string currentStepName = "READY";

    [ObservableProperty]
    private string statusMessage = "Automatic operation is ready.";

    [ObservableProperty]
    private double stageX = MinimumStageX;

    [ObservableProperty]
    private double stageY = 96;

    [ObservableProperty]
    private double progress;

    [ObservableProperty]
    private double simulationSpeed = 1.0;

    [ObservableProperty]
    private bool productDetected;

    [ObservableProperty]
    private bool cameraTrigger;

    [ObservableProperty]
    private bool inspectionBusy;

    [ObservableProperty]
    private string lastResult = "READY";

    [ObservableProperty]
    private bool isLastResultNg;

    [ObservableProperty]
    private int runCount;

    [ObservableProperty]
    private int okCount;

    [ObservableProperty]
    private int ngCount;

    [ObservableProperty]
    private string cycleTime = "0.0 s";

    private bool CanStart() => !IsRunning && !HasEmergency && IsAutoMode;

    private bool CanStop() => IsRunning;

    private bool CanReset() => !IsRunning;

    private bool CanJog() => !IsRunning && !HasEmergency && !IsAutoMode;

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartAsync()
    {
        _sequenceCancellation?.Dispose();
        _sequenceCancellation = new CancellationTokenSource();

        IsRunning = true;
        MachineState = "RUNNING";
        CurrentStepName = "INITIALIZE";
        StatusMessage = "Automatic sequence is running.";
        Progress = 0;
        LastResult = "INSPECTING";
        IsLastResultNg = false;
        _lastFrameMessage = string.Empty;
        ResetSequenceVisuals();
        AddLog("RUN", "Automatic cycle started.");

        var stopwatch = Stopwatch.StartNew();
        var progressReporter = new Progress<SimulationFrame>(ApplyFrame);

        try
        {
            await _simulationService.RunAsync(
                progressReporter,
                SimulationSpeed,
                _sequenceCancellation.Token);

            stopwatch.Stop();
            CycleTime = $"{stopwatch.Elapsed.TotalSeconds:F1} s";
            CompleteCycle();
        }
        catch (OperationCanceledException)
        {
            stopwatch.Stop();

            if (!HasEmergency)
            {
                MachineState = "STOPPED";
                CurrentStepName = "STOPPED";
                StatusMessage = "The sequence was stopped by the operator.";
                LastResult = "CANCELLED";
                AddLog("WARN", "Automatic cycle stopped.");
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            HasEmergency = true;
            MachineState = "ERROR";
            CurrentStepName = "ERROR";
            StatusMessage = "An unexpected simulation error occurred.";
            LastResult = "ERROR";
            IsLastResultNg = true;
            SetIo(6, true);
            AddLog("ERROR", ex.Message);
        }
        finally
        {
            IsRunning = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanStop))]
    private void Stop()
    {
        MachineState = "STOPPING";
        StatusMessage = "Stopping after the current motion frame.";
        AddLog("WARN", "Stop command requested.");
        _sequenceCancellation?.Cancel();
    }

    [RelayCommand(CanExecute = nameof(CanReset))]
    private void Reset()
    {
        _sequenceCancellation?.Cancel();

        HasEmergency = false;
        MachineState = "IDLE";
        CurrentStepName = "READY";
        StatusMessage = "Controller reset completed.";
        StageX = MinimumStageX;
        StageY = 96;
        Progress = 0;
        ProductDetected = false;
        CameraTrigger = false;
        InspectionBusy = false;
        LastResult = "READY";
        IsLastResultNg = false;
        CycleTime = "0.0 s";

        foreach (var io in IoPoints)
        {
            io.IsOn = false;
        }

        SetIo(1, true);
        ResetSequenceVisuals();
        AddLog("INFO", "Controller reset and alarms cleared.");
    }

    [RelayCommand]
    private void Emergency()
    {
        _sequenceCancellation?.Cancel();

        HasEmergency = true;
        MachineState = "EMERGENCY";
        CurrentStepName = "E-STOP";
        StatusMessage = "Emergency stop is active. Press RESET after checking safety.";
        InspectionBusy = false;
        CameraTrigger = false;
        LastResult = "ABORTED";
        IsLastResultNg = true;

        SetIo(3, false);
        SetIo(4, false);
        SetIo(5, false);
        SetIo(6, true);
        AddLog("ALARM", "Emergency stop activated.");
    }

    [RelayCommand(CanExecute = nameof(CanJog))]
    private void JogLeft()
    {
        StageX = Math.Max(MinimumStageX, StageX - 25);
        StatusMessage = $"Manual jog X- : {StageX:F0} px";
        AddLog("JOG", "Manual X-axis jog negative.");
    }

    [RelayCommand(CanExecute = nameof(CanJog))]
    private void JogRight()
    {
        StageX = Math.Min(MaximumStageX, StageX + 25);
        StatusMessage = $"Manual jog X+ : {StageX:F0} px";
        AddLog("JOG", "Manual X-axis jog positive.");
    }

    [RelayCommand]
    private void Exit()
    {
        AddLog("INFO", "Application exit requested.");
        _sequenceCancellation?.Cancel();
        _sequenceCancellation?.Dispose();
        _sequenceCancellation = null;

        Application.Current.Shutdown();
    }

    partial void OnIsAutoModeChanged(bool value)
    {
        StatusMessage = value
            ? "Automatic operation is ready."
            : "Manual mode selected. Use the jog buttons.";

        AddLog("MODE", value ? "AUTO mode selected." : "MANUAL mode selected.");
    }

    private void ApplyFrame(SimulationFrame frame)
    {
        StageX = frame.StageX;
        StageY = frame.StageY;
        Progress = frame.Progress;
        ProductDetected = frame.ProductDetected;
        CameraTrigger = frame.CameraTrigger;
        InspectionBusy = frame.InspectionBusy;
        CurrentStepName = frame.Step.ToString().ToUpperInvariant();
        StatusMessage = frame.Message;

        SetIo(0, frame.ServoOn);
        SetIo(1, frame.DoorClosed);
        SetIo(2, frame.ProductDetected);
        SetIo(3, frame.VacuumOn);
        SetIo(4, frame.CameraTrigger);
        SetIo(5, frame.InspectionBusy);
        SetIo(6, HasEmergency);

        UpdateSequenceVisuals(frame.Step);

        if (!string.Equals(_lastFrameMessage, frame.Message, StringComparison.Ordinal))
        {
            _lastFrameMessage = frame.Message;
            AddLog(frame.Step == SequenceStepKind.Inspect ? "SCAN" : "SEQ", frame.Message);
        }
    }

    private void CompleteCycle()
    {
        RunCount++;

        var isNg = RunCount % 4 == 0;
        IsLastResultNg = isNg;
        LastResult = isNg ? "NG" : "OK";

        if (isNg)
        {
            NgCount++;
            AddLog("RESULT", "Inspection result: NG (simulation sample)." );
        }
        else
        {
            OkCount++;
            AddLog("RESULT", "Inspection result: OK.");
        }

        MachineState = "COMPLETE";
        CurrentStepName = "COMPLETE";
        StatusMessage = "Automatic cycle completed. Ready for the next product.";
        Progress = 100;

        foreach (var step in SequenceSteps)
        {
            step.State = SequenceVisualState.Completed;
        }
    }

    private void UpdateSequenceVisuals(SequenceStepKind currentStep)
    {
        foreach (var step in SequenceSteps)
        {
            step.State = step.Kind < currentStep
                ? SequenceVisualState.Completed
                : step.Kind == currentStep
                    ? SequenceVisualState.Current
                    : SequenceVisualState.Pending;
        }
    }

    private void ResetSequenceVisuals()
    {
        foreach (var step in SequenceSteps)
        {
            step.State = SequenceVisualState.Pending;
        }
    }

    private void SetIo(int index, bool isOn)
    {
        if (index >= 0 && index < IoPoints.Count)
        {
            IoPoints[index].IsOn = isOn;
        }
    }

    private void AddLog(string level, string message)
    {
        Logs.Insert(0, new LogEntryViewModel(DateTime.Now, level, message));

        while (Logs.Count > 80)
        {
            Logs.RemoveAt(Logs.Count - 1);
        }
    }

    private void InitializeIoPoints()
    {
        IoPoints.Add(new("X000", "SERVO READY", "IN"));
        IoPoints.Add(new("X001", "DOOR CLOSED", "IN"));
        IoPoints.Add(new("X002", "PRODUCT SENSOR", "IN"));
        IoPoints.Add(new("Y000", "VACUUM CLAMP", "OUT"));
        IoPoints.Add(new("Y001", "CAMERA TRIGGER", "OUT"));
        IoPoints.Add(new("M000", "INSPECTION BUSY", "MEM"));
        IoPoints.Add(new("A000", "ALARM", "ALM"));

        IoPoints[1].IsOn = true;
    }

    private void InitializeSequenceSteps()
    {
        SequenceSteps.Add(new(1, SequenceStepKind.Initialize, "INITIALIZE", "Controller and servo check"));
        SequenceSteps.Add(new(2, SequenceStepKind.Home, "HOME", "X/Y origin return"));
        SequenceSteps.Add(new(3, SequenceStepKind.Load, "LOAD", "Product loading and clamp"));
        SequenceSteps.Add(new(4, SequenceStepKind.Align, "ALIGN", "Move to alignment position"));
        SequenceSteps.Add(new(5, SequenceStepKind.Inspect, "INSPECT", "Camera raster scan"));
        SequenceSteps.Add(new(6, SequenceStepKind.Unload, "UNLOAD", "Release and unload product"));
        SequenceSteps.Add(new(7, SequenceStepKind.Complete, "COMPLETE", "Cycle completion"));
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _sequenceCancellation?.Cancel();
        _sequenceCancellation?.Dispose();
        GC.SuppressFinalize(this);
    }
}
