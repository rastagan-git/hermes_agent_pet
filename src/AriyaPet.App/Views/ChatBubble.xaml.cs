using System.Windows.Controls;

namespace AriyaPet.App.Views;

public partial class ChatBubble : UserControl
{
    public ChatBubble()
    {
        InitializeComponent();
    }

    public string Text
    {
        get => BubbleText.Text;
        set => BubbleText.Text = value;
    }
}
