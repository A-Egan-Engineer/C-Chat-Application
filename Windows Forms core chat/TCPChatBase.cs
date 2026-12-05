using System;
using System.Windows.Forms;

namespace Windows_Forms_Chat
{

    public class TCPChatBase
    {
        public TextBox chatTextBox;
        public int port;

        // Sets the chat text box for the instance - Andrew
        public void SetChat(string str)
        {
            chatTextBox.BeginInvoke((Action)delegate
            {
                chatTextBox.Text = str;
                chatTextBox.AppendText(Environment.NewLine);
            });
        }

        // Appends a message to the chat text box for the instance - Andrew
        public void AddToChat(string str)
        {
            chatTextBox.BeginInvoke((Action)delegate
            {
                chatTextBox.AppendText(str);
                chatTextBox.AppendText(Environment.NewLine);
            });
        }
    }
}
