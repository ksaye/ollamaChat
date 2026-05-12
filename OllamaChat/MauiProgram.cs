using Microsoft.Extensions.Logging;
using OllamaChat.Services;
using OllamaChat.ViewModels;
using OllamaChat.Views;

namespace OllamaChat;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Services
        builder.Services.AddSingleton<OllamaService>();
        builder.Services.AddSingleton<ConversationService>();

        // ViewModels
        builder.Services.AddTransient<ChatViewModel>();
        builder.Services.AddTransient<ConversationListViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();

        // Views
        builder.Services.AddTransient<ChatPage>();
        builder.Services.AddTransient<ConversationListPage>();
        builder.Services.AddTransient<SettingsPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
