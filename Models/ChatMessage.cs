namespace DeepDesktopAI.Models;

public sealed class ChatMessage
{
    public long Id { get; set; }
    public long ConversationId { get; set; }
    public string Role { get; set; } = "user";
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class Conversation
{
    public long Id { get; set; }
    public string Title { get; set; } = "New chat";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
