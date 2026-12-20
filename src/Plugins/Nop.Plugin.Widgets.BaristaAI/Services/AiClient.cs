using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Nop.Plugin.Widgets.BaristaAI.Domain;

namespace Nop.Plugin.Widgets.BaristaAI.Services;

/// <summary>
/// Represents the HTTP client that talks to AI providers (Gemini, OpenAI-compatible, Claude)
/// </summary>
public class AiClient
{
    #region Fields

    private readonly HttpClient _httpClient;

    #endregion

    #region Ctor

    public AiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.Timeout = Timeout.InfiniteTimeSpan; //controlled per request
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Gets the default model of a provider
    /// </summary>
    public static string GetDefaultModel(AiProvider provider) => provider switch
    {
        AiProvider.Gemini => "gemini-flash-latest",
        AiProvider.OpenAiCompatible => "gpt-5-mini",
        AiProvider.Claude => "claude-haiku-5-5",
        _ => string.Empty
    };

    private static StringContent JsonBody(object body)
    {
        return new StringContent(JsonConvert.SerializeObject(body, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }),
            Encoding.UTF8, "application/json");
    }

    private async Task<(bool ok, int status, string body)> SendAsync(HttpRequestMessage request, int timeoutSeconds)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(Math.Clamp(timeoutSeconds, 5, 120)));
        using var response = await _httpClient.SendAsync(request, cts.Token);
        var body = await response.Content.ReadAsStringAsync(cts.Token);
        return (response.IsSuccessStatusCode, (int)response.StatusCode, body);
    }

    private static string ShortError(int status, string body)
    {
        var message = body;
        try
        {
            var json = JToken.Parse(body);
            message = json.SelectToken("error.message")?.ToString() ?? json.SelectToken("message")?.ToString() ?? body;
        }
        catch
        {
            //not JSON
        }

        if (message.Length > 300)
            message = message[..300];

        return $"HTTP {status}: {message}";
    }

    private async Task<string> GeminiAsync(BaristaAISettings settings, string model, string systemPrompt, IList<ChatTurn> turns)
    {
        var body = new
        {
            system_instruction = new { parts = new[] { new { text = systemPrompt } } },
            contents = turns.Select(turn => new
            {
                role = turn.IsUser ? "user" : "model",
                parts = new[] { new { text = turn.Text } }
            }),
            generationConfig = new
            {
                temperature = (double)settings.Temperature,
                maxOutputTokens = 2048,
                responseMimeType = "application/json"
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent");
        request.Headers.Add("x-goog-api-key", settings.ApiKey);
        request.Content = JsonBody(body);

        var (ok, status, responseBody) = await SendAsync(request, settings.RequestTimeoutSeconds);
        if (!ok)
            throw new AiException(ShortError(status, responseBody));

        var json = JObject.Parse(responseBody);
        var parts = json.SelectToken("candidates[0].content.parts") as JArray;
        var text = string.Concat(parts?
            .Where(part => part["thought"]?.Value<bool>() != true)
            .Select(part => part["text"]?.ToString()) ?? Array.Empty<string>());

        if (string.IsNullOrWhiteSpace(text))
            throw new AiException("Empty answer from Gemini: " + (json.SelectToken("candidates[0].finishReason")?.ToString() ?? json.SelectToken("promptFeedback.blockReason")?.ToString()));

        return text;
    }

    private async Task<string> OpenAiAsync(BaristaAISettings settings, string model, string systemPrompt, IList<ChatTurn> turns)
    {
        var baseUrl = string.IsNullOrWhiteSpace(settings.ApiBaseUrl) ? "https://api.openai.com/v1" : settings.ApiBaseUrl.Trim().TrimEnd('/');
        var messages = new List<object> { new { role = "system", content = systemPrompt } };
        messages.AddRange(turns.Select(turn => new { role = turn.IsUser ? "user" : "assistant", content = turn.Text }));

        //some models do not accept a custom temperature or JSON mode, so retry without them when the API says so
        var useTemperature = true;
        var useJsonMode = true;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var body = new Dictionary<string, object>
            {
                ["model"] = model,
                ["messages"] = messages
            };
            if (useTemperature)
                body["temperature"] = (double)settings.Temperature;
            if (useJsonMode)
                body["response_format"] = new { type = "json_object" };

            using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/chat/completions");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
            request.Content = JsonBody(body);

            var (ok, status, responseBody) = await SendAsync(request, settings.RequestTimeoutSeconds);
            if (ok)
            {
                var text = JObject.Parse(responseBody).SelectToken("choices[0].message.content")?.ToString();
                if (string.IsNullOrWhiteSpace(text))
                    throw new AiException("Empty answer from the OpenAI-compatible API");

                return text;
            }

            if (status == 400 && useTemperature && responseBody.Contains("temperature", StringComparison.InvariantCultureIgnoreCase))
            {
                useTemperature = false;
                continue;
            }

            if (status == 400 && useJsonMode && responseBody.Contains("response_format", StringComparison.InvariantCultureIgnoreCase))
            {
                useJsonMode = false;
                continue;
            }

            throw new AiException(ShortError(status, responseBody));
        }

        throw new AiException("The OpenAI-compatible API rejected the request");
    }

    private async Task<string> ClaudeAsync(BaristaAISettings settings, string model, string systemPrompt, IList<ChatTurn> turns)
    {
        //Claude expects alternating user/assistant messages that start with the user
        var messages = new List<(string role, string content)>();
        foreach (var turn in turns.SkipWhile(turn => !turn.IsUser))
        {
            var role = turn.IsUser ? "user" : "assistant";
            if (messages.Count > 0 && messages[^1].role == role)
                messages[^1] = (role, messages[^1].content + "\n" + turn.Text);
            else
                messages.Add((role, turn.Text));
        }

        var body = new
        {
            model,
            max_tokens = 1024,
            temperature = (double)settings.Temperature,
            system = systemPrompt,
            messages = messages.Select(message => new { role = message.role, content = message.content })
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages");
        request.Headers.Add("x-api-key", settings.ApiKey);
        request.Headers.Add("anthropic-version", "2023-06-01");
        request.Content = JsonBody(body);

        var (ok, status, responseBody) = await SendAsync(request, settings.RequestTimeoutSeconds);
        if (!ok)
            throw new AiException(ShortError(status, responseBody));

        var content = JObject.Parse(responseBody)["content"] as JArray;
        var text = string.Concat(content?.Where(block => block["type"]?.ToString() == "text").Select(block => block["text"]?.ToString()) ?? Array.Empty<string>());
        if (string.IsNullOrWhiteSpace(text))
            throw new AiException("Empty answer from Claude");

        return text;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Sends the conversation to the configured provider and returns the raw text answer
    /// </summary>
    public async Task<string> CompleteAsync(BaristaAISettings settings, string systemPrompt, IList<ChatTurn> turns)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
            throw new AiException("API key is not set");

        var model = string.IsNullOrWhiteSpace(settings.Model) ? GetDefaultModel(settings.Provider) : settings.Model.Trim();

        return settings.Provider switch
        {
            AiProvider.Gemini => await GeminiAsync(settings, model, systemPrompt, turns),
            AiProvider.OpenAiCompatible => await OpenAiAsync(settings, model, systemPrompt, turns),
            AiProvider.Claude => await ClaudeAsync(settings, model, systemPrompt, turns),
            _ => throw new AiException("No AI provider selected")
        };
    }

    #endregion
}

/// <summary>
/// Represents one message of the conversation sent to the AI provider
/// </summary>
public record ChatTurn(bool IsUser, string Text);

/// <summary>
/// Represents an error returned by an AI provider
/// </summary>
public class AiException : Exception
{
    public AiException(string message) : base(message)
    {
    }
}
