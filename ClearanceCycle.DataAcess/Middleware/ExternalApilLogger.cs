

using System.Net.Http.Headers;
using System.Net.Http;

namespace ClearanceCycle.DataAcess.Middleware
{
    public class ExternalApilLogger
    {
        private readonly HttpClient _client;

        private readonly ILogger<ExternalApilLogger> _logger;


        public ExternalApilLogger(ILogger<ExternalApilLogger> logger, HttpClient client)
        {
            _logger = logger;
            _client = client;
        }
        public async Task<T?> SendAsync<T>(string url, HttpMethod method, object? body = null, string? token = null)
        {
            var request = new HttpRequestMessage(method, url);

            if (body != null)
            {
                request.Content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");
            }

            if (!string.IsNullOrEmpty(token))
            {
                //add bearer if not in token
                if (!token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    token = "Bearer " + token;
                }
                request.Headers.Add("Authorization", token);
            }

            HttpResponseMessage response = null;
            string content = string.Empty;

            try
            {
                response = await _client.SendAsync(request);
                content = await response.Content.ReadAsStringAsync();

                var logObject = new
                {
                    Request = new
                    {
                        URL = request.RequestUri,
                        Method = request.Method,
                        Headers = request.Headers,
                    },
                    Time = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.ffff"),
                    Response = new
                    {
                        StatusCode = response.StatusCode,
                        Headers = response.Headers,
                        Content = content ?? "No content",
                    }
                };
                _logger.LogInformation("{ExternalApi}", logObject);


                if (string.IsNullOrWhiteSpace(content) || (!content.TrimStart().StartsWith("{") && !content.TrimStart().StartsWith("[")))
                {
                    _logger.LogWarning($"Unexpected response format. Content: {content}", content);
                    return default;
                }

                return JsonConvert.DeserializeObject<T>(content);
            }
          
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception in SendAsync for URL: {Url}", url);
                return default;
            }
        }



    }
}

