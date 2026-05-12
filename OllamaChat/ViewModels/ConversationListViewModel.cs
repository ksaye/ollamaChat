using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OllamaChat.Models;
using OllamaChat.Services;

namespace OllamaChat.ViewModels;

public partial class ConversationListViewModel : ObservableObject
{
    private readonly ConversationService _conversationService;

    [ObservableProperty]
    public partial ObservableCollection<Conversation> Conversations { get; set; }

    public ConversationListViewModel(ConversationService conversationService)
    {
        _conversationService = conversationService;
    }

    [RelayCommand]
    public void LoadConversations()
    {
        Conversations = new ObservableCollection<Conversation>(
            _conversationService.Conversations);
    }

    [RelayCommand]
    public async Task OpenConversation(Conversation conversation)
    {
        await Shell.Current.GoToAsync("//Chat", new Dictionary<string, object>
        {
            { "Conversation", conversation }
        });
    }

    [RelayCommand]
    public void DeleteConversation(Conversation conversation)
    {
        _conversationService.DeleteConversation(conversation.Id);
        Conversations.Remove(conversation);
    }
}
