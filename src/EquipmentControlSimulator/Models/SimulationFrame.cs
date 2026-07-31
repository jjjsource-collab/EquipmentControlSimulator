namespace EquipmentControlSimulator.Models;

public sealed record SimulationFrame(
    SequenceStepKind Step,
    double StageX,
    double StageY,
    double Progress,
    bool ServoOn,
    bool DoorClosed,
    bool VacuumOn,
    bool ProductDetected,
    bool CameraTrigger,
    bool InspectionBusy,
    string Message);
