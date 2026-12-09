using System.Windows;
using MedView.App.ViewModels;

namespace MedView.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}
