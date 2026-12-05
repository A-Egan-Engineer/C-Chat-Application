
namespace Windows_Forms_Chat

{
    public class ServerGame
    {
        public TicTacToe board = new TicTacToe(); // Creates Servers TicTacToe board - Andrew
        public ClientSocket[] players = new ClientSocket[2]; // Assigns a max of 2 players to the game, any given time - Andrew
        private int turn = 0; // Player 1 turn = 0, Player 2 turn = 1 - Andrew
        public bool IsFull { get { return players[0] != null && players[1] != null; } } // True if both player slots taken, otherwise false - Andrew
        public ClientSocket CurrentPlayer { get { return players[turn]; } } // Returns players turn, Player 1 = 0, Player 2 = 1 - Andrew
        public bool HasPlayer(ClientSocket c) { return players[0] == c || players[1] == c; } // True for players in game, false for spectators - Andrew

        // Reruns whether player is in game or a spectator - Andrew
        public int AddPlayer(ClientSocket c)
        {
            for (int i = 0; i < 2; i++)
                if (players[i] == null) { players[i] = c; return i; }
            return -1;
        }
        public void NextTurn() { turn = 1 - turn; }

        // Resets the game board, player slots and turn counter - Andrew
        public void Reset()
        {
            board.ResetBoard();
            players[0] = null;
            players[1] = null;
            turn = 0;
        }
    }
}