using OllamaChat.ViewModels;

namespace OllamaChat.Views;

public partial class ChatPage : ContentPage
{
    private readonly ChatViewModel _viewModel;

    public ChatPage(ChatViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        MessageEntry.HandlerChanged += OnEditorHandlerChanged;
        MessageEntry.TextChanged += OnEditorTextChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.EnterSendsMessage = Preferences.Get("enter_sends_message", true);
        await _viewModel.InitializeCommand.ExecuteAsync(null);
    }

    private void OnEditorHandlerChanged(object? sender, EventArgs e)
    {
#if WINDOWS
        if (MessageEntry.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.TextBox textBox)
        {
            textBox.PreviewKeyDown -= OnWindowsKeyDown;
            textBox.PreviewKeyDown += OnWindowsKeyDown;
        }
#endif
    }

#if WINDOWS
    private async void OnWindowsKeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        if (e.Key != Windows.System.VirtualKey.Enter)
            return;

        var enterSends = Preferences.Get("enter_sends_message", true);
        if (!enterSends || _viewModel.IsLoading)
            return;

        // Mark handled to prevent newline insertion
        e.Handled = true;

        var text = _viewModel.MessageText?.Trim();
        if (!string.IsNullOrWhiteSpace(text))
        {
            await _viewModel.SendMessageCommand.ExecuteAsync(null);
        }
    }
#endif

    private async void OnEditorTextChanged(object? sender, TextChangedEventArgs e)
    {
        // Fallback for non-Windows platforms (Android, etc.)
#if !WINDOWS
        var enterSends = Preferences.Get("enter_sends_message", true);
        if (!enterSends || _viewModel.IsLoading)
            return;

        var newText = e.NewTextValue;
        if (newText != null && newText.EndsWith('\n'))
        {
            _viewModel.MessageText = newText.TrimEnd('\n', '\r');
            if (!string.IsNullOrWhiteSpace(_viewModel.MessageText))
            {
                await _viewModel.SendMessageCommand.ExecuteAsync(null);
            }
        }
#endif
    }
}
