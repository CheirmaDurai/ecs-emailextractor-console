namespace EmailExtractor
{
    class Email
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
        public string Cc { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string EmailBody { get; set; } = string.Empty;
        public DateTime? ReceivedAt { get; set; }
    }
}