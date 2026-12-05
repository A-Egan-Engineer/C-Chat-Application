# NDS203 Assessment 3: TCP Chat and Tic-Tac-Toe Application User Guide

| Field | Detail 

| **Developer** | Andrew Egan
| **Unit** | NDS203 Networking and Databases
| **Date** | 05/12/2026

----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 1. Overview

The application is a Windows Forms chat program written in C#. It uses TCP (Transmission Control Protocol, a reliable connection-based network protocol) sockets. One running instance acts as the **host** (server). Any number of other instances act as **clients** and connect to the host via an IP address and port number.

Assessment 3 extends the Assessment 2 chat with accounts, a database and a networked game. The host keeps a SQLite database (a database stored in a single file, with no separate database server) of registered users and their Tic-Tac-Toe scores. Clients must register or log in before they can chat. Once logged in, clients can send messages to everyone, whisper to one another, reply privately to the last whisper, and join a game of Tic-Tac-Toe against another client. The host tracks which state each client is in, runs the game, updates the scores and keeps every client's board in sync. The host can promote clients to moderators, who can remove (kick) other users from the chat.

**Features covered by this guide:**

- Hosting and joining a chat server
- Registering an account and logging in, with masked password entry
- Password hashing in the database
- Public chat, private whispers and replies
- Moderator promotion, listing and kicking
- Client states (Login, Chatting, Playing)
- Networked Tic-Tac-Toe with a server-controlled board
- Scores stored in the database and shown with `!scores`

----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 2. Requirements

| Item | Requirement 

| Operating system | Windows 10 (1909) or newer 
| .NET SDK | 10.0.401 or newer 
| Target framework | .NET Core 3.1 (`netcoreapp3.1`). The Windows Forms designer does not support this target, so the state label was added in code 
| IDE | Visual Studio Community 2026 
| NuGet package | `System.Data.SQLite.Core` 1.0.119 (restored automatically on first build, so an internet connection is needed once) 
| Network | All instances on the same machine, or on the same LAN (Local Area Network) 

----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 3. Building and Running

1. Download or clone the repository from GitHub/Submission Portal and extract it locally.
2. Open `Windows Forms core chat.sln` in Visual Studio.
3. Build the solution: (Ctrl+Shift+B) or select **Build > Build Solution** from the menu. NuGet restores `System.Data.SQLite.Core` during the first build.
4. Run and debug the application: (F5) or select **Debug > Start Debugging** from the menu.
5. Run one instance to host by selecting the **Host Server** button. The host creates `users.db` next to the application executable (for example `bin\Debug\netcoreapp3.1\users.db`) if it does not already exist.
6. Run a second instance to join as a client by selecting the **Join Server** button and entering the host's IP address and port.
7. Register an account with `!register <username>` or log in with `!login <username>`. The application then asks for your password, which is masked when entered in the textbox. See section 6.
8. Use `!commands` to see the available commands.
9. Multiple client instances can be run on the same machine to test the chat, the commands and the game. Two clients are needed to play a game, and a third shows how spectators see the board.

To reset all accounts and scores, stop the host and delete `users.db`. A new empty database is created the next time a host starts.

----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 4. Interface Reference

| Control | Default | Purpose

| **My Port** | 6666 | The port the host listens on 
| **Server Port** | 6666 | The port of the host you are joining 
| **Server IP** | 127.0.0.1 | The IP address of the host. `127.0.0.1` means the same machine 
| **Host Server** | n/a | Starts a server on **My Port** and opens the database 
| **Join Server** | n/a | Connects to the host at **Server IP** and **Server Port**.
| **Type box** | n/a | Where you type messages and commands. Press **Enter** or click **Send**.
| **State label** | `State: Disconnected` | Shows your current state: `State: Login`, `State: Chatting`, `Playing as X`, `Playing as O` or `State: Disconnected`

----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 5. Hosting a Server

1. Launch the application.
2. Enter a port in **My Port** (or keep 6666).
3. Click **Host Server**.
4. The chat window should show:
   ```
   Setting up server...

   Server setup complete
   ```
5. Once the server is setup, clients will be able to join the server.

----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 6. Joining, Registering and Logging In

