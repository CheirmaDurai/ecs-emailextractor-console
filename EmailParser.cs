using MimeKit;

namespace EmailExtractor
{
    class EmailParser
    {
        public static void EmailDataHandler(MimeMessage message)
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
}