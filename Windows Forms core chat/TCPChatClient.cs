using System;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;

namespace Windows_Forms_Chat
{
    public class TCPChatClient : TCPChatBase
    {
        public Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        public ClientSocket clientSocket = new ClientSocket();

        public int serverPort;
        public string serverIP;
        public ClientState state = ClientState.Login;
        public TicTacToe ticTacToe;
        public event Action<ClientState> StateChanged;
        public event Action Disconnected;

        // Create new client instance if within port range and parameters are valid - Andrew
        public static TCPChatClient CreateInstance(int port, int serverPort, string serverIP, TextBox chatTextBox)
        {
            TCPChatClient tcp = null;
            if (port > 0 && port < 65535 &&
                serverPort > 0 && serverPort < 65535 &&
                serverIP.Length > 0 &&
                chatTextBox != null)
            {
                tcp = new TCPChatClient();
                tcp.port = port;
                tcp.serverPort = serverPort;
                tcp.serverIP = serverIP;
                tcp.chatTextBox = chatTextBox;
                tcp.clientSocket.socket = tcp.socket;

            }

            return tcp;
        }

        // Establishes a connection to the server and begins receiving messages - Andrew
        public void ConnectToServer()
        {
            int attempts = 0;

            while (!socket.Connected)
            {
                if (attempts >= 5) throw new Exception("Could not connect to the server.");
                try
                {
                    attempts++;
                    SetChat("Connection attempt " + attempts);
                    socket.Connect(serverIP, serverPort);
                }
                catch (SocketException) { }
            }
            AddToChat("Connected");
            clientSocket.socket.BeginReceive(clientSocket.buffer, 0, ClientSocket.BUFFER_SIZE, SocketFlags.None, ReceiveCallback, clientSocket);
        }

        // Sends a string to the server and adds it to the chat box if it is not a !command - Andrew
        public void SendString(string text)
        {
            if (!socket.Connected) return;
            socket.Send(Encoding.ASCII.GetBytes(text + "\n"));
            if (!text.StartsWith("!"))
            {
                AddToChat("You: " + text);
            }
        }

        // Disconnects the client from the server and invokes the Disconnected event - Andrew
        private void HandleDisconnect(string message)
        {
            AddToChat(message);
            try { socket.Close(); } catch (SocketException) { }
            state = ClientState.Login;
            Disconnected?.Invoke(); // Form1 resets itself
        }

        // Begins receiving messages from the server - Andrew
        public void ReceiveCallback(IAsyncResult AR)
        {
            ClientSocket current = (ClientSocket)AR.AsyncState;
            int received;
            try { received = current.socket.EndReceive(AR); }
            catch (SocketException) { HandleDisconnect("Lost connection to the server."); return; }
            catch (ObjectDisposedException) { return; }

            if (received == 0)
            {
                HandleDisconnect("You have been disconnected from the server.");
                return;
            }
            current.pending.Append(Encoding.ASCII.GetString(current.buffer, 0, received));
            string buffered = current.pending.ToString();
            int end;
            while ((end = buffered.IndexOf('\n')) >= 0)
            {
                HandleServerMessage(buffered.Substring(0, end).TrimEnd('\r'));
                buffered = buffered.Substring(end + 1);
            }
            current.pending.Clear().Append(buffered);
            try
            {
                current.socket.BeginReceive(current.buffer, 0, ClientSocket.BUFFER_SIZE,
                SocketFlags.None, ReceiveCallback, current);
            }
            catch (ObjectDisposedException) { }
        }

        // Handles messages received from the server and updates the client state or game state accordingly - Andrew
        private void HandleServerMessage(string msg)
        {
            if (msg.Length == 0) return;
            string[] p = msg.Split(':', 2);
            switch (p[0])
            {
                case "!state": SetState(ParseState(p[1])); break;
                case "!player1": BecomePlayer(TileType.cross); break;
                case "!player2": BecomePlayer(TileType.naught); break;
                case "!yourturn":
                    ticTacToe.myTurn = true;
                    AddToChat("It is your turn.");
                    break;
                case "!board":
                    chatTextBox.Invoke((Action)(() => ticTacToe.StringToGrid(p[1])));
                    break;
                default:
                    AddToChat(msg);
                    break;
            }
        }

        // Parses string into ClientState enum - Andrew
        private static ClientState ParseState(string s)
        {
            if (s == "chatting") return ClientState.Chatting;
            if (s == "playing") return ClientState.Playing;
            return ClientState.Login;
        }

        // Sets client state and invokes state change event - Andrew
        private void SetState(ClientState newState)
        {
            state = newState;
            if (newState != ClientState.Playing)
            {
                ticTacToe.myTurn = false;
                ticTacToe.playerTileType = TileType.blank;
            }
            StateChanged?.Invoke(newState);
        }

        // Handles setting client as player, and updates UI - Andrew
        private void BecomePlayer(TileType tile)
        {
            ticTacToe.playerTileType = tile;
            ticTacToe.myTurn = false;
            SetState(ClientState.Playing);
        }

        // Opens socket connection to the server - Andrew
        public void Open()
        {
            socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            clientSocket.socket = socket;
        }

        // Closes socket connection to the server - Andrew
        public void Close()
        {
            socket.Close();
        }
    }

}
