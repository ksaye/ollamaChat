using OllamaChat.ViewModels;

namespace OllamaChat.Views;

public partial class ConversationListPage : ContentPage
{
    private readonly ConversationListViewModel _viewModel;

    public ConversationListPage(ConversationListViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadConversationsCommand.Execute(null);
    }
}
