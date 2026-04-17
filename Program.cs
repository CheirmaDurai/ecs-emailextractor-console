using System.Net.Http;
using System.Text.Json;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using MimeKit;

internal static class Program
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
    };

    /*private static void TestImapConnection()
    {
        using var client = new ImapClient { Timeout = 120000 };

        try
        {
            client.Connect("imap.gmail.com", 993, SecureSocketOptions.SslOnConnect);
            Console.WriteLine("Successfully connected to Gmail IMAP server.");

            // IMPORTANT: Use App Password (not your Gmail password)
            client.Authenticate("t.cheirmadurai@gmail.com", "wdwf fxbf ozrk ltuc");

            Console.WriteLine("✅ IMAP connection successful!");

            // Open inbox
            var inbox = client.Inbox;
            inbox.Open(MailKit.FolderAccess.ReadOnly);

            Console.WriteLine($"Total Emails: {inbox.Count}");

            client.Disconnect(true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to connect to Gmail IMAP server: {ex.Message}");
        }
        finally
        {
            if (client.IsConnected)
            {
                client.Disconnect(true);
            }
        }
    }*/

    private static async Task Main()
    {
        Console.WriteLine("Gmail IMAP Email Extractor starting...");
        //TestImapConnection();
        //return ;

        var config = await LoadConfigurationAsync();
        config.Validate();

        Console.WriteLine($"Loaded configuration for {config.EmailAddress}. Poll interval: {config.PollIntervalMinutes} minutes.");
        var pollDelay = TimeSpan.FromMinutes(config.PollIntervalMinutes);

        while (true)
        {
            try
            {
                await ProcessEmailBatchAsync(config);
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

    private static async Task ProcessEmailBatchAsync(EmailExtractorConfig config)
    {
        using var client = new ImapClient { Timeout = 120000 };

        try
        {
            client.Connect(config.ImapHost, config.ImapPort, SecureSocketOptions.SslOnConnect);
            await AuthenticateImapAsync(client, config);

            var sourceFolder = await GetOrCreateFolderAsync(client, config.SourceFolder);
            var destinationFolder = await GetOrCreateFolderAsync(client, config.DestinationFolder);
            var failedFolder = await GetOrCreateFolderAsync(client, config.FailedFolder);

            await sourceFolder.OpenAsync(FolderAccess.ReadWrite);
            var uids = await sourceFolder.SearchAsync(SearchQuery.All);
            var recentUids = uids.OrderByDescending(uid => uid.Id).Take(config.MaxEmails).OrderBy(uid => uid.Id).ToList();

            if (!recentUids.Any())
            {
                Console.WriteLine("No messages found in the source folder.");
                return;
            }

            Console.WriteLine($"Processing {recentUids.Count} message(s) from '{config.SourceFolder}'.");

            foreach (var uid in recentUids)
            {
                try
                {
                    var message = await sourceFolder.GetMessageAsync(uid);
                    DisplayMessage(message);
                    await sourceFolder.MoveToAsync(uid, destinationFolder);
                    Console.WriteLine($"Moved message '{message.Subject}' to '{config.DestinationFolder}'.\n");
                }
                catch (Exception messageEx)
                {
                    Console.WriteLine($"Failed to process message UID {uid}: {messageEx.Message}");
                    await SafeMoveMessageAsync(sourceFolder, uid, failedFolder);
                }
            }
        }
        catch (AuthenticationException authEx)
        {
            Console.WriteLine($"Authentication failed: {authEx.Message}");
            throw;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to connect or process email: {ex.Message}");
            throw;
        }
        finally
        {
            if (client.IsConnected)
            {
                client.Disconnect(true);
            }
        }
    }

    private static async Task AuthenticateImapAsync(ImapClient client, EmailExtractorConfig config)
    {
        /*
        // Not tested the OAuth2 flow yet.
        if (config.AuthenticationMode?.Equals("OAuth2", StringComparison.OrdinalIgnoreCase) == true)
        {
            try
            {
                var token = await GetOAuth2AccessTokenAsync(config);
                client.Authenticate(new SaslMechanismOAuth2(config.EmailAddress, token.AccessToken));
                Console.WriteLine("Authenticated with Gmail OAuth2.");
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OAuth2 authentication failed: {ex.Message}");
                if (!string.IsNullOrWhiteSpace(config.AppPassword))
                {
                    Console.WriteLine("Falling back to App Password authentication.");
                    client.Authenticate(config.EmailAddress, config.AppPassword);
                    return;
                }

                throw;
            }
        }*/

        client.Authenticate(config.EmailAddress, config.AppPassword);
        Console.WriteLine("Authenticated with App Password.");
    }

    /*private static async Task<OAuth2TokenResponse> GetOAuth2AccessTokenAsync(EmailExtractorConfig config)
    {
        using var httpClient = new HttpClient();
        var parameters = new Dictionary<string, string>
        {
            ["client_id"] = config.ClientId,
            ["client_secret"] = config.ClientSecret,
            ["refresh_token"] = config.RefreshToken,
            ["grant_type"] = "refresh_token"
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://oauth2.googleapis.com/token")
        {
            Content = new FormUrlEncodedContent(parameters)
        };

        using var response = await httpClient.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"OAuth2 token endpoint returned {(int)response.StatusCode}: {body}");
        }

        var token = JsonSerializer.Deserialize<OAuth2TokenResponse>(body, _jsonOptions);
        if (token == null || string.IsNullOrWhiteSpace(token.AccessToken))
        {
            throw new InvalidOperationException("Failed to obtain a valid OAuth2 access token.");
        }

        return token;
    }*/

    private static async Task<IMailFolder> GetOrCreateFolderAsync(ImapClient client, string folderName)
    {
        if (string.IsNullOrWhiteSpace(folderName) || folderName.Equals("INBOX", StringComparison.OrdinalIgnoreCase))
        {
            return client.Inbox!;
        }

        try
        {
            return client.GetFolder(folderName)!;
        }
        catch (FolderNotFoundException)
        {
            var root = client.GetFolder(client.PersonalNamespaces[0]);
            return await root.CreateAsync(folderName, true) ?? throw new InvalidOperationException($"Failed to create folder '{folderName}'.");
        }
    }

    private static async Task SafeMoveMessageAsync(IMailFolder sourceFolder, UniqueId uid, IMailFolder destinationFolder)
    {
        try
        {
            await sourceFolder.MoveToAsync(uid, destinationFolder);
            Console.WriteLine($"Moved failed message UID {uid} to '{destinationFolder.Name}'.");
        }
        catch (Exception moveEx)
        {
            Console.WriteLine($"Failed to move message UID {uid} to failure folder: {moveEx.Message}");
        }
    }

    private static void DisplayMessage(MimeMessage message)
    {
        Console.WriteLine("------------------------------------------------------------");
        Console.WriteLine($"From: {FormatMailboxList(message.From)}");
        Console.WriteLine($"To: {FormatMailboxList(message.To)}");
        Console.WriteLine($"CC: {FormatMailboxList(message.Cc)}");
        Console.WriteLine($"Subject: {message.Subject}");
        Console.WriteLine($"Date Received: {message.Date}");
        Console.WriteLine("Body:");
        Console.WriteLine(GetBodyText(message));
        Console.WriteLine("------------------------------------------------------------\n");
    }

    private static string FormatMailboxList(InternetAddressList addresses)
    {
        return addresses.Count == 0
            ? "(none)"
            : string.Join(", ", addresses.OfType<MailboxAddress>().Select(a => string.IsNullOrEmpty(a.Name) ? a.Address : $"{a.Name} <{a.Address}>") );
    }

    private static string GetBodyText(MimeMessage message)
    {
        var textBody = message.TextBody;
        if (!string.IsNullOrWhiteSpace(textBody))
        {
            return textBody;
        }

        var htmlBody = message.HtmlBody;
        if (!string.IsNullOrWhiteSpace(htmlBody))
        {
            return htmlBody;
        }

        return ExtractBodyFromEntity(message.Body) ?? "(no body available)";
    }

    private static string? ExtractBodyFromEntity(MimeEntity? entity)
    {
        if (entity == null)
        {
            return null;
        }

        switch (entity)
        {
            case TextPart textPart:
                return textPart.Text;
            case Multipart multipart:
                foreach (var subpart in multipart)
                {
                    var text = ExtractBodyFromEntity(subpart);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        return text;
                    }
                }

                break;
        }

        return null;
    }
}

internal sealed class EmailExtractorConfig
{
    public string EmailAddress { get; init; } = string.Empty;
    public string ImapHost { get; init; } = "imap.gmail.com";
    public int ImapPort { get; init; } = 993;
    public string AuthenticationMode { get; init; } = "OAuth2";
    public string ClientId { get; init; } = string.Empty;
    public string ClientSecret { get; init; } = string.Empty;
    public string RefreshToken { get; init; } = string.Empty;
    public string AppPassword { get; init; } = string.Empty;
    public string SourceFolder { get; init; } = "INBOX";
    public string DestinationFolder { get; init; } = "Processed";
    public string FailedFolder { get; init; } = "Failed";
    public int PollIntervalMinutes { get; init; } = 5;
    public int MaxEmails { get; init; } = 10;

    public bool UseOAuth => AuthenticationMode?.Equals("OAuth2", StringComparison.OrdinalIgnoreCase) == true;
    public bool UseAppPassword => !UseOAuth;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(EmailAddress))
            throw new InvalidOperationException("EmailAddress must be set in configuration.");

        if (ImapPort <= 0)
            throw new InvalidOperationException("ImapPort must be a positive integer.");

        if (PollIntervalMinutes <= 0)
            throw new InvalidOperationException("PollIntervalMinutes must be a positive integer.");

        if (MaxEmails <= 0)
            throw new InvalidOperationException("MaxEmails must be a positive integer.");

        if (UseOAuth)
        {
            if (string.IsNullOrWhiteSpace(ClientId) || string.IsNullOrWhiteSpace(ClientSecret) || string.IsNullOrWhiteSpace(RefreshToken))
            {
                throw new InvalidOperationException("OAuth2 mode requires ClientId, ClientSecret, and RefreshToken.");
            }
        }
        else if (UseAppPassword)
        {
            if (string.IsNullOrWhiteSpace(AppPassword))
            {
                throw new InvalidOperationException("AppPassword is required for APP_PASSWORD authentication mode.");
            }
        }
    }
}

/*internal sealed class OAuth2TokenResponse
{
    public string AccessToken { get; init; } = string.Empty;
    public string TokenType { get; init; } = string.Empty;
    public int ExpiresIn { get; init; }
    public string RefreshToken { get; init; } = string.Empty;
}*/
