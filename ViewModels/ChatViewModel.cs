using System.Collections.ObjectModel;
using System.Windows;
using DeepDesktopAI.Core;
using DeepDesktopAI.Data;
using DeepDesktopAI.Models;

namespace DeepDesktopAI.ViewModels;

public sealed class ChatViewModel : ObservableObject
{
    private readonly ChatDatabase _database;
    private readonly AIService _ai;
    private readonly CredentialStore _credentials;
    private AppSettings _settings;
    private CancellationTokenSource? _sendCts;
    private ConversationItem? _selectedConversation;
    private string _draft = "";
    private bool _isBusy;
    private string _status = "Ready";

    public ObservableCollection<ConversationItem> Conversations { get; } = [];
    public ObservableCollection<ChatMessageItem> Messages { get; } = [];
    public AsyncCommand NewConversationCommand { get; }
    public AsyncCommand ClearConversationCommand { get; }
    public AsyncCommand DeleteConversationCommand { get; }
    public RelayCommand CancelCommand { get; }
    public RelayCommand<string> CopyTextCommand { get; }
    public AsyncCommand SendCommand { get; }

    public ChatViewModel(ChatDatabase database, AIService ai, CredentialStore credentials, AppSettings settings)
    {
        _database = database; _ai = ai; _credentials = credentials; _settings = settings;
        NewConversationCommand = new AsyncCommand(CreateConversationAsync);
        ClearConversationCommand = new AsyncCommand(ClearCurrentAsync, () => SelectedConversation is not null && !IsBusy);
        DeleteConversationCommand = new AsyncCommand(DeleteCurrentAsync, () => SelectedConversation is not null && !IsBusy);
        CancelCommand = new RelayCommand(() => _sendCts?.Cancel(), () => IsBusy);
        CopyTextCommand = new RelayCommand<string>(text => { if (!string.IsNullOrEmpty(text)) System.Windows.Clipboard.SetText(text); });
        SendCommand = new AsyncCommand(SendAsync, () => !IsBusy && !string.IsNullOrWhiteSpace(Draft));
    }

