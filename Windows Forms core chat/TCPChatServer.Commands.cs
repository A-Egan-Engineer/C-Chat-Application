using System;
using System.Linq;

namespace Windows_Forms_Chat
{
    public partial class TCPChatServer
    {
        // Prompts user to register/login, before they can chat/play (Implementation of Assessment 2 Feedback) - Andrew
        private const string LoginPrompt =
            "Welcome! Please log in with !login <username>, followed by your password, " +
            "or create an account with !register <username>, followed by the password you would like to set.";

        // Processes a message from a client, either a command or regular chat messages (Switch case for commands, instead of if-else under ReceiveCallback) - Andrew
        private void ProcessMessage(ClientSocket c, string text)
        {
            if (text.Length == 0) return;
            lock (stateLock)
            {
                if (!text.StartsWith("!")) { HandleChat(c, text); return; }
                string[] parts = text.Split(' ', 3);
                string command = parts[0].ToLower();
                // Until logged in, only !login and !register are allowed.
                if (c.state == ClientState.Login && command != "!login" && command != "!register")
                {
                    Send(c, LoginPrompt);
                    return;
                }
                switch (command)
                {
                    case "!register": HandleRegister(c, parts); break;
                    case "!login": HandleLogin(c, parts); break;
                    case "!join": HandleJoin(c); break;
                    case "!move": HandleMove(c, parts); break;
                    case "!scores": HandleScores(c); break;
                    case "!commands": case "!c": HandleCommands(c); break;
                    case "!who": HandleWho(c); break;
                    case "!about": case "!a": HandleAbout(c); break;
                    case "!whisper": case "!w": HandleWhisper(c, text); break;
                    case "!reply": case "!r": HandleReply(c, text); break;
                    case "!kick": case "!k": HandleKick(c, parts); break;
                    case "!exit": case "!e": RemoveClient(c, "left the server"); break;
                    default: Send(c, "Unknown command. Type !commands for a list."); break;
                }
            }
        }
        // Full commands list for users - Andrew
        private void HandleCommands(ClientSocket c)
        {
            Send(c, "!commands/!c Show this list");
            Send(c, "!about/!a Server information");
            Send(c, "!who List connected users");
            Send(c, "!whisper/!w <user> <message> Private message");
            Send(c, "!reply/!r <message> Reply to the last whisper");
            Send(c, "!join Join the Tic-Tac-Toe game");
            Send(c, "!scores Show the scoreboard");
            Send(c, "!exit/!e Leave the server");
        }

        // Handles registration logic, only allows unique usernames - Andrew
        private void HandleRegister(ClientSocket c, string[] parts)
        {
            if (c.state != ClientState.Login) { Send(c, "You are already logged in."); return; }
            if (parts.Length < 3 || parts[1].Length < 3 || parts[2].Length < 3 || parts[2].Contains(' '))
            {
                Send(c, "Usage: !register <username> <password> (3+ characters, no spaces)");
                return;
            }
            if (!database.Register(parts[1], parts[2])) { Send(c, "That username is taken."); return; }
            EnterChatting(c, parts[1]);
        }

        // Handler for login logic, pending current Login state- Andrew
        private void HandleLogin(ClientSocket c, string[] parts)
        {
            if (c.state != ClientState.Login) { Send(c, "You are already logged in."); return; }
            if (parts.Length < 3) { Send(c, "Usage: !login <username> <password>"); return; }
            if (IsLoggedIn(parts[1])) { Send(c, "That account is already logged in."); return; }
            if (!database.Login(parts[1], parts[2])) { Send(c, "Wrong username or password."); return; }
            EnterChatting(c, parts[1]);
        }

        // Handler for joining the Tic Tac Toe game, only allows joining from a chatting state - Andrew
        private void HandleJoin(ClientSocket c)
        {
            if (c.state != ClientState.Chatting) { Send(c, "You can only join from the chat."); return; }
            int slot = game.AddPlayer(c);
            if (slot < 0) { Send(c, "A game is in progress. Try again when it ends."); return; }
            c.state = ClientState.Playing;
            c.tile = slot == 0 ? TileType.cross : TileType.naught;
            Send(c, slot == 0 ? "!player1" : "!player2"); // tells the client its number and tile
            SendToAll(c.username + " joined the game as " + (slot == 0 ? "X" : "O") + ".", null);
            if (game.IsFull)
            {
                SendToAll("Game started! X moves first.", null);
                Send(game.CurrentPlayer, "!yourturn");
            }
            else
                Send(c, "Waiting for an opponent...");
        }

