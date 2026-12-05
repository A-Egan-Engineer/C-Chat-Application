using System.Collections.Generic;
using System.Windows.Forms;
using System.Text;

namespace Windows_Forms_Chat
{
    public enum TileType
    {
        blank, cross, naught
    }
    public enum GameState
    {
        playing, draw, crossWins, naughtWins
    }

    public class TicTacToe
    {
        public bool myTurn = false;
        public TileType playerTileType = TileType.blank;
        public List<Button> buttons = new List<Button>();
        public TileType[] grid = new TileType[9];

        // Converts the grid array into a string representation - Andrew
        public string GridToString()
        {
            var sb = new StringBuilder();
            foreach (TileType t in grid)
            {
                sb.Append(t == TileType.cross ? 'x' : t == TileType.naught ? 'o' : '_'); 
            }
            return sb.ToString();
        }

        // Converts a string representation of the grid back into the grid array - Andrew
        public void StringToGrid(string s)
        {
            for (int i = 0; i < 9 && i < s.Length; i++)
            {
                grid[i] = s[i] == 'x' ? TileType.cross : 
                    s[i] == 'o' ? TileType.naught:
                    TileType.blank;
                if (buttons.Count >= 9)
                    buttons[i].Text = TileTypeToString(grid[i]);
            }
        }

        // Sets the tile at the specified index to the given tile type, if valid - Andrew
        public bool SetTile(int index, TileType tileType)
        {
            if (index < 0 || index > 8 || grid[index] != TileType.blank) 
                return false;

            grid[index] = tileType;

            if (buttons.Count >= 9)
            {
                buttons[index].Text = TileTypeToString(tileType);
            }
            return true;
        }

        // Returns the current game state based on the board - Andrew
        public GameState GetGameState()
        {
            GameState state = GameState.playing;
            if (CheckForWin(TileType.cross))
                state = GameState.crossWins;
            else if (CheckForWin(TileType.naught))
                state = GameState.naughtWins;
            else if (CheckForDraw())
                state = GameState.draw;


            return state;
        }

        // Checksk for win conditions on board axis and diagonals - Andrew
        public bool CheckForWin(TileType t)
        {
            //horizontals
            if (grid[0] == t && grid[1] == t && grid[2] == t)
                return true;
            if (grid[3] == t && grid[4] == t && grid[5] == t)
                return true;
            if (grid[6] == t && grid[7] == t && grid[8] == t)
                return true;

            //verticals
            if (grid[0] == t && grid[3] == t && grid[6] == t)
                return true;
            if (grid[1] == t && grid[4] == t && grid[7] == t)
                return true;
            if (grid[2] == t && grid[5] == t && grid[8] == t)
                return true;

            //diagonals
            if (grid[0] == t && grid[4] == t && grid[8] == t)
                return true;
            if (grid[2] == t && grid[4] == t && grid[6] == t)
                return true;


            //nothing
            return false;
        }

        // Iterates through grid for draw condition, true if no blank tiles available - Andrew
        public bool CheckForDraw()
        {
            for(int i = 0; i < 9; i++)
            {
                if (grid[i] == TileType.blank)
                    return false;
            }

            return true;
        }

        // Resets game board, and tile type to blank - Andrew
        public void ResetBoard()
        {
            for (int i = 0; i < 9; i++)
            {
                grid[i] = TileType.blank;
                if (buttons.Count >= 9)
                    buttons[i].Text = TileTypeToString(TileType.blank);
            }
        }

        // Checks and returns the string representation of tile types - Andrew
        public static string TileTypeToString(TileType t)
        {
            if (t == TileType.blank)
                return "";
            else if (t == TileType.cross)
                return "X";
            else
                return "O";
        }
    }
}
