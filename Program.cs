using System.Text.Json;
using EmailExtractor;

internal static class Program
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
    };

    private static async Task Main()
    {
        Console.WriteLine("Gmail IMAP Email Extractor starting...");

        var config = await LoadConfigurationAsync();
        config.Validate();

        Console.WriteLine($"Loaded configuration for {config.EmailAddress}. Poll interval: {config.PollIntervalMinutes} minutes.");
        var pollDelay = TimeSpan.FromMinutes(config.PollIntervalMinutes);

        while (true)
        {
            try
            {
                await IMAPService.ProcessEmailBatchAsync(config);
                Console.WriteLine($"Waiting {pollDelay.TotalMinutes} minutes before the next polling cycle.\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error during processing: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
            }

            await Task.Delay(pollDelay);
        }
    }

    private static async Task<EmailExtractorConfig> LoadConfigurationAsync()
    {
        var configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(configPath))
        {
            throw new FileNotFoundException($"Configuration file not found: {configPath}");
        }

        var json = await File.ReadAllTextAsync(configPath);
        var config = JsonSerializer.Deserialize<EmailExtractorConfig>(json, _jsonOptions);
        return config ?? throw new InvalidOperationException("Failed to deserialize configuration.");
    }
}
