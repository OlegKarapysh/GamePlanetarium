using System.Windows;
using GamePlanetarium.ViewModels;

namespace GamePlanetarium.Components;

public partial class InfoWindow : Window
{
    public InfoWindow(InfoWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void CloseButton_OnClick(object sender, RoutedEventArgs e) => Close();
}