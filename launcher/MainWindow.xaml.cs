using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Launcher.Search;
using Launcher.Ui;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;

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

    private LauncherViewModel? ViewModel => DataContext as LauncherViewModel;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        SearchBox.Focus();
    }

    private void OnShellMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // 忽略在拖动开始前窗口未就绪导致的异常。
        }
    }

    private void OnSearchBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Down:
                ViewModel.SelectNextResult();
                ScrollSelectionIntoView();
                e.Handled = true;
                break;
            case Key.Up:
                ViewModel.SelectPreviousResult();
                ScrollSelectionIntoView();
                e.Handled = true;
                break;
            case Key.Escape:
                Hide();
                e.Handled = true;
                break;
        }
    }

    private void OnSearchBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            AcceptSelection();
            e.Handled = true;
        }
    }

    private void OnResultsListMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        AcceptSelection();
    }

    private void OnResultsListPreviewMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        if (ItemsControl.ContainerFromElement(ResultsList, e.OriginalSource as DependencyObject) is ListBoxItem item
            && item.DataContext is SearchEntry entry)
        {
            ViewModel.SelectedResult = entry;
            FocusSearchBox();
        }
    }

    private void OnResultsListMouseMove(object sender, MouseEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        if (ItemsControl.ContainerFromElement(ResultsList, e.OriginalSource as DependencyObject) is ListBoxItem item
            && item.DataContext is SearchEntry entry)
        {
            ViewModel.SelectedResult = entry;
        }
    }

    private void ScrollSelectionIntoView()
    {
        if (ViewModel?.SelectedResult is null)
        {
            return;
        }

        ResultsList.ScrollIntoView(ViewModel.SelectedResult);
    }

    private void AcceptSelection()
    {
        if (ViewModel is null)
        {
            return;
        }

        if (ViewModel.TryLaunchSelected())
        {
            Hide();
        }
    }

    private void FocusSearchBox()
    {
        if (!SearchBox.IsFocused)
        {
            SearchBox.Focus();
        }
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        Hide();
    }
}
