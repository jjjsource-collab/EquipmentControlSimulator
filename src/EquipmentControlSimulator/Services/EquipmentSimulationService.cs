using EquipmentControlSimulator.Models;

namespace EquipmentControlSimulator.Services;

public sealed class EquipmentSimulationService : IEquipmentSimulationService
{
    private const double HomeX = 105;
    private const double HomeY = 96;

    public async Task RunAsync(
        IProgress<SimulationFrame> progress,
        double speedMultiplier,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(progress);

        var speed = Math.Clamp(speedMultiplier, 0.5, 2.0);
        var state = new SimulationState
        {
            X = HomeX,
            Y = HomeY,
            DoorClosed = true
        };

        Publish(progress, state, SequenceStepKind.Initialize, 2, "Controller initialization started.");
        await DelayAsync(420, speed, cancellationToken);

        state.ServoOn = true;
        Publish(progress, state, SequenceStepKind.Initialize, 8, "Servo drive enabled.");
        await DelayAsync(480, speed, cancellationToken);

        Publish(progress, state, SequenceStepKind.Home, 12, "Searching X/Y home position.");
        await AnimateAsync(
            progress,
            state,
            SequenceStepKind.Home,
            startX: 220,
            endX: HomeX,
            startY: 142,
            endY: HomeY,
            progressStart: 12,
            progressEnd: 23,
            durationMs: 900,
            speed: speed,
            message: "Stage homing in progress.",
            cancellationToken: cancellationToken);

        Publish(progress, state, SequenceStepKind.Load, 26, "Loading workpiece into fixture.");
        await DelayAsync(380, speed, cancellationToken);
        state.ProductDetected = true;
        Publish(progress, state, SequenceStepKind.Load, 31, "Product sensor detected the workpiece.");
        await DelayAsync(350, speed, cancellationToken);
        state.VacuumOn = true;
        Publish(progress, state, SequenceStepKind.Load, 36, "Vacuum clamp enabled.");
        await DelayAsync(450, speed, cancellationToken);

        Publish(progress, state, SequenceStepKind.Align, 39, "Moving to alignment position.");
        await AnimateAsync(
            progress,
            state,
            SequenceStepKind.Align,
            state.X,
            360,
            state.Y,
            122,
            39,
            49,
            durationMs: 900,
            speed: speed,
            message: "Alignment motion in progress.",
            cancellationToken: cancellationToken);
        Publish(progress, state, SequenceStepKind.Align, 51, "Alignment completed.");
        await DelayAsync(360, speed, cancellationToken);

        state.InspectionBusy = true;
        Publish(progress, state, SequenceStepKind.Inspect, 53, "Inspection scan started.");

        const int rowCount = 4;
        for (var row = 0; row < rowCount; row++)
        {
            var fromX = row % 2 == 0 ? 195 : 535;
            var toX = row % 2 == 0 ? 535 : 195;
            var y = 126 + (row * 48);
            var startProgress = 53 + (row * 7.5);
            var endProgress = startProgress + 7.5;

            await AnimateScanRowAsync(
                progress,
                state,
                fromX,
                toX,
                y,
                startProgress,
                endProgress,
                900,
                speed,
                row + 1,
                cancellationToken);
        }

        state.CameraTrigger = false;
        state.InspectionBusy = false;
        Publish(progress, state, SequenceStepKind.Inspect, 84, "Image analysis completed.");
        await DelayAsync(450, speed, cancellationToken);

        Publish(progress, state, SequenceStepKind.Unload, 87, "Returning stage for unload.");
        await AnimateAsync(
            progress,
            state,
            SequenceStepKind.Unload,
            state.X,
            HomeX,
            state.Y,
            HomeY,
            87,
            94,
            durationMs: 700,
            speed: speed,
            message: "Stage returning to unload position.",
            cancellationToken: cancellationToken);

        state.VacuumOn = false;
        Publish(progress, state, SequenceStepKind.Unload, 96, "Vacuum clamp released.");
        await DelayAsync(320, speed, cancellationToken);
        state.ProductDetected = false;
        Publish(progress, state, SequenceStepKind.Unload, 98, "Workpiece unloaded.");
        await DelayAsync(340, speed, cancellationToken);

        Publish(progress, state, SequenceStepKind.Complete, 100, "Automatic cycle completed.");
    }

    private static async Task AnimateAsync(
        IProgress<SimulationFrame> progress,
        SimulationState state,
        SequenceStepKind step,
        double startX,
        double endX,
        double startY,
        double endY,
        double progressStart,
        double progressEnd,
        int durationMs,
        double speed,
        string message,
        CancellationToken cancellationToken)
    {
        const int frames = 54;
        var frameDelay = Math.Max(8, durationMs / frames);

        for (var frame = 0; frame <= frames; frame++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var ratio = EaseInOut(frame / (double)frames);
            state.X = Lerp(startX, endX, ratio);
            state.Y = Lerp(startY, endY, ratio);
            var totalProgress = Lerp(progressStart, progressEnd, frame / (double)frames);

            Publish(progress, state, step, totalProgress, message);
            await DelayAsync(frameDelay, speed, cancellationToken);
        }
    }

    private static async Task AnimateScanRowAsync(
        IProgress<SimulationFrame> progress,
        SimulationState state,
        double startX,
        double endX,
        double y,
        double progressStart,
        double progressEnd,
        int durationMs,
        double speed,
        int rowNumber,
        CancellationToken cancellationToken)
    {
        const int frames = 60;
        var frameDelay = Math.Max(8, durationMs / frames);

        state.X = startX;
        state.Y = y;

        for (var frame = 0; frame <= frames; frame++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var ratio = EaseInOut(frame / (double)frames);
            state.X = Lerp(startX, endX, ratio);
            state.Y = y;
            state.CameraTrigger = frame % 12 < 4;

            var totalProgress = Lerp(progressStart, progressEnd, frame / (double)frames);
            Publish(
                progress,
                state,
                SequenceStepKind.Inspect,
                totalProgress,
                $"Scanning inspection row {rowNumber}/{4}.");

            await DelayAsync(frameDelay, speed, cancellationToken);
        }
    }

    private static void Publish(
        IProgress<SimulationFrame> progress,
        SimulationState state,
        SequenceStepKind step,
        double totalProgress,
        string message)
    {
        progress.Report(new SimulationFrame(
            step,
            state.X,
            state.Y,
            Math.Clamp(totalProgress, 0, 100),
            state.ServoOn,
            state.DoorClosed,
            state.VacuumOn,
            state.ProductDetected,
            state.CameraTrigger,
            state.InspectionBusy,
            message));
    }

    private static Task DelayAsync(int milliseconds, double speed, CancellationToken cancellationToken)
    {
        var adjusted = Math.Max(1, (int)Math.Round(milliseconds / speed));
        return Task.Delay(adjusted, cancellationToken);
    }

    private static double Lerp(double start, double end, double ratio) =>
        start + ((end - start) * ratio);

    private static double EaseInOut(double value) =>
        value < 0.5
            ? 2 * value * value
            : 1 - (Math.Pow(-2 * value + 2, 2) / 2);

    private sealed class SimulationState
    {
        public double X { get; set; }

        public double Y { get; set; }

        public bool ServoOn { get; set; }

        public bool DoorClosed { get; set; }

        public bool VacuumOn { get; set; }

        public bool ProductDetected { get; set; }

        public bool CameraTrigger { get; set; }

        public bool InspectionBusy { get; set; }
    }
}
