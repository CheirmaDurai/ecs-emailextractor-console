namespace EmailExtractor
{
    class Email
    {
        public string Sender { get; set; } = string.Empty;
        public string ToRecipient { get; set; } = string.Empty;
        public string CcRecipient { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string EmailBody { get; set; } = string.Empty;
        public DateTime? ReceivedAt { get; set; }
    }
}