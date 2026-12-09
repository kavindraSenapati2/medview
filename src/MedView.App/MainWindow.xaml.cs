using System.Windows;
using System.Windows.Input;
using MedView.App.ViewModels;
using MedView.Core.Geometry;

namespace MedView.App;

public partial class MainWindow : Window
{
    private MainViewModel ViewModel => (MainViewModel)DataContext;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }

    private void ViewportSurface_SizeChanged(object sender, SizeChangedEventArgs e) =>
        ViewModel.UpdateViewportSize(e.NewSize.Width, e.NewSize.Height);

    private void ViewportSurface_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        Point pt = e.GetPosition(ViewportSurface);
        ViewModel.HandleMouseWheel(new Point2D(pt.X, pt.Y), e.Delta);
    }

    private void ViewportSurface_MouseDown(object sender, MouseButtonEventArgs e)
    {
        Point pt = e.GetPosition(ViewportSurface);
        ViewportSurface.CaptureMouse();
        ViewModel.HandlePointerDown(
            new Point2D(pt.X, pt.Y),
            e.LeftButton == MouseButtonState.Pressed,
            e.MiddleButton == MouseButtonState.Pressed,
            e.RightButton == MouseButtonState.Pressed);
    }

    private void ViewportSurface_MouseMove(object sender, MouseEventArgs e)
    {
        Point pt = e.GetPosition(ViewportSurface);
        ViewModel.HandlePointerMove(
            new Point2D(pt.X, pt.Y),
            e.LeftButton == MouseButtonState.Pressed,
            e.MiddleButton == MouseButtonState.Pressed,
            e.RightButton == MouseButtonState.Pressed);
    }

    private void ViewportSurface_MouseUp(object sender, MouseButtonEventArgs e)
    {
        ViewportSurface.ReleaseMouseCapture();
        ViewModel.HandlePointerUp();
    }
}
