using System.Text.Json;
using OllamaChat.Models;

namespace OllamaChat.Services;

public class ConversationService
{
    private readonly string _storageDir;
    private List<Conversation> _conversations = new();

    public ConversationService()
    {
        _storageDir = Path.Combine(FileSystem.AppDataDirectory, "conversations");
        Directory.CreateDirectory(_storageDir);
        LoadConversations();
    }

    public IReadOnlyList<Conversation> Conversations => _conversations.AsReadOnly();

    public Conversation CreateConversation(string modelName)
    {
        var conversation = new Conversation
        {
            ModelName = modelName
        };
        _conversations.Insert(0, conversation);
        SaveConversation(conversation);
        return conversation;
    }

    public void UpdateConversation(Conversation conversation)
    {
        conversation.UpdatedAt = DateTime.Now;

        // Auto-title from first user message
        if (conversation.Title == "New Chat" && conversation.Messages.Any(m => m.Role == "user"))
        {
            var firstMessage = conversation.Messages.First(m => m.Role == "user").Content;
            conversation.Title = firstMessage.Length > 40
                ? firstMessage[..40] + "..."
                : firstMessage;
        }

        SaveConversation(conversation);
    }

    public void DeleteConversation(string id)
    {
        _conversations.RemoveAll(c => c.Id == id);
        var path = GetConversationPath(id);
        if (File.Exists(path))
            File.Delete(path);
    }

    private void LoadConversations()
    {
        try
        {
            if (!Directory.Exists(_storageDir))
                return;

            foreach (var file in Directory.GetFiles(_storageDir, "*.json"))
            {
                var json = File.ReadAllText(file);
                var conversation = JsonSerializer.Deserialize<Conversation>(json);
                if (conversation != null)
                    _conversations.Add(conversation);
            }

            _conversations = _conversations.OrderByDescending(c => c.UpdatedAt).ToList();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading conversations: {ex.Message}");
        }
    }

    private void SaveConversation(Conversation conversation)
    {
        try
        {
            var path = GetConversationPath(conversation.Id);
            var json = JsonSerializer.Serialize(conversation, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving conversation: {ex.Message}");
        }
    }

    private string GetConversationPath(string id) => Path.Combine(_storageDir, $"{id}.json");
}
