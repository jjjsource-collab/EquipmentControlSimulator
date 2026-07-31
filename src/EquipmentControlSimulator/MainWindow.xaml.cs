using EquipmentControlSimulator.Services;
using EquipmentControlSimulator.ViewModels;
using Wpf.Ui.Controls;

namespace EquipmentControlSimulator;

public partial class MainWindow : FluentWindow
{
    public MainWindow()
    {
        InitializeComponent();

        DataContext = new MainViewModel(new EquipmentSimulationService());
        Closed += OnWindowClosed;
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        if (DataContext is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }
}
