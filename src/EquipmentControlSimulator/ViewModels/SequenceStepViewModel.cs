using CommunityToolkit.Mvvm.ComponentModel;
using EquipmentControlSimulator.Models;

namespace EquipmentControlSimulator.ViewModels;

public partial class SequenceStepViewModel : ObservableObject
{
    public SequenceStepViewModel(int number, SequenceStepKind kind, string name, string description)
    {
        Number = number;
        Kind = kind;
        Name = name;
        Description = description;
    }

    public int Number { get; }

    public SequenceStepKind Kind { get; }

    public string Name { get; }

    public string Description { get; }

    [ObservableProperty]
    private SequenceVisualState state = SequenceVisualState.Pending;
}