1. Launch a second instance.
2. Enter the host's IP in **Server IP** and its port in **Server Port**.
3. Click **Join Server**.
4. The chat window shows `Connection attempt 1`, then `Connected`. If the host is not running, it stops after 5 attempts with `Could not connect to the server.`
5. The server immediately sends a login/register prompt, and the state label reads `State: Login`.

### 6.1 Registering a new account

1. Type `!register <username>` and press **Enter**.
2. The chat window shows `Enter your password (Esc to cancel):` and the Type box now shows masking.
3. Type your password and press **Enter**.
4. The chat window shows `Confirm your password:`. Type the same password again and press **Enter**.
5. If both entries match, the server creates the account. You see `Welcome, <username>! Type !join to play or !commands for help.`, the state label reads `State: Chatting`, and the host sees `<username> logged in.`

Rules:

- The username and password must each be at least 3 characters and contain no spaces.
- If the username already exists (case insensitive), the server replies `That username is taken.`
- If the two password entries differ, nothing is sent and you start again with `!register <username>`.

### 6.2 Logging in

1. Type `!login <username>` and press **Enter**.
2. Type your password at the masked prompt and press **Enter**.
3. On success you see the welcome message and the label changes to `State: Chatting`.

Possible replies:

| Server reply | Meaning

| `Wrong username or password.` | The username does not exist or the password does not match
| `That account is already logged in.` | The same account is connected from another client

### 6.3 Password masking

While a password is being entered, the Type box masks every character using the text box's `PasswordChar` property, so the password is not readable on screen. The mask is removed as soon as the password is sent.

- Press **Esc** while the box is masked to cancel. The box is unmasked and cleared.
- If the connection drops while the box is masked (for example the client is kicked), the mask is removed automatically.
- Passwords never appear in the chat window, the host's chat window or any server message.

### 6.4 How passwords are stored

Passwords are never stored as plain text. When an account is registered, the server generates a random 16-byte salt and hashes the password with PBKDF2 (Password-Based Key Derivation Function 2, a deliberately slow hash that makes stolen passwords costly to guess) using SHA-256 (a standard cryptographic hash function) and 100,000 iterations. The salt and hash are stored together as `salt:hash`, both Base64 encoded, in the existing `Password` column. At login the server hashes the entered password with the stored salt and compares the result with a fixed-time comparison. Because each user has their own random salt, two users with the same password have different stored values.

----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 7. Commands

Commands start with `!` and are not case sensitive. Text that does not start with `!` is sent to every logged-in client as a normal message. Before logging in, only `!login` and `!register` are accepted.

### 7.1 Client commands

| Command | Shortcut | Syntax | What it does | Available

| `!register` | none | `!register <name>` | Creates an account. The password is requested twice in a masked box. | Login state
| `!login` | none | `!login <name>` | Logs in. The password is requested in a masked box. | Login state
| `!commands` | `!c` | `!commands` | Lists available commands. | After login
| `!who` | none | `!who` | Lists connected users in alphabetical order. | After login
| `!about` | `!a` | `!about` | Shows the server's purpose and author. | After login
| `!whisper` | `!w` | `!whisper <name> <message>` | Sends a private message to one user. | After login
| `!reply` | `!r` | `!reply <message>` | Replies privately to the last user who whispered you. | After login
| `!join` | none | `!join` | Joins the Tic-Tac-Toe game as player 1 or 2. | Chatting state
| `!scores` | none | `!scores` | Shows every registered user's wins, losses and draws, most wins first. | After login
| `!kick` | `!k` | `!kick <name>` | Removes a user from the server. | Moderators only
| `!exit` | `!e` | `!exit` | Disconnects you immediately. | After login

The Assessment 2 commands `!username` and `!user` no longer exist. Your username is now the name of your registered account.

Example `!scores` output:

```
--- Scores (most wins first) ---
1. admin   W:3  L:1  D:0
2. aegan   W:1  L:3  D:0
```

### 7.2 Host commands

| Command | Syntax | What it does

| `!mod` | `!mod <name>` | Promotes a connected user to moderator. Running it again on a moderator demotes them.
| `!mods` | `!mods` | Lists the current moderators.
| *plain text* | `Hello` | Broadcast to all clients, shown as `Host: Hello`

----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 8. Playing Tic-Tac-Toe

The server hosts the game. Clients send requests and display what the server tells them. A client never changes the board, a turn or a score by itself.

