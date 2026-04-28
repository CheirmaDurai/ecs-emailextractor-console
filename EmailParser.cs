using MimeKit;
using System.Text.Json;
using System.Text.Encodings.Web;

namespace EmailExtractor
{
    class EmailParser
    {
        public static Email ExtractEmailData(MimeMessage message)
        {
            var email = new Email();
            email.From = FormatMailboxList(message.From);
            email.To = FormatMailboxList(message.To);
            email.Cc = FormatMailboxList(message.Cc);
            email.Subject = message.Subject ?? string.Empty;
            email.EmailBody = GetBodyText(message) ?? string.Empty;
            email.ReceivedAt = message.Date.DateTime;

            return email;
        }

        public static void EmailDataHandler(MimeMessage message)
        {
            var email = ExtractEmailData(message);
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };
            string emailJson = JsonSerializer.Serialize(email, options);
            Console.WriteLine("------------------------------------------------------------");
            Console.WriteLine(emailJson);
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