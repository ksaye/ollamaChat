using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OllamaChat.Models;
using OllamaChat.Services;

namespace OllamaChat.ViewModels;

public partial class ChatViewModel : ObservableObject
{
    private readonly OllamaService _ollamaService;
    private readonly ConversationService _conversationService;
    private Conversation? _currentConversation;

    [ObservableProperty]
    public partial ObservableCollection<ChatMessage> Messages { get; set; }

    [ObservableProperty]
    public partial string MessageText { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial bool IsConnected { get; set; }

    [ObservableProperty]
    public partial string SelectedModel { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<string> AvailableModels { get; set; }

    [ObservableProperty]
    public partial string StatusText { get; set; }

    [ObservableProperty]
    public partial ImageSource? PendingImage { get; set; }

    [ObservableProperty]
    public partial bool HasAttachedImage { get; set; }

    [ObservableProperty]
    public partial bool EnterSendsMessage { get; set; }

    private string? _pendingImageBase64;

    private CancellationTokenSource? _cancellationTokenSource;

    public ChatViewModel(OllamaService ollamaService, ConversationService conversationService)
    {
        _ollamaService = ollamaService;
        _conversationService = conversationService;
        Messages = new ObservableCollection<ChatMessage>();
        AvailableModels = new ObservableCollection<string>();
        MessageText = string.Empty;
        SelectedModel = string.Empty;
        StatusText = "Connecting...";
        EnterSendsMessage = Preferences.Get("enter_sends_message", true);
    }

    [RelayCommand]
    public async Task CopyMessageAsync(string text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            await Clipboard.Default.SetTextAsync(text);
        }
    }

    [RelayCommand]
    public async Task InitializeAsync()
    {
        var reachable = await Task.Run(() => _ollamaService.IsReachableAsync());
        IsConnected = reachable;
        if (IsConnected)
        {
            StatusText = "Connected";
            var models = await Task.Run(() => _ollamaService.GetModelsAsync());
            AvailableModels = new ObservableCollection<string>(models.Select(m => m.Name));
            if (AvailableModels.Any() && string.IsNullOrEmpty(SelectedModel))
            {
                SelectedModel = AvailableModels.First();
            }
        }
        else
        {
            StatusText = $"Cannot reach {_ollamaService.BaseUrl}";
        }
    }

    [RelayCommand]
    public async Task SendMessageAsync()
    {
        var text = MessageText?.Trim();
        if (string.IsNullOrEmpty(text) || IsLoading || string.IsNullOrEmpty(SelectedModel))
            return;

        // Create conversation if needed
        if (_currentConversation == null)
        {
            _currentConversation = _conversationService.CreateConversation(SelectedModel);

            // Inject system prompt if configured
            var systemPrompt = Preferences.Get("system_prompt", "");
            if (!string.IsNullOrWhiteSpace(systemPrompt))
            {
                _currentConversation.Messages.Add(new ChatMessage
                {
                    Role = "system",
                    Content = systemPrompt
                });
            }
        }

        // Add user message
        var userMessage = new ChatMessage
        {
            Role = "user",
            Content = text,
            ImageBase64 = _pendingImageBase64,
            AttachedImage = PendingImage
        };
        Messages.Add(userMessage);
        _currentConversation.Messages.Add(userMessage);
        MessageText = string.Empty;
        PendingImage = null;
        HasAttachedImage = false;
        _pendingImageBase64 = null;

        // Add placeholder for assistant response
        var assistantMessage = new ChatMessage
        {
            Role = "assistant",
            ModelName = SelectedModel,
            Content = string.Empty,
            IsStreaming = true
        };
        Messages.Add(assistantMessage);

        IsLoading = true;
        StatusText = "Loading model, please wait...";
        _cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromMinutes(3));

        try
        {
            bool firstToken = true;
            OllamaChatResponse? finalResponse = null;

            // Run all network operations on a background thread
            await Task.Run(async () =>
            {
                await foreach (var (token, response) in _ollamaService.StreamChatAsync(SelectedModel, _currentConversation.Messages, _cancellationTokenSource.Token))
                {
                    if (firstToken)
                    {
                        MainThread.BeginInvokeOnMainThread(() => StatusText = "Generating...");
                        firstToken = false;
                    }

                    if (!string.IsNullOrEmpty(token))
                    {
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            assistantMessage.Content += token;
                        });
                    }

                    if (response != null)
                        finalResponse = response;
                }
            });

