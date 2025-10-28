namespace Launcher.Ui;

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1515:Consider making type internal", Justification = "UserControl must remain public for XAML.")]
public partial class CommandPaletteControl : UserControl
{
    public CommandPaletteControl()
    {
        InitializeComponent();
    }

    private void OnVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible && IsLoaded)
        {
            Dispatcher.BeginInvoke((Action)FocusFirstButton, DispatcherPriority.Input);
        }
    }

    private void FocusFirstButton()
    {
        if (OptionsList.Items.Count == 0)
        {
            return;
        }

        if (OptionsList.ItemContainerGenerator.Status != System.Windows.Controls.Primitives.GeneratorStatus.ContainersGenerated)
        {
            void Handler(object? sender, EventArgs args)
            {
                if (OptionsList.ItemContainerGenerator.Status == System.Windows.Controls.Primitives.GeneratorStatus.ContainersGenerated)
                {
                    OptionsList.ItemContainerGenerator.StatusChanged -= Handler;
                    Dispatcher.BeginInvoke((Action)FocusFirstButton, DispatcherPriority.Input);
                }
            }

            OptionsList.ItemContainerGenerator.StatusChanged += Handler;
            return;
        }

        var container = OptionsList.ItemContainerGenerator.ContainerFromIndex(0) as ContentPresenter;
        if (container is null)
        {
            return;
        }

        container.ApplyTemplate();
        var button = FindButton(container);
        button?.Focus();
    }

    private static Button? FindButton(DependencyObject parent)
    {
        if (parent is Button button)
        {
            return button;
        }

        var childCount = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < childCount; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            var result = FindButton(child);
            if (result is not null)
            {
                return result;
            }
        }

        return null;
    }
}
