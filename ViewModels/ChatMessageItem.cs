using DeepDesktopAI.Core;
using DeepDesktopAI.Models;

namespace DeepDesktopAI.ViewModels;

public sealed class ChatMessageItem(ChatMessage message) : ObservableObject
{
    public long Id { get; } = message.Id;
    public string Role { get; } = message.Role;
    public DateTime CreatedAt { get; } = message.CreatedAt;
    private string _content = message.Content;
    public string Content { get => _content; set => SetProperty(ref _content, value); }
    public string RoleLabel => Role == "assistant" ? "ASSISTANT" : "YOU";
}