        // Flag to check if user is already logged in, prevents simultaneous logins with the same username - Andrew
        private bool IsLoggedIn(string username)
        {
            foreach (ClientSocket other in clientSockets)
                if (other.state != ClientState.Login && other.username != null &&
                other.username.Equals(username, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        // Handles client state transition after successful login, to chat state - Andrew
        private void EnterChatting(ClientSocket c, string username)
        {
            c.username = username;
            c.state = ClientState.Chatting;
            Send(c, "Welcome, " + username + "! Type !join to play or !commands for help.");
            Send(c, "!state:chatting");
            SendToAll(username + " has joined the chat.", c);
            AddToChat(username + " logged in.");
        }

        private void HandleAbout(ClientSocket c)
        {
            Send(c, "Host: This is a simple chat server MVP that was provided by Torrens University Australia for NDS203 Networking and Databases.It allows multiple clients to connect and chat with each other via TCP / IP, and play Tic Tac Toe. It was co - developed by Andrew Egan in 2026");
        }

        // Lists connected users when called, sorted aplhabetically - Andrew
        private void HandleWho(ClientSocket c)
        {
            var names = clientSockets.Where(x => x.username != null)
            .Select(x => x.username)
            .OrderBy(n => n);
            Send(c, "Connected users: " + string.Join(", ", names));
        }

        // Handles chat messages, only allowing messages through, if client is logged in and state is chatting - Andrew
        private void HandleChat(ClientSocket c, string text)
        {
            if (c.state == ClientState.Login) 
            { 
                Send(c, LoginPrompt); return;
            }
            SendToAll(c.username + ": " + text, c);
        }

        // Allows clients to send private whispers to other clients - Andrew
        private void HandleWhisper(ClientSocket c, string text)
        {
            string[] parts = text.Split(' ', 3);
            if (parts.Length < 3) 
            { 
                Send(c, "Usage: !whisper <username> <message>"); return; 
            }
            ClientSocket target = FindClientByUsername(parts[1]);
            if (target == null) 
            { 
                Send(c, "User " + parts[1] + " not found, whisper failed."); return; 
            }
            Send(target, "Whisper from " + c.username + ": " + parts[2]);
            Send(c, "Whisper to " + target.username + ": " + parts[2]);
            target.userToReply = c;
            AddToChat($"Whisper from {c.username} to {target.username}: {parts[2]}");
        }

        // Handles quick reply to most recent whisper - Andrew
        private void HandleReply(ClientSocket c, string text)
        {
            string[] parts = text.Split(' ', 2);
            string message = parts.Length > 1 ? parts[1].Trim() : "";
            ClientSocket target = c.userToReply;
            if (message.Length == 0) Send(c, "Please type a message to reply, !reply <message>");
            else if (target == null) Send(c, "No user available to reply to.");
            else if (!clientSockets.Contains(target))
            {
                Send(c, "The user you are replying to is offline.");
                c.userToReply = null;
            }
            else
            {
                Send(target, "Reply from " + c.username + ": " + message);
                Send(c, "Reply to " + target.username + ": " + message);
                target.userToReply = c;
            }
        }

        // Allows client with moderator permissions to kick clients - Andrew
        private void HandleKick(ClientSocket c, string[] parts)
        {
            if (!c.isModerator)
            {
                Send(c, "You don't have permission to kick users."); return;
            }
            if (parts.Length < 2) 
            { 
                Send(c, "Usage: !kick <username>"); return; 
            }
            ClientSocket target = FindClientByUsername(parts[1]);
            if (target == null) 
            { 
                Send(c, "No user found, please try again."); return; 
            }
            // Tell the target why, then close. The client reacts to the close (Step 7).
            Send(target, "You were kicked from the server by " + c.username + ".");
            RemoveClient(target, "was kicked by " + c.username);
            SendToAll(target.username + " was kicked from the server.", null);
        }

        // Handles client moves for Tic Tac Toe, including turns and game state updates - Andrew
        private void HandleMove(ClientSocket c, string[] parts)
        {
            // Must be in a running game and be the player whose turn it is.
            if (c.state != ClientState.Playing || !game.IsFull || game.CurrentPlayer != c)
            {
                Send(c, "It is not your turn.");
                return;
            }
            int index;
            if (parts.Length < 2 || !int.TryParse(parts[1], out index) ||
            !game.board.SetTile(index, c.tile))
            {
                Send(c, "Invalid move.");
                Send(c, "!yourturn"); // let them try again
                return;
            }
            SendToAll("!board:" + game.board.GridToString(), null); // players and spectators
            GameState result = game.board.GetGameState();
            if (result == GameState.playing)
            {
                game.NextTurn();
                Send(game.CurrentPlayer, "!yourturn");
            }
            else
                FinishGame(result);
        }

        // Clean up when game ends, updates scores and resets game state - Andrew
        private void FinishGame(GameState result)
        {
            ClientSocket p1 = game.players[0];
            ClientSocket p2 = game.players[1];
            if (result == GameState.draw)
            {
                database.RecordDraw(p1.username, p2.username);
                SendToAll("It's a draw between " + p1.username + " and " + p2.username + ".", null);
            }
            else
            {
                ClientSocket winner = result == GameState.crossWins ? p1 : p2;
                ClientSocket loser = winner == p1 ? p2 : p1;
                database.RecordResult(winner.username, loser.username);
                SendToAll(winner.username + " (" + TicTacToe.TileTypeToString(winner.tile) + ") beat " +
                loser.username + "!", null);
            }
            game.Reset();
            SendToAll("!board:" + game.board.GridToString(), null);
            foreach (ClientSocket p in new[] { p1, p2 })
            {
                p.state = ClientState.Chatting;
                p.tile = TileType.blank;
                Send(p, "!state:chatting");
            }
        }

        // Pulls player scores from DB and sends to client - Andrew
        private void HandleScores(ClientSocket c)
        {
            Send(c, "--- Scores (most wins first) ---");
            foreach (string row in database.GetScores())
                Send(c, row);
        }

        // Handles if a player leaves mid-game, resetting game board - Andrew
        private void AbortGame(ClientSocket leaver)
        {
            ClientSocket other = game.players[0] == leaver ? game.players[1] : game.players[0];
            game.Reset();
            SendToAll("!board:" + game.board.GridToString(), null);
            if (other != null)
            {
                other.state = ClientState.Chatting;
                other.tile = TileType.blank;
                Send(other, "!state:chatting");
                Send(other, "Your opponent left. The game was cancelled and no scores changed.");
            }
        }
    }
}
