using System.Collections.Generic;
using System.Data.SQLite;

namespace Windows_Forms_Chat
{
    public class UserDatabase
    {
        private readonly string connectionString;
        public UserDatabase(string fileName) { connectionString = "Data Source=" + fileName; }

        // Initialises the database by creating the Users table if it doesn't exist - Andrew
        public void Initialise()
        {
            using var con = new SQLiteConnection(connectionString);
            con.Open();
            using var cmd = new SQLiteCommand(@"CREATE TABLE IF NOT EXISTS Users (
                ID INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE COLLATE NOCASE,
                Password TEXT NOT NULL,
                Wins INTEGER NOT NULL DEFAULT 0,
                Losses INTEGER NOT NULL DEFAULT 0,
                Draws INTEGER NOT NULL DEFAULT 0);", con);
            cmd.ExecuteNonQuery();
        }

        // Adds user auth to the database, returns false if username already exists - Andrew
        public bool Register(string user, string pass)
        {
            try
            {
                using var con = new SQLiteConnection(connectionString);
                con.Open();
                using var cmd = new SQLiteCommand(
                "INSERT INTO Users (Username, Password) VALUES (@u, @p)", con);
                cmd.Parameters.AddWithValue("@u", user);
                cmd.Parameters.AddWithValue("@p", pass);
                cmd.ExecuteNonQuery();
                return true;
            }
            catch (SQLiteException) { return false; }
        }

        // Allows the server to check if a username/password combination is valid, from the database - Andrew
        public bool Login(string user, string pass)
        {
            using var con = new SQLiteConnection(connectionString);
            con.Open();
            using var cmd = new SQLiteCommand(
            "SELECT Password FROM Users WHERE Username = @u", con);
            cmd.Parameters.AddWithValue("@u", user);
            object stored = cmd.ExecuteScalar();
            return stored != null && stored.ToString() == pass;
        }

        // Records the result of a game in the database, updating wins/losses for the winner and loser - Andrew
        public void RecordResult(string winner, string loser)
        {
            using var con = new SQLiteConnection(connectionString);
            con.Open();
            using var tx = con.BeginTransaction();
            Exec(con, "UPDATE Users SET Wins = Wins + 1 WHERE Username = @u", winner);
            Exec(con, "UPDATE Users SET Losses = Losses + 1 WHERE Username = @u", loser);
            tx.Commit();
        }

        // Records a draw in the database, updating draws for both players - Andrew
        public void RecordDraw(string playerA, string playerB)
        {
            using var con = new SQLiteConnection(connectionString);
            con.Open();
            using var tx = con.BeginTransaction();
            Exec(con, "UPDATE Users SET Draws = Draws + 1 WHERE Username = @u", playerA);
            Exec(con, "UPDATE Users SET Draws = Draws + 1 WHERE Username = @u", playerB);
            tx.Commit();
        }

        // Get scores from highest to lowest, ordered by wins, draws, losses - Andrew
        public List<string> GetScores()
        {
            var rows = new List<string>();
            using var con = new SQLiteConnection(connectionString);
            con.Open();
            using var cmd = new SQLiteCommand(
            "SELECT Username, Wins, Losses, Draws FROM Users " +
            "ORDER BY Wins DESC, Draws DESC, Losses ASC, Username ASC", con);
            using var reader = cmd.ExecuteReader();
            int rank = 1;
            while (reader.Read())
                rows.Add($"{rank++}. {reader.GetString(0)} W:{reader.GetInt32(1)} " +
                $"L:{reader.GetInt32(2)} D:{reader.GetInt32(3)}");
            return rows;
        }

        // Helper method to execute a SQL command with a username parameter - Andrew
        private static void Exec(SQLiteConnection con, string sql, string user)
        {
            using var cmd = new SQLiteCommand(sql, con);
            cmd.Parameters.AddWithValue("@u", user);
            cmd.ExecuteNonQuery();
        }
    }
}