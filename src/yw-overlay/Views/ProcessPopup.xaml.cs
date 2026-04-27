using System.Windows;
using YwOverlay.ViewModels;

namespace YwOverlay.Views;

public partial class ProcessPopup : Window
{
    private readonly OverlayViewModel _viewModel;

    public ProcessPopup(OverlayViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
    }

    public void UpdateData()
    {
        ProcessGrid.ItemsSource = _viewModel.Processes;
    }
}
