using CommunityToolkit.Mvvm.ComponentModel;

namespace EquipmentControlSimulator.ViewModels;

public partial class IoPointViewModel : ObservableObject
{
    public IoPointViewModel(string address, string name, string direction)
    {
        Address = address;
        Name = name;
        Direction = direction;
    }

    public string Address { get; }

    public string Name { get; }

    public string Direction { get; }

    [ObservableProperty]
    private bool isOn;
}
