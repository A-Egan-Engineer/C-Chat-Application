using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms; 

namespace Windows_Forms_Chat
{
    public partial class TCPChatServer : TCPChatBase
    {
        private readonly object stateLock = new object();
        public Socket serverSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        public List<ClientSocket> clientSockets = new List<ClientSocket>();
        private ServerGame game = new ServerGame();
        public bool usernameUsed = false;
        public string oldUsername = null;
        private UserDatabase database;

        // Creates a new server instance if port is within range, and parameters are matched - Andrew
        public static TCPChatServer createInstance(int port, TextBox chatTextBox)
        {
            TCPChatServer tcp = null;
            if (port > 0 && port < 65535 && chatTextBox != null)
            {
                tcp = new TCPChatServer();
                tcp.port = port;
                tcp.chatTextBox = chatTextBox;

            }
            return tcp;
        }

        // Server setup, binds to port and listens for clients - Andrew
        public void SetupServer()
        {
            chatTextBox.Text += "Setting up server...\n\n";
            database = new UserDatabase("users.db");
            database.Initialise(); // creates the Users table if missing
            serverSocket.Bind(new IPEndPoint(IPAddress.Any, port));
            serverSocket.Listen(10);
            serverSocket.BeginAccept(AcceptCallback, this);
            chatTextBox.Text += "Server setup complete\n\n";
        }

        // Closes all client sockets and the server socket - Andrew
        public void CloseAllSockets()
        {
            foreach (ClientSocket clientSocket in clientSockets)
            {
                clientSocket.socket.Shutdown(SocketShutdown.Both);
                clientSocket.socket.Close();
            }
            clientSockets.Clear();
            serverSocket.Close();
        }

        // Accepts new client connections, adds to client list and prompts for login - Andrew
        public void AcceptCallback(IAsyncResult AR)
        {
            Socket joiningSocket;
            try 
            { 
                joiningSocket = serverSocket.EndAccept(AR); 
            }
            catch (ObjectDisposedException) 
            { 
                return; 
            }
            ClientSocket newClient = new ClientSocket();

            newClient.socket = joiningSocket;

            lock (stateLock) 
            { 
                clientSockets.Add(newClient); 
            }

            Send(newClient, LoginPrompt);

            StartReceive(newClient);

            AddToChat("Client connected, waiting for login...");

            serverSocket.BeginAccept(AcceptCallback, null);
        }

        /// <summary>
        /// 28th of October 2026 - Andrew
        /// Chat handling for host. Handles command inputs and logic with nested 
        /// if/else statements. Satisfies Step Five of the Assessment 2 brief, covering
        /// !mod to trigger moderator status on client sockets and listing active mods
        /// with !mods command.
        /// </summary>
        public void HostChatHandler(string input)
        {
            if (input.ToLower().StartsWith("!mod") && !input.ToLower().StartsWith("!mods"))
            {

                ClientSocket targetClient;

                string targetUser = input.Substring(4).Trim();
                targetClient = FindClientByUsername(targetUser);

                if (string.IsNullOrWhiteSpace(targetUser))
                {
                    AddToChat("Username cannot be empty, please enter a valid username (!mod <username>)");
                    return;
                }
                if (targetClient == null && targetUser.Length > 0)
                {
                    AddToChat("User is not connected or found, please try again!");
                    return;
                }
                else
                {
                    if (targetClient.isModerator == false)
                    {
                        targetClient.isModerator = true;
                        byte[] data = Encoding.ASCII.GetBytes("You have been promoted to moderator");
                        targetClient.socket.Send(data);
                        AddToChat($"{targetClient.username} has been promoted to moderator");
                    }
                    else
                    {
                        targetClient.isModerator = false;
                        byte[] data = Encoding.ASCII.GetBytes("You have been demoted from moderator to user");
                        targetClient.socket.Send(data);
                        AddToChat($"{targetClient.username} has been demoted from moderator to user");
                    }
                }
            }
            if (input.ToLower().StartsWith("!mods"))
            {
                AddToChat("Current Sever Moderators:\n");

                foreach (ClientSocket c in clientSockets)
                {
                    if (c.username != null && c.isModerator == true)
                    {
                        AddToChat($"{c.username}");
                    }
                }
            }
            else
            {
                if (!input.StartsWith("!"))
                {
                    SendToAll("Host: " + input, null);
                    AddToChat("Host: " + input);
                }
            }
        }
        /// <summary>
        /// 28th of October 2026 - Andrew
        /// Follows good reusable code practices by creating a user search,
        /// utlised to find client sockets by their username based on the 
        /// paramete input. Ignores case-sensitivity.
        /// </summary>
        private ClientSocket FindClientByUsername(string username)
        {
            lock (stateLock) // Lock for thread safety when accessing the clientSockets list, prevents list modification while iterating https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/lock
            {
                foreach (ClientSocket c in clientSockets)
                {
                    if (c.username != null && c.username.Equals(username, StringComparison.OrdinalIgnoreCase))
                    {
                        return c;
                    }
                }
            }
            return null;
        }

        // Servers initiates callback to receive messages from the client - Andrew
        private void StartReceive(ClientSocket client)
        {
            try
            {
                client.socket.BeginReceive(client.buffer, 0, ClientSocket.BUFFER_SIZE,
                SocketFlags.None, ReceiveCallback, client);
            }
            catch (ObjectDisposedException) { }
            catch (SocketException) { }
        }

        // Callback for receiving messages from the client, and processes messages - Andrew
        public void ReceiveCallback(IAsyncResult AR)
        {
            ClientSocket client = (ClientSocket)AR.AsyncState;
            int received;
            try { received = client.socket.EndReceive(AR); }
            catch (SocketException) { RemoveClient(client, "lost connection"); return; }
            catch (ObjectDisposedException) { return; }
            // 0 bytes means the client closed the connection.
            if (received == 0) { RemoveClient(client, "disconnected"); return; }
            // Append, then peel off every complete line (messages end with a newline).
            client.pending.Append(Encoding.ASCII.GetString(client.buffer, 0, received));
            string buffered = client.pending.ToString();
            int end;
            while ((end = buffered.IndexOf('\n')) >= 0)
            {
                ProcessMessage(client, buffered.Substring(0, end).Trim());
                buffered = buffered.Substring(end + 1);
            }
            client.pending.Clear().Append(buffered);
            // Keep listening, unless this client was removed while we processed its message.
            bool stillConnected;
            lock (stateLock) { stillConnected = clientSockets.Contains(client); }
            if (stillConnected) StartReceive(client);
        }

        // Sends a message to a client socket - Andrew
        public void Send(ClientSocket c, string message)
        {
            try { c.socket.Send(Encoding.ASCII.GetBytes(message + "\n")); }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
        }

        // Sends message to all clients except the sender - Andrew
        public void SendToAll(string message, ClientSocket from)
        {
            List<ClientSocket> snapshot;
            lock (stateLock) { snapshot = new List<ClientSocket>(clientSockets); }
            foreach (ClientSocket c in snapshot)
                if (c != from && c.state != ClientState.Login)
                    Send(c, message);
        }

        // Cleanly removes client from server, closes client socket and resets game, if playing - Andrew
        public void RemoveClient(ClientSocket client, string reason)
        {
            lock (stateLock)
            {
                if (!clientSockets.Remove(client)) return;
                client.connectionState = false;
                if (game.HasPlayer(client)) AbortGame(client);
            }

            try { client.socket.Shutdown(SocketShutdown.Both); }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
            client.socket.Close();
            AddToChat((client.username ?? "A client") + " " + reason);
        }
    }
}
