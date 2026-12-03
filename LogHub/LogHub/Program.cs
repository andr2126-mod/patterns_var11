using System;
using LogHub.Composition;
using LogHub.Configuration;
using LogHub.Pipeline;
using LogHub.Sources;
using Microsoft.Extensions.DependencyInjection;

namespace LogHub;

/// <summary>
/// Точка входа и композиционный корень (вместе с CompositionRoot): здесь, и только здесь, создаются
/// сервисы через new и происходит единственное обращение к IServiceProvider.
/// Запуск: dotnet run --project LogHub -- путь_к_файлу_логов
/// </summary>
internal static class Program
{
    private const string ConfigPath = "loghub.config";

    private static int Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("Использование: LogHub <путь к файлу логов>");
            return 1;
        }

        var config = new ConfigService();
        new ConfigLoader(new DiskConfigFiles(), ConfigPath).LoadInto(config);

        var services = new ServiceCollection()
            .AddLogHub(config, new LogInput(args[0]), typeof(Program).Assembly);

        PipelineStats stats;

        // Провайдер закрывается (а с ним приёмник: файл, соединение) до печати итога, как в исходном модуле.
        using (var provider = services.BuildServiceProvider())
        {
            stats = provider.GetRequiredService<LogPipeline>().Run();
        }

        Console.WriteLine($"Записано: {stats.Written}, пропущено: {stats.Skipped}");
        return 0;
    }
}
