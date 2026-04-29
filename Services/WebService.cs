using System.Text.Json;
using System.Net.Http.Json;

namespace EmailExtractor
{
    class WebService
    {
        public static async Task<string> PostEmailRequestAsync(string emailJSON)
        {
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
            
            var payload = JsonSerializer.Deserialize<Dictionary<string, string>>(emailJSON);
            
            try
            {
                var response = await httpClient.PostAsJsonAsync("http://localhost:5282/api/emails", payload);

                if (response.IsSuccessStatusCode)
                {
                    // Handle success
                    var jsonResponse = await response.Content.ReadAsStringAsync();
                    return jsonResponse;
                }

                throw new InvalidOperationException("Response was not successful.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception occurred while sending email content to API: {ex.Message}");
                throw;
            }
        }
    }
}