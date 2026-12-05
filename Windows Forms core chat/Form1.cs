using System;
using System.Windows.Forms;


//https://www.youtube.com/watch?v=xgLRe7QV6QI&ab_channel=HazardEditHazardEdit
namespace Windows_Forms_Chat
{
    public partial class Form1 : Form
    {
        TicTacToe ticTacToe = new TicTacToe();
        TCPChatServer server = null;
        TCPChatClient client = null;
        private Label StateLabel;
        private string pendingAuthentication = null;
        private string initialPassword = null;

        public Form1()
        {
            InitializeComponent();

            StateLabel = new Label();
            StateLabel.Name = "StateLabel";
            StateLabel.Text = "State: Disconnected";
            StateLabel.AutoSize = true;
            StateLabel.Location = new System.Drawing.Point(310, 72);
            Controls.Add(StateLabel);
        }

        // Null check for server and client to ensure one connection per instance - Andrew
        public bool CanHostOrJoin()
        {
            if (server == null && client == null)
                return true;
            else
                return false;
        }

        // Creates server instance if passes CanHostOrJoin() check, and creates server instance - Andrew
        private void HostButton_Click(object sender, EventArgs e)
        {
            if (CanHostOrJoin())
            {
                try
                {
                    int port = int.Parse(MyPortTextBox.Text);
                    server = TCPChatServer.createInstance(port, ChatTextBox);
                    
                    if (server == null)
                        throw new Exception("Incorrect port value!");

                    server.SetupServer();


                }
                catch (Exception ex)
                {
                    ChatTextBox.Text += "Error: " + ex ;
                    ChatTextBox.AppendText(Environment.NewLine);
                }
            }

        }

        // Creates client instance if passes CanHostOrJoin() check - Andrew
        private void JoinButton_Click(object sender, EventArgs e)
        {
            if (CanHostOrJoin())
            {
                try
                {
                    int port = int.Parse(MyPortTextBox.Text);
                    int serverPort = int.Parse(serverPortTextBox.Text);
                    client = TCPChatClient.CreateInstance(port, serverPort, ServerIPTextBox.Text, ChatTextBox);
                    
                    if (client == null)
                        throw new Exception("Incorrect port value!");

                    client.ticTacToe = ticTacToe;
                    client.StateChanged += OnClientStateChanged;
                    client.Disconnected += OnClientDisconnected;

                    client.ConnectToServer();

                }
                catch (Exception ex)
                {
                    client = null;
                    ChatTextBox.Text += ex.Message;
                    ChatTextBox.AppendText(Environment.NewLine);
                }
            
            }
        }

        // Invokes state change event to update UI, when playing Tic Tac Toe - Andrew
        private void OnClientStateChanged(ClientState state)
        {
            if (IsDisposed) return;
            BeginInvoke((Action)(() =>
            {
                StateLabel.Text = state == ClientState.Playing
                ? "Playing as " + TicTacToe.TileTypeToString(ticTacToe.playerTileType)
                : "State: " + state;
            }));
        }
        // https://learn.microsoft.com/en-us/system-center/scom/manage-working-with-sensitive-data-dotnetapps?view=sc-om-2025
        // Starts authentication process for login, and initial password entry for registration - Andrew
        private bool StartPasswordEntry(string input)
        {
            string[] parts = input.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return false;

            string command = parts[0].ToLower();
            if (command != "!login" && command != "!register") return false;

            if (parts.Length != 2)
            {
                ChatTextBox.AppendText("Type only " + command + " <username>. You will be asked for the password."
                                       + Environment.NewLine);
                TypeTextBox.Clear();
                return true;
            }

            pendingAuthentication = command + " " + parts[1];
            TypeTextBox.Clear();
            TypeTextBox.UseSystemPasswordChar = true; // Enable password masking (https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.textbox.passwordchar?view=windowsdesktop-11.0&viewFallbackFrom=netcore-3.1#system-windows-forms-textbox-passwordchar)
            ChatTextBox.AppendText("Enter your password (Esc to cancel):" + Environment.NewLine);
            return true;
        }

