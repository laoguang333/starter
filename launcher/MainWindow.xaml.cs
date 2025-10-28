using System;
using System.Windows;

namespace Launcher;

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
