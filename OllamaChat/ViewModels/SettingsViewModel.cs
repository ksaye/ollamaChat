using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OllamaChat.Models;
using OllamaChat.Services;
using System.Collections.ObjectModel;

namespace OllamaChat.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly OllamaService _ollamaService;
    private CancellationTokenSource? _pullCts;

    [ObservableProperty]
    public partial string ServerUrl { get; set; }

    [ObservableProperty]
    public partial string ApiKey { get; set; }

    [ObservableProperty]
    public partial string ConnectionStatus { get; set; }

    [ObservableProperty]
    public partial bool IsTesting { get; set; }

    [ObservableProperty]
    public partial string SystemPrompt { get; set; }

    [ObservableProperty]
    public partial string GpuName { get; set; }

    [ObservableProperty]
    public partial bool EnterSendsMessage { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<OllamaModel> InstalledModels { get; set; }

    [ObservableProperty]
    public partial string PullModelName { get; set; }

    [ObservableProperty]
    public partial string PullStatus { get; set; }

    [ObservableProperty]
    public partial double PullProgress { get; set; }

    [ObservableProperty]
    public partial bool IsPulling { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<OllamaModel> RegistryModels { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<OllamaModel> FilteredRegistryModels { get; set; }

    [ObservableProperty]
    public partial string SearchText { get; set; }

    [ObservableProperty]
    public partial bool IsLoadingRegistry { get; set; }

    private List<OllamaModel> _allRegistryModels = new();

    public SettingsViewModel(OllamaService ollamaService)
    {
        _ollamaService = ollamaService;
        ServerUrl = ollamaService.BaseUrl;
        ApiKey = Preferences.Get("api_key", "");
        SystemPrompt = Preferences.Get("system_prompt", "");
        GpuName = Preferences.Get("gpu_name", "");
        EnterSendsMessage = Preferences.Get("enter_sends_message", true);
        InstalledModels = new ObservableCollection<OllamaModel>();
        RegistryModels = new ObservableCollection<OllamaModel>();
        FilteredRegistryModels = new ObservableCollection<OllamaModel>();
        PullModelName = "";
        PullStatus = "";
        SearchText = "";
    }

    [RelayCommand]
    public async Task LoadModelsAsync()
    {
        var models = await Task.Run(() => _ollamaService.GetModelsAsync());
        InstalledModels.Clear();
        foreach (var model in models.OrderBy(m => m.Name))
            InstalledModels.Add(model);

        // Also load registry if not already loaded
        if (_allRegistryModels.Count == 0)
            await LoadRegistryModelsAsync();
    }

    [RelayCommand]
    public async Task LoadRegistryModelsAsync()
    {
        IsLoadingRegistry = true;
        try
        {
            _allRegistryModels = await Task.Run(() => _ollamaService.GetAvailableModelsFromRegistryAsync());
            FilterModels();
        }
        finally
        {
            IsLoadingRegistry = false;
        }
    }

    partial void OnSearchTextChanged(string value)
    {
        FilterModels();
    }

    private void FilterModels()
    {
        var installedNames = new HashSet<string>(InstalledModels.Select(m => m.Name));
        var query = (SearchText ?? "").Trim().ToLowerInvariant();

        var filtered = _allRegistryModels
            .Where(m => !installedNames.Contains(m.Name))
            .Where(m => string.IsNullOrEmpty(query) || m.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(50)
            .ToList();

        FilteredRegistryModels.Clear();
        foreach (var model in filtered)
            FilteredRegistryModels.Add(model);
    }

    [RelayCommand]
    public async Task PullModelAsync(string? modelName = null)
    {
        var name = modelName ?? PullModelName;
        if (string.IsNullOrWhiteSpace(name))
            return;

        IsPulling = true;
        PullProgress = 0;
        PullStatus = $"Starting pull of {name}...";
        _pullCts = new CancellationTokenSource();

        try
        {
            await Task.Run(async () =>
            {
                await foreach (var progress in _ollamaService.PullModelAsync(name.Trim(), _pullCts.Token))
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        PullStatus = progress.Status;
                        if (progress.Total > 0)
                        {
                            PullProgress = progress.ProgressPercent / 100.0;
                            var completedMb = progress.Completed / 1_000_000.0;
                            var totalMb = progress.Total / 1_000_000.0;
                            PullStatus = $"{progress.Status} — {completedMb:F0}/{totalMb:F0} MB ({progress.ProgressPercent:F0}%)";
                        }
                    });
                }
            });

            PullStatus = $"✓ {name} pulled successfully!";
            PullModelName = "";
            await LoadModelsAsync();
        }
        catch (OperationCanceledException)
        {
            PullStatus = "Pull cancelled.";
        }
        catch (Exception ex)
        {
            PullStatus = $"✗ Error: {ex.Message}";
        }
        finally
        {
            IsPulling = false;
            _pullCts?.Dispose();
            _pullCts = null;
        }
    }

    [RelayCommand]
    public void CancelPull()
    {
        _pullCts?.Cancel();
    }

    [RelayCommand]
    public async Task DeleteModelAsync(string modelName)
    {
        if (string.IsNullOrWhiteSpace(modelName))
            return;

        var success = await Task.Run(() => _ollamaService.DeleteModelAsync(modelName));
        if (success)
        {
            var model = InstalledModels.FirstOrDefault(m => m.Name == modelName);
            if (model != null)
                InstalledModels.Remove(model);
            PullStatus = $"✓ {modelName} deleted.";
        }
        else
        {
            PullStatus = $"✗ Failed to delete {modelName}.";
        }
    }

    [RelayCommand]
    public async Task TestConnectionAsync()
    {
        IsTesting = true;
        ConnectionStatus = "Testing...";

        _ollamaService.UpdateBaseUrl(ServerUrl);
        _ollamaService.UpdateApiKey(ApiKey);
        var reachable = await Task.Run(() => _ollamaService.IsReachableAsync());

        ConnectionStatus = reachable ? "✓ Connected" : "✗ Cannot reach server";
        IsTesting = false;
    }

    [RelayCommand]
    public void SaveSettings()
    {
        _ollamaService.UpdateBaseUrl(ServerUrl);
        _ollamaService.UpdateApiKey(ApiKey);
        Preferences.Set("ollama_url", ServerUrl);
        Preferences.Set("api_key", ApiKey);
        Preferences.Set("system_prompt", SystemPrompt);
        Preferences.Set("gpu_name", GpuName);
        Preferences.Set("enter_sends_message", EnterSendsMessage);
        _ollamaService.ClearGpuCache();
    }
}