        // Handles password entry for login and registration, including password confirmation for registration - Andrew
        private void PasswordEntry(string password)
        {
            bool isRegister = pendingAuthentication.StartsWith("!register");

            if (isRegister && initialPassword == null)
            {
                initialPassword = password;
                TypeTextBox.Clear();
                ChatTextBox.AppendText("Confirm your password:" + Environment.NewLine);
                return;
            }
            if (isRegister && password != initialPassword)
            {
                ChatTextBox.AppendText("Passwords did not match. Start again with !register <username>."
                                       + Environment.NewLine);
                FinishPasswordEntry();
                return;
            }

            client.SendString(pendingAuthentication + " " + password);
            FinishPasswordEntry();
        }

        // Resets password entry state and clears the text box - Andrew
        private void FinishPasswordEntry()
        {
            pendingAuthentication = null;
            initialPassword = null;
            TypeTextBox.UseSystemPasswordChar = false;
            TypeTextBox.Clear();
        }

        // Invokes disconnect event, resets game board, and updates UI - Andrew
        private void OnClientDisconnected()
        {
            if (IsDisposed) return;
            BeginInvoke((Action)(() =>
            {
                client = null;
                ticTacToe.ResetBoard();
                ticTacToe.myTurn = false;
                StateLabel.Text = "State: Disconnected";
            }));
        }

        // Sends message to server or host, and clears the text box after sending. Handles password entry when client is in login state and starting password entry - Andrew
        private void SendButton_Click(object sender, EventArgs e)
        {
            string input = TypeTextBox.Text;

            if (pendingAuthentication != null)
            {
                PasswordEntry(input);
                return;
            }

            if (client != null && client.state == ClientState.Login && StartPasswordEntry(input))
                return;

            if (client != null)
                client.SendString(input);
            else if (server != null)
                server.HostChatHandler(input);

            TypeTextBox.Text = "";
        }

        // Added event handler for pressing enter in the text box, and Esc to cancel password entry - Andrew
        private void TypeTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                SendButton_Click(this, new EventArgs());
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape && pendingAuthentication != null)
            {
                FinishPasswordEntry();
                ChatTextBox.AppendText("Cancelled." + Environment.NewLine);
                e.SuppressKeyPress = true;
            }
        }

        // Adds buttons to the Tic Tac Toe buttons list, so they can be updated when the game state changes - Andrew
        private void Form1_Load(object sender, EventArgs e)
        {
            ticTacToe.buttons.Add(button1);
            ticTacToe.buttons.Add(button2);
            ticTacToe.buttons.Add(button3);
            ticTacToe.buttons.Add(button4);
            ticTacToe.buttons.Add(button5);
            ticTacToe.buttons.Add(button6);
            ticTacToe.buttons.Add(button7);
            ticTacToe.buttons.Add(button8);
            ticTacToe.buttons.Add(button9);
        }

        // Attempts game move, if players turn and tile blank - Andrew
        private void AttemptMove(int i)
        {
            if (client == null || !ticTacToe.myTurn || ticTacToe.grid[i] != TileType.blank) return;
            ticTacToe.myTurn = false;
            client.SendString("!move " + i);
        }

        // Event handlers for Tic Tac Toe buttons - Andrew
        private void button1_Click(object sender, EventArgs e)
        {
            AttemptMove(0);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            AttemptMove(1);
        }

        private void button3_Click(object sender, EventArgs e)
        {
            AttemptMove(2);
        }

        private void button4_Click(object sender, EventArgs e)
        {
            AttemptMove(3);
        }

        private void button5_Click(object sender, EventArgs e)
        {
            AttemptMove(4);
        }

        private void button6_Click(object sender, EventArgs e)
        {
            AttemptMove(5);
        }

        private void button7_Click(object sender, EventArgs e)
        {
            AttemptMove(6);
        }

        private void button8_Click(object sender, EventArgs e)
        {
            AttemptMove(7);
        }

        private void button9_Click(object sender, EventArgs e)
        {
            AttemptMove(8);
        }
    }
}
