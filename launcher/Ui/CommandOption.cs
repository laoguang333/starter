namespace Launcher.Ui;

using System;
using System.Windows.Input;

internal sealed class CommandOption
{
    public CommandOption(string displayName, ICommand command)
    {
        DisplayName = displayName;
        Command = command;
    }

    public string DisplayName { get; }

    public ICommand Command { get; }

    public static CommandOption Create(string displayName, Action action)
    {
        return new CommandOption(displayName, new DelegateCommand(_ => action()));
    }
}
