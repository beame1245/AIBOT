using DeepDesktopAI.Models;

namespace DeepDesktopAI.Core;

public static class ContextWindowBuilder
{
    public static IReadOnlyList<ChatMessage> Build(IEnumerable<ChatMessage> history, int maxMessages, int maxCharacters)
    {
        var ordered = history.OrderBy(m => m.CreatedAt).ToList();
        var result = new List<ChatMessage>();
        int characters = 0;
        foreach (var item in ordered.AsEnumerable().Reverse())
        {
            if (result.Count >= Math.Max(1, maxMessages)) break;
            if (characters + item.Content.Length > Math.Max(1000, maxCharacters) && result.Count > 0) break;
            result.Add(item);
            characters += item.Content.Length;
        }
        result.Reverse();
        return result;
    }
}
