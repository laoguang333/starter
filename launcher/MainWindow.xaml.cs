using System;
using System.Windows;

namespace Launcher;

[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA1515:Consider making type internal",
    Justification = "WPF 主窗口类型需要保持 public 以供 XAML 和框架实例化。")]
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        SearchBox.Focus();
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        Hide();
    }
}
