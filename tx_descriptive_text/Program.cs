using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TXTextControl.Accessibility.OpenAI;
using TXTextControl.Accessibility.Processing;

internal class Program
{
    static async Task<int> Main(string[] args)
    {
        // Resolve base path for config whether run from bin/ or elsewhere
        var basePath = AppContext.BaseDirectory;

        var config = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production"}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var services = new ServiceCollection()
            .AddLogging(b => b.AddSimpleConsole(o =>
            {
                o.SingleLine = true;
                o.TimestampFormat = "HH:mm:ss ";
            }))
            .Configure<OpenAIOptions>(config.GetSection("OpenAI"))
            .AddSingleton<OpenAIClient>()              // wrapper around your OpenAI SDK helper
            .AddSingleton<DocumentDescriber>()         // orchestrates TX Text Control + OpenAI
            .BuildServiceProvider();

        var logger = services.GetRequiredService<ILogger<Program>>();
        var opts = config.GetSection("OpenAI").Get<OpenAIOptions>() ?? new OpenAIOptions();

        if (string.IsNullOrWhiteSpace(opts.ApiKey))
        {
            logger.LogError("Missing OpenAI:ApiKey in appsettings.");
            return 2;
        }

        // Inputs (could be args, flags, etc.)
        var inputDocx = args.Length > 0 ? args[0] : "Sample Document.docx";
        var outputPdfA = args.Length > 1 ? args[1] : "DescriptiveText.pdf";

        var describer = services.GetRequiredService<DocumentDescriber>();
        await describer.AddDescriptiveTextAsync(inputDocx, outputPdfA);

        logger.LogInformation("Done.");
        return 0;
    }
}