### 8.1 Starting a game

1. Log in so your state is Chatting.
2. Type `!join`.
3. The first client to join is **player 1 and plays X**. The second is **player 2 and plays O**. The state label shows `Playing as X` or `Playing as O`.
4. A client that joins first sees `Waiting for an opponent...`.
5. When the second player joins, everyone sees `Game started! X moves first.` and player 1 sees `It is your turn.`

If a game is already in progress, another `!join` returns `A game is in progress. Try again when it ends.`

### 8.2 Taking turns

1. When it is your turn, click an empty tile on the board.
2. The client sends the move to the server.
3. The server checks that it is your turn and that the tile is free, plays the move, and sends the new board to **every** logged-in client, including players, spectators and anyone in the chat.
4. The server tells the other player `It is your turn.`

Rules enforced by the server:

- Clicking the board when it is not your turn does nothing.
- Clients that are not playing can watch the board update but cannot place tiles.
- A move on a taken tile is refused with `Invalid move.` and you keep your turn.

### 8.3 Finishing a game

When a player wins or the board fills:

1. The server records the result in the database, per user.
2. Every client sees the result, for example `admin (X) beat aegan!` or `It's a draw between admin and aegan.`
3. The board is cleared on every client.
4. Both players return to the Chatting state, and the label reads `State: Chatting`.

Any two logged-in clients can then use `!join` to start the next game.

### 8.4 Leaving mid-game

If a player closes their window, is kicked, loses connection or types `!exit` during a game, the game is cancelled and the board is cleared on every client. The remaining player returns to Chatting and sees `Your opponent left. The game was cancelled and no scores changed.` **Scores are not changed** when a game is cancelled.

----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 9. User Database

The host stores accounts and scores in a SQLite file named `users.db`. The file and its table are created when the host clicks **Host Server**, if they do not already exist. Existing accounts and scores are kept when the host restarts.

| Column | Type | Notes 

| `ID` | INTEGER | Primary key, auto-incremented
| `Username` | TEXT | Required, unique per user/account
| `Password` | TEXT | Required. Salted PBKDF2 hash stored as `salt:hash`
| `Wins` | INTEGER | Default 0
| `Losses` | INTEGER | Default 0
| `Draws` | INTEGER | Default 0

----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

## 10. References

- Base project and brief: Torrens University Australia, NDS203.

- Microsoft Learn. (2025, October 22). Use Sockets to send and receive data over TCP. Microsoft. Learn.Microsoft.Com. https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/sockets/socket-service
	Useful for understanding the TCP socket programming model and how data is both sent and received via Transmission Control Protocol (TCP).

- Maria. (2025, August 10). C# Networking: Raw Sockets, TCP, and UDP Programming. DEV Community. DEV Community. https://dev.to/chakewitz/c-networking-raw-sockets-tcp-and-udp-programming-46oc
	This article provides a practical overview of TCP and UDP socket programming in C#, including reference to building a chat application. It also covers the differences between TCP and UDP, and how to implement both protocols in C#.

- Async / Await in C# https://www.tutorialspoint.com/csharp/csharp_asyn_await.htm
	This tutorial explains the use of asynchronous programming in C# using the async and await keywords, which is relevant for handling network operations without blocking the main thread.

- C# - if...else Statement https://www.tutorialspoint.com/csharp/if_else_statement_in_csharp.htm
	This tutorial covers if else statements in C#, which is essential for implementing conditional logic in the chat application, such as handling different commands and user inputs.

- SQLite. (2019). SQLite Documentation. SQLite. Sqlite.Org. https://www.sqlite.org/docs.html
	Used for the SQL syntax lookup.

- Microsoft. (2026). Rfc2898DeriveBytes Class. Microsoft. Microsoft Learn. https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.rfc2898derivebytes
	Used for PBKDF2 password hashing with a random salt.

- Microsoft . (2026). TextBox.PasswordChar Property. Microsoft . Microsoft Learn. https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.textbox.passwordchar?view=windowsdesktop-11.0
	Used to mask the password while it is typed.

- Microsoft. (2026b). The lock statement - ensure exclusive access to a shared resource. Microsoft. Microsoft Learn. https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/lock
	Used to stop socket callback threads changing the client list and game state at the same time.
