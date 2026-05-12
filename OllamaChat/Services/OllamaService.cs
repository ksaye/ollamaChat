using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using OllamaChat.Models;

namespace OllamaChat.Services;

public class OllamaService
{
    private HttpClient _httpClient;
    private string _baseUrl;
    private string _apiKey;

    public OllamaService()
    {
        _baseUrl = Preferences.Get("ollama_url", "http://localhost:11434");
        _apiKey = Preferences.Get("api_key", "");
        _httpClient = CreateClient();
    }

    private HttpClient CreateClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(5)
        };
        if (!string.IsNullOrEmpty(_apiKey))
        {
            client.DefaultRequestHeaders.Add("X-API-Key", _apiKey);
        }
        return client;
    }

    private string BuildUrl(string path) => _baseUrl.TrimEnd('/') + path;

    public void UpdateBaseUrl(string url)
    {
        _baseUrl = url;
        Preferences.Set("ollama_url", url);
        _httpClient = CreateClient();
    }

    public void UpdateApiKey(string key)
    {
        _apiKey = key;
        Preferences.Set("api_key", key);
        _httpClient = CreateClient();
    }

    public string BaseUrl => _baseUrl;
    public string ApiKey => _apiKey;

    public async Task<List<OllamaModel>> GetModelsAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync(BuildUrl("/api/tags"));
            response.EnsureSuccessStatusCode();
            var modelList = await response.Content.ReadFromJsonAsync<OllamaModelList>();
            return modelList?.Models ?? new List<OllamaModel>();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error fetching models: {ex.Message}");
            return new List<OllamaModel>();
        }
    }

    public async Task<bool> IsReachableAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync(BuildUrl("/api/tags"));
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async IAsyncEnumerable<(string Token, OllamaChatResponse? FinalResponse)> StreamChatAsync(string model, List<ChatMessage> messages, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = new OllamaChatRequest
        {
            Model = model,
            Stream = true,
            Messages = messages.Select(m => new OllamaChatMessage
            {
                Role = m.Role,
                Content = m.Content,
                Images = m.HasImage ? new List<string> { m.ImageBase64! } : null
            }).ToList()
        };

        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildUrl("/api/chat"))
        {
            Content = content
        };

        using var response = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line == null)
                break;
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var chatResponse = JsonSerializer.Deserialize<OllamaChatResponse>(line);

            if (chatResponse?.Done == true)
            {
                yield return (chatResponse.Message?.Content ?? "", chatResponse);
                break;
            }

            if (chatResponse?.Message?.Content != null)
            {
                yield return (chatResponse.Message.Content, null);
            }
        }
    }

    private string? _cachedGpuName;

    public async Task<string> GetGpuInfoAsync()
    {
        try
        {
            _cachedGpuName ??= Preferences.Get("gpu_name", "");

            var response = await _httpClient.GetAsync(BuildUrl("/api/ps"));
            if (!response.IsSuccessStatusCode)
                return _cachedGpuName ?? "";

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var models = doc.RootElement.GetProperty("models");
            foreach (var m in models.EnumerateArray())
            {
                if (m.TryGetProperty("size_vram", out var vram) && vram.GetInt64() > 0)
                {
                    var sizeVram = vram.GetInt64();
                    var size = m.GetProperty("size").GetInt64();
                    var pctGpu = size > 0 ? (double)sizeVram / size * 100 : 0;

                    var gpuLabel = !string.IsNullOrEmpty(_cachedGpuName) ? _cachedGpuName : "GPU";

                    if (pctGpu >= 90)
                        return gpuLabel;
                    else
                        return $"{gpuLabel}/CPU ({pctGpu:F0}% GPU)";
                }
            }
            return "CPU";
        }
        catch
        {
            return "";
        }
    }

    public void ClearGpuCache() => _cachedGpuName = null;

    public async Task<List<OllamaModel>> GetAvailableModelsFromRegistryAsync()
    {
        try
        {
            var registryClient = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            var response = await registryClient.GetAsync("https://ollama.com/api/tags");
            response.EnsureSuccessStatusCode();
            var modelList = await response.Content.ReadFromJsonAsync<OllamaModelList>();
            return modelList?.Models?.OrderBy(m => m.Name).ToList() ?? new List<OllamaModel>();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error fetching registry models: {ex.Message}");
            return new List<OllamaModel>();
        }
    }

    public async IAsyncEnumerable<OllamaPullResponse> PullModelAsync(string modelName, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = new OllamaPullRequest { Name = modelName, Stream = true };
        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildUrl("/api/pull"))
        {
            Content = content
        };

        using var response = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line == null)
                break;
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var pullResponse = JsonSerializer.Deserialize<OllamaPullResponse>(line);
            if (pullResponse != null)
                yield return pullResponse;
        }
    }

    public async Task<bool> DeleteModelAsync(string modelName)
    {
        try
        {
            var request = new OllamaDeleteRequest { Name = modelName };
            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var httpRequest = new HttpRequestMessage(HttpMethod.Delete, BuildUrl("/api/delete"))
            {
                Content = content
            };

            var response = await _httpClient.SendAsync(httpRequest);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error deleting model: {ex.Message}");
            return false;
        }
    }
}
