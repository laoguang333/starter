using System.Linq;
using Launcher.Configuration;
using Launcher.History;
using Launcher.Search;
using Launcher.Search.Everything;
using Launcher.Search.Local;
using Launcher.Search.SearchSources;
using Microsoft.Extensions.DependencyInjection;

internal sealed class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 1;
        }

        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cancellation.Cancel();
        };

        var command = args[0].ToLowerInvariant();
        var commandArgs = args.Skip(1).ToArray();

        try
        {
            switch (command)
            {
                case "search":
                    await RunSearchAsync(commandArgs, cancellation.Token).ConfigureAwait(false);
                    return 0;
                case "reindex":
                    await RunReindexAsync(commandArgs, cancellation.Token).ConfigureAwait(false);
                    return 0;
                default:
                    Console.Error.WriteLine($"未知命令: {command}");
                    PrintUsage();
                    return 1;
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("操作已取消");
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"执行失败: {ex.Message}");
            Console.Error.WriteLine(ex);
            return 1;
        }
    }

    private static async Task RunSearchAsync(string[] commandArgs, CancellationToken cancellationToken)
    {
        if (commandArgs.Length == 0)
        {
            Console.Error.WriteLine("缺少查询关键词");
            PrintUsage();
            return;
        }

        var query = string.Join(' ', commandArgs);
        using var services = BuildServiceProvider();

        var searchHub = services.GetRequiredService<SearchHub>();
        await searchHub.InitializeAsync(cancellationToken).ConfigureAwait(false);

        var config = services.GetRequiredService<UserConfig>();
        var results = await searchHub.QueryAsync(query, config.Search.MaxResults, cancellationToken).ConfigureAwait(false);

        Console.WriteLine($"共 {results.Count} 条结果：");
        foreach (var entry in results)
        {
            Console.WriteLine($"- {entry.Title} [{entry.Source}] -> {entry.Description}");
        }
    }

    private static async Task RunReindexAsync(string[] args, CancellationToken cancellationToken)
    {
        using var services = BuildServiceProvider();
        var localLoader = services.GetRequiredService<LocalIndexLoader>();
        var entries = await localLoader.LoadAsync(cancellationToken).ConfigureAwait(false);
        Console.WriteLine($"索引条目：{entries.Length}");

        if (args.Contains("--print", StringComparer.OrdinalIgnoreCase))
        {
            var limit = 10;
            var limitIndex = Array.FindIndex(args, arg => arg.Equals("--print", StringComparison.OrdinalIgnoreCase));
            if (limitIndex >= 0 && limitIndex + 1 < args.Length && int.TryParse(args[limitIndex + 1], out var parsed) && parsed > 0)
            {
                limit = parsed;
            }

            foreach (var entry in entries.Take(limit))
            {
                Console.WriteLine($"- {entry.DisplayName} [{entry.SourceLabel}] -> {entry.FullPath}");
            }
        }
    }

    private static ServiceProvider BuildServiceProvider()
    {
        var serviceCollection = new ServiceCollection();

        serviceCollection.AddSingleton(ConfigPaths.CreateDefault());
        serviceCollection.AddSingleton(provider => new ConfigManager(provider.GetRequiredService<ConfigPaths>()));
        serviceCollection.AddSingleton(provider =>
        {
            var manager = provider.GetRequiredService<ConfigManager>();
            var config = manager.Load();
            EnsureLocalSource(config);
            return config;
        });

        serviceCollection.AddSingleton(provider => new HistoryStore(provider.GetRequiredService<ConfigPaths>()));
        serviceCollection.AddSingleton<RankingService>();
        serviceCollection.AddSingleton<CommandRouter>();
        serviceCollection.AddSingleton(provider => new LocalIndexLoader(provider.GetRequiredService<UserConfig>()));
        serviceCollection.AddSingleton(provider => new LocalIndexAdapter(provider.GetRequiredService<LocalIndexLoader>(), provider.GetRequiredService<ConfigManager>()));

        serviceCollection.AddSingleton(provider =>
        {
            var config = provider.GetRequiredService<UserConfig>();
            var commandRouter = provider.GetRequiredService<CommandRouter>();
            var rankingService = provider.GetRequiredService<RankingService>();
            var configManager = provider.GetRequiredService<ConfigManager>();
            var localIndexAdapter = provider.GetRequiredService<LocalIndexAdapter>();

            var sources = new Dictionary<string, SourceAdapter>(StringComparer.OrdinalIgnoreCase)
            {
                ["Local"] = localIndexAdapter,
                ["Everything"] = new EverythingAdapter(),
            };

            var active = ResolveActiveSources(config, sources);
            return new SearchHub(commandRouter, rankingService, active);
        });

        return serviceCollection.BuildServiceProvider();
    }

    private static List<SourceAdapter> ResolveActiveSources(UserConfig config, Dictionary<string, SourceAdapter> available)
    {
        var configured = config.Search.Sources?.ToList() ?? new List<string>();
        EnsureLocalSource(configured, config);

        var active = new List<SourceAdapter>();
        foreach (var sourceName in configured)
        {
            if (available.TryGetValue(sourceName, out var adapter) && !active.Contains(adapter))
            {
                active.Add(adapter);
            }
        }

        if (active.Count == 0 && available.TryGetValue("Local", out var fallback))
        {
            active.Add(fallback);
        }

        return active;
    }

    private static void EnsureLocalSource(UserConfig config)
    {
        var list = config.Search.Sources?.ToList() ?? new List<string>();
        EnsureLocalSource(list, config);
    }

    private static void EnsureLocalSource(List<string> sources, UserConfig config)
    {
        if (!sources.Contains("Local", StringComparer.OrdinalIgnoreCase))
        {
            sources.Insert(0, "Local");
            config.Search.Sources = sources;
        }
    }

    private static void PrintUsage()
    {
        Console.WriteLine("launcher-cli 用法：");
        Console.WriteLine("  launcher-cli search <关键词>    执行搜索并打印结果");
        Console.WriteLine("  launcher-cli reindex            重新加载本地索引并输出条目数");
    }
}
