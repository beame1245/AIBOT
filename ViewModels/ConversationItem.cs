using DeepDesktopAI.Core;
using DeepDesktopAI.Models;

namespace DeepDesktopAI.ViewModels;

public sealed class ConversationItem(Conversation conversation) : ObservableObject
{
    public long Id => conversation.Id;
    private string _title = conversation.Title;
    public string Title { get => _title; set => SetProperty(ref _title, value); }
}