            // GPU info also on background thread
            var gpuInfo = await Task.Run(() => _ollamaService.GetGpuInfoAsync());
            var statsText = BuildStatsText(finalResponse, gpuInfo);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                assistantMessage.IsStreaming = false;
                if (!string.IsNullOrEmpty(statsText))
                {
                    assistantMessage.StatsText = statsText;
                    assistantMessage.HasStats = true;
                }
            });

            _currentConversation.Messages.Add(new ChatMessage
            {
                Role = "assistant",
                Content = assistantMessage.Content
            });
            _conversationService.UpdateConversation(_currentConversation);
        }
        catch (OperationCanceledException)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                assistantMessage.Content += string.IsNullOrEmpty(assistantMessage.Content)
                    ? "Request timed out. The model may still be loading — try again."
                    : "\n\n[Response timed out]";
                assistantMessage.IsStreaming = false;
            });
        }
        catch (HttpRequestException ex)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                assistantMessage.Content = $"Connection error: {ex.Message}";
                assistantMessage.IsStreaming = false;
            });
        }
        catch (Exception ex)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                assistantMessage.Content = $"Error: {ex.Message}";
                assistantMessage.IsStreaming = false;
            });
        }
        finally
        {
            IsLoading = false;
            StatusText = "Connected";
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;
        }
    }

    [RelayCommand]
    public void NewChat()
    {
        _currentConversation = null;
        Messages.Clear();
        PendingImage = null;
        HasAttachedImage = false;
        _pendingImageBase64 = null;
    }

    [RelayCommand]
    public async Task AttachImageAsync()
    {
        try
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Select an image",
                FileTypes = FilePickerFileType.Images
            });

            if (result == null)
                return;

            using var stream = await result.OpenReadAsync();
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream);
            var bytes = memoryStream.ToArray();

            _pendingImageBase64 = Convert.ToBase64String(bytes);
            PendingImage = ImageSource.FromStream(() => new MemoryStream(bytes));
            HasAttachedImage = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error picking image: {ex.Message}");
        }
    }

    [RelayCommand]
    public void RemoveImage()
    {
        PendingImage = null;
        HasAttachedImage = false;
        _pendingImageBase64 = null;
    }

    public void LoadConversation(Conversation conversation)
    {
        _currentConversation = conversation;
        SelectedModel = conversation.ModelName;
        Messages = new ObservableCollection<ChatMessage>(conversation.Messages);
    }

    private static string BuildStatsText(OllamaChatResponse? response, string gpuInfo)
    {
        if (response == null)
            return "";

        var parts = new List<string>();

        // Total duration (nanoseconds to seconds)
        if (response.TotalDuration > 0)
        {
            var totalSec = response.TotalDuration / 1_000_000_000.0;
            parts.Add($"{totalSec:F1}s");
        }

        // Token counts
        var totalTokens = response.PromptEvalCount + response.EvalCount;
        if (totalTokens > 0)
        {
            parts.Add($"{totalTokens} tokens ({response.PromptEvalCount} prompt + {response.EvalCount} generated)");
        }

        // Tokens per second
        if (response.EvalDuration > 0 && response.EvalCount > 0)
        {
            var tokensPerSec = response.EvalCount / (response.EvalDuration / 1_000_000_000.0);
            parts.Add($"{tokensPerSec:F1} tok/s");
        }

        // GPU info
        if (!string.IsNullOrEmpty(gpuInfo))
        {
            parts.Add(gpuInfo);
        }

        return string.Join(" · ", parts);
    }
}
