using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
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

        if (ViewModel.CurrentViewMode != LauncherViewMode.Normal)
        {
            e.Handled = true;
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
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Shift)
        {
            ViewModel?.EnterCommandMode();
            e.Handled = true;
            return;
        }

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

        if (ViewModel.CurrentViewMode != LauncherViewMode.Normal)
        {
            return;
        }

        if (ItemsControl.ContainerFromElement(ResultsList, e.OriginalSource as DependencyObject) is ListBoxItem item
            && item.DataContext is SearchEntry entry)
        {
            ViewModel.SelectedResult = entry;
            FocusSearchBox();
            UpdateDetailPanel(item);
        }
    }

    private void OnResultsListMouseMove(object sender, MouseEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        if (ViewModel.CurrentViewMode != LauncherViewMode.Normal)
        {
            return;
        }

        if (ItemsControl.ContainerFromElement(ResultsList, e.OriginalSource as DependencyObject) is ListBoxItem item
            && item.DataContext is SearchEntry entry)
        {
            ViewModel.SelectedResult = entry;
            UpdateDetailPanel(item);
        }
    }

    private void OnResultsListPreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        if (ItemsControl.ContainerFromElement(ResultsList, e.OriginalSource as DependencyObject) is ListBoxItem item
            && item.DataContext is SearchEntry entry)
        {
            ViewModel.SelectedResult = entry;
            ViewModel.EnterCommandMode();
            e.Handled = true;
        }
    }

    private void OnResultsListKeyDown(object sender, KeyEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Shift)
        {
            ViewModel.EnterCommandMode();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && ViewModel.CurrentViewMode == LauncherViewMode.CommandPalette)
        {
            ViewModel.ExitCommandMode();
            e.Handled = true;
        }
    }

    private void ScrollSelectionIntoView()
    {
        if (ViewModel?.SelectedResult is null)
        {
            return;
        }

        if (ViewModel.CurrentViewMode != LauncherViewMode.Normal)
        {
            return;
        }

        ResultsList.ScrollIntoView(ViewModel.SelectedResult);
        if (ResultsList.ItemContainerGenerator.ContainerFromItem(ViewModel.SelectedResult) is ListBoxItem item)
        {
            UpdateDetailPanel(item);
        }
    }

    private void AcceptSelection()
    {
        if (ViewModel is null)
        {
            return;
        }

        if (ViewModel.TryLaunchSelected())
        {
            ViewModel.ClearDetailPanel();
            Hide();
        }
    }

    private void UpdateDetailPanel(ListBoxItem item)
    {
        if (ViewModel is null || item is null)
        {
            return;
        }

        if (ViewModel.CurrentViewMode != LauncherViewMode.Normal)
        {
            ViewModel.ClearDetailPanel();
            return;
        }

        var titleBlock = FindTextBlock(item, 0);
        var subtitleBlock = FindTextBlock(item, 1);
        var descriptionBlock = FindTextBlock(item, 2);

        var titleTrimmed = IsTextTrimmed(titleBlock);
        var subtitleTrimmed = IsTextTrimmed(subtitleBlock);
        var descriptionTrimmed = IsTextTrimmed(descriptionBlock);

        ViewModel.IsDetailPanelVisible = titleTrimmed || subtitleTrimmed || descriptionTrimmed;
        ViewModel.SelectedDetailTitle = titleBlock?.Text ?? string.Empty;
        ViewModel.SelectedDetailSubtitle = subtitleBlock?.Text ?? string.Empty;
        ViewModel.SelectedDetailDescription = descriptionBlock?.Text ?? string.Empty;
    }

    private static TextBlock? FindTextBlock(DependencyObject item, int index)
    {
        if (item is not ListBoxItem listBoxItem)
        {
            return null;
        }

        if (VisualTreeHelper.GetChild(listBoxItem, 0) is not Border border)
        {
            return null;
        }

        if (VisualTreeHelper.GetChild(border, 0) is not ContentPresenter presenter)
        {
            return null;
        }

        presenter.ApplyTemplate();
        if (VisualTreeHelper.GetChild(presenter, 0) is not StackPanel stackPanel)
        {
            return null;
        }

        if (index < 0 || index >= stackPanel.Children.Count)
        {
            return null;
        }

        return stackPanel.Children[index] as TextBlock;
    }

    private static bool IsTextTrimmed(TextBlock? textBlock)
    {
        if (textBlock is null)
        {
            return false;
        }

        textBlock.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        var desiredWidth = textBlock.DesiredSize.Width;
        var actualWidth = textBlock.ActualWidth;

        return actualWidth > 0 && desiredWidth > actualWidth + 0.1;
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
        ViewModel?.ClearDetailPanel();
        Hide();
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        if (e.Key == Key.Escape && ViewModel.CurrentViewMode == LauncherViewMode.CommandPalette)
        {
            ViewModel.ExitCommandMode();
            e.Handled = true;
        }
    }
}
