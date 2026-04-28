namespace EmailExtractor
{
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
}