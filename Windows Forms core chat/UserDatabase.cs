using System.Collections.Generic;
using System.Data.SQLite;
using System;
using System.Security.Cryptography;

namespace Windows_Forms_Chat
{
    // https://learn.microsoft.com/en-us/dotnet/api/microsoft.data.sqlite.sqliteconnection?view=msdata-sqlite-1.0.0
    // https://www.tutorialspoint.com/sqlite/sqlite_syntax.htm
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
                cmd.Parameters.AddWithValue("@p", HashPassword(pass));
                cmd.ExecuteNonQuery();
                return true;
            }
            catch (SQLiteException) { return false; }
        }

        // Hashes passwords using PBKDF2 with SHA256, over 100,000 iterations (https://www.rfc-editor.org/info/rfc2898/ && https://www.rfc-editor.org/info/rfc6234/) - Andrew
        private static string HashPassword(string password)
        {
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            var kdf = new Rfc2898DeriveBytes(password, salt, 100000, HashAlgorithmName.SHA256); // https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.rfc2898derivebytes?view=netcore-3.1
            byte[] hash = kdf.GetBytes(32);
            return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
        }

        // Verifies a password against a stored hash in database, using the same PBKDF2 parameters - Andrew
        private static bool VerifyPassword(string password, string stored)
        {
            string[] parts = stored.Split(':');
            byte[] salt = Convert.FromBase64String(parts[0]);
            byte[] expected = Convert.FromBase64String(parts[1]);
            var kdf = new Rfc2898DeriveBytes(password, salt, 100000, HashAlgorithmName.SHA256);
            byte[] actual = kdf.GetBytes(32);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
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
            return stored != null && VerifyPassword(pass, stored.ToString());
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