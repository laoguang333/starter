namespace Launcher.Search;

using System;
using System.Collections.Generic;

internal sealed class CommandRouter
{
    private readonly Dictionary<string, CommandDescriptor> _commands = new(StringComparer.OrdinalIgnoreCase);

    public void Register(CommandDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        _commands[descriptor.Prefix] = descriptor;
    }

    public CommandRoute Route(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return new CommandRoute(string.Empty, null, string.Empty);
        }

        var trimmed = input.Trim();
        var firstSegmentEnd = trimmed.IndexOf(' ', StringComparison.Ordinal);
        var prefix = firstSegmentEnd > 0 ? trimmed[..firstSegmentEnd] : trimmed;
        if (_commands.TryGetValue(prefix, out var descriptor))
        {
            var payload = firstSegmentEnd > 0 ? trimmed[(firstSegmentEnd + 1)..] : string.Empty;
            return new CommandRoute(trimmed, descriptor.Prefix, payload)
            {
                Command = descriptor,
            };
        }

        return new CommandRoute(trimmed, null, trimmed);
    }
}

[
    System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "CA1812:Avoid uninstantiated internal classes",
        Justification = "命令注册将在服务装配阶段完成。")
]
internal sealed class CommandDescriptor
{
    public required string Prefix { get; init; }

    public required string Description { get; init; }

    public string? Hint { get; init; }

    public string? TargetSource { get; init; }
}

internal sealed class CommandRoute
{
    public CommandRoute(string rawInput, string? commandPrefix, string payload)
    {
        RawInput = rawInput;
        CommandPrefix = commandPrefix;
        Payload = payload;
    }

    public string RawInput { get; }

    public string? CommandPrefix { get; }

    public string Payload { get; }

    public CommandDescriptor? Command { get; init; }
}