    public ConversationItem? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            if (!SetProperty(ref _selectedConversation, value)) return;
            _ = LoadMessagesAsync(value);
            ClearConversationCommand.RaiseCanExecuteChanged();
            DeleteConversationCommand.RaiseCanExecuteChanged();
        }
    }
    public string Draft { get => _draft; set { if (SetProperty(ref _draft, value)) SendCommand.RaiseCanExecuteChanged(); } }
    public bool IsBusy { get => _isBusy; private set { if (SetProperty(ref _isBusy, value)) { SendCommand.RaiseCanExecuteChanged(); CancelCommand.RaiseCanExecuteChanged(); ClearConversationCommand.RaiseCanExecuteChanged(); DeleteConversationCommand.RaiseCanExecuteChanged(); } } }
    public string Status { get => _status; private set => SetProperty(ref _status, value); }

    public async Task InitializeAsync()
    {
        await RefreshConversationsAsync();
        if (Conversations.Count == 0) await CreateConversationAsync();
        else SelectedConversation = Conversations[0];
        Status = string.IsNullOrWhiteSpace(_credentials.ReadApiKey()) ? "Ready · Add an API key in Settings" : "Ready";
    }

    public void UpdateSettings(AppSettings settings) => _settings = settings;

    private async Task RefreshConversationsAsync()
    {
        var currentId = SelectedConversation?.Id;
        var items = await _database.GetConversationsAsync();
        Conversations.Clear();
        foreach (var item in items) Conversations.Add(new ConversationItem(item));
        SelectedConversation = Conversations.FirstOrDefault(c => c.Id == currentId) ?? Conversations.FirstOrDefault();
    }

    private async Task CreateConversationAsync()
    {
        var conversation = await _database.CreateConversationAsync();
        var item = new ConversationItem(conversation);
        Conversations.Insert(0, item);
        SelectedConversation = item;
    }

    private async Task LoadMessagesAsync(ConversationItem? conversation)
    {
        Messages.Clear();
        if (conversation is null) return;
        try
        {
            var messages = await _database.GetMessagesAsync(conversation.Id);
            foreach (var message in messages) Messages.Add(new ChatMessageItem(message));
        }
        catch (Exception ex) { Status = $"Could not load chat: {ex.Message}"; }
    }

    private async Task ClearCurrentAsync()
    {
        if (SelectedConversation is null) return;
        await _database.ClearConversationAsync(SelectedConversation.Id);
        Messages.Clear();
        Status = "Conversation cleared";
    }

    private async Task DeleteCurrentAsync()
    {
        if (SelectedConversation is null) return;
        if (System.Windows.MessageBox.Show("Delete this conversation and its local messages?", "Delete conversation",
                System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning) != System.Windows.MessageBoxResult.Yes)
            return;
        var item = SelectedConversation;
        await _database.DeleteConversationAsync(item.Id);
        Conversations.Remove(item);
        SelectedConversation = Conversations.FirstOrDefault();
        if (SelectedConversation is null) await CreateConversationAsync();
        Status = "Conversation deleted";
    }

    private async Task SendAsync()
    {
        string prompt = Draft.Trim();
        if (prompt.Length == 0 || IsBusy) return;
        if (SelectedConversation is null) await CreateConversationAsync();
        if (SelectedConversation is null) return;

        long conversationId = SelectedConversation.Id;
        Draft = "";
        IsBusy = true;
        _sendCts = new CancellationTokenSource();
        try
        {
            var userMessage = new ChatMessage { ConversationId = conversationId, Role = "user", Content = prompt, CreatedAt = DateTime.UtcNow };
            userMessage.Id = await _database.AddMessageAsync(conversationId, "user", prompt, _sendCts.Token);
            Messages.Add(new ChatMessageItem(userMessage));
            if (SelectedConversation.Title == "New chat")
            {
                string title = prompt.Length > 42 ? prompt[..42].TrimEnd() + "…" : prompt;
                await _database.UpdateTitleAsync(conversationId, title, _sendCts.Token);
                SelectedConversation.Title = title;
            }

            var all = await _database.GetMessagesAsync(conversationId, _sendCts.Token);
            var context = ContextWindowBuilder.Build(all, _settings.ContextMessageLimit, _settings.ContextCharacterLimit);
            var assistantMessage = new ChatMessage { ConversationId = conversationId, Role = "assistant", Content = "", CreatedAt = DateTime.UtcNow };
            var assistantItem = new ChatMessageItem(assistantMessage);
            Messages.Add(assistantItem);
            Status = "Thinking…";
            await _ai.StreamReplyAsync(_settings, context, part =>
            {
                assistantItem.Content += part;
                return Task.CompletedTask;
            }, _sendCts.Token);
            if (string.IsNullOrWhiteSpace(assistantItem.Content)) assistantItem.Content = "(The provider returned an empty response.)";
            await _database.AddMessageAsync(conversationId, "assistant", assistantItem.Content, _sendCts.Token);
            Status = "Ready";
            await RefreshConversationsAsync();
        }
        catch (OperationCanceledException)
        {
            Status = "Request cancelled";
            var partial = Messages.LastOrDefault(m => m.Role == "assistant");
            if (partial is not null && !string.IsNullOrWhiteSpace(partial.Content))
                await _database.AddMessageAsync(conversationId, "assistant", partial.Content + "\n\n_Request cancelled._");
            else if (partial is not null) Messages.Remove(partial);
        }
        catch (Exception ex)
        {
            Status = "Request failed";
            var last = Messages.LastOrDefault(m => m.Role == "assistant");
            if (last is not null && string.IsNullOrWhiteSpace(last.Content)) Messages.Remove(last);
            System.Windows.MessageBox.Show(ex.Message, "AI request failed", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            _sendCts.Dispose(); _sendCts = null; IsBusy = false;
        }
    }
}
