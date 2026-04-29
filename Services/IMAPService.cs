using System.Net.Http;
using System.Text.Json;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using MimeKit;

namespace EmailExtractor
{
    class IMAPService
    {
        private static async Task AuthenticateImapAsync(ImapClient client, EmailExtractorConfig config)
        {
            client.Authenticate(config.EmailAddress, config.AppPassword);
            Console.WriteLine("Authenticated with App Password.");
        }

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

        public static async Task ProcessEmailBatchAsync(EmailExtractorConfig config)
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
                        await EmailParser.EmailDataHandlerAsync(message);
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
    }
}