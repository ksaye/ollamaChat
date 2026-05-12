using CommunityToolkit.Mvvm.ComponentModel;

namespace OllamaChat.Models;

public partial class ChatMessage : ObservableObject
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Role { get; set; } = "user";
    public string ModelName { get; set; } = string.Empty;

    public string DisplayRole => Role == "assistant" && !string.IsNullOrEmpty(ModelName)
        ? $"Assistant — {ModelName}"
        : Role;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasContent))]
    public partial string Content { get; set; }

    public bool HasContent => !string.IsNullOrEmpty(Content);

    public DateTime Timestamp { get; set; } = DateTime.Now;

    [ObservableProperty]
    public partial bool IsStreaming { get; set; }

    // Base64-encoded image for multimodal models
    public string? ImageBase64 { get; set; }

    // For UI display of attached image
    [ObservableProperty]
    public partial ImageSource? AttachedImage { get; set; }

    public bool HasImage => !string.IsNullOrEmpty(ImageBase64);

    // Response metrics
    [ObservableProperty]
    public partial string StatsText { get; set; }

    [ObservableProperty]
    public partial bool HasStats { get; set; }
}
