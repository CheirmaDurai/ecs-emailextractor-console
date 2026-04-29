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
            email.Sender = FormatMailboxList(message.From);
            email.ToRecipient = FormatMailboxList(message.To);
            email.CcRecipient = FormatMailboxList(message.Cc);
            email.Subject = message.Subject ?? string.Empty;
            email.EmailBody = GetBodyText(message) ?? string.Empty;
            email.ReceivedAt = message.Date.DateTime;

            return email;
        }

        private static string ConvertToJson(Email email)
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };

            return JsonSerializer.Serialize(email, options);
        }

        public static async Task<string> EmailDataHandlerAsync(MimeMessage message)
        {
            var email = ExtractEmailData(message);
            var emailJSON = ConvertToJson(email);
            var response = await WebService.PostEmailRequestAsync(emailJSON);
            Console.WriteLine("API Response:");
            Console.WriteLine(response);
            Console.WriteLine(new string('=', 60));
            return string.Empty;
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