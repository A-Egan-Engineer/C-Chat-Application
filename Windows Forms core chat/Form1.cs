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

        // Sends message to server or host, and clears the text box after sending - Andrew
        private void SendButton_Click(object sender, EventArgs e)
        {
            if (client != null)
                client.SendString(TypeTextBox.Text);
            else if (server != null)
                server.HostChatHandler(TypeTextBox.Text);

            TypeTextBox.Text = "";
        }

        // Added event handler for pressing enter in the text box (UX Improvement) - Andrew
        private void TypeTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                SendButton_Click(this, new EventArgs());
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
