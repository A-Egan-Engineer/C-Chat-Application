using System.Net.Sockets;
using System.Text;

namespace Windows_Forms_Chat
{
    public enum ClientState { Login, Chatting, Playing } // Represents client state with Enum - Andrew

    public class ClientSocket
    {
        public Socket socket;
        public const int BUFFER_SIZE = 2048;
        public byte[] buffer = new byte[BUFFER_SIZE]; 
        // Username of the client - Andrew
        public string username;
        // State handler for client login - Andrew
        public ClientState state = ClientState.Login; 
        // Username of the last user that this client whispered to - Andrew
        public ClientSocket userToReply;
        // True = connected, False = disconnected - Andrew
        public bool connectionState = false;
        // True = moderator, False = not a moderator - Andrew
        public bool isModerator = false;
        // Holds the tile type of the client in the game - Andrew
        public TileType tile = TileType.blank;
        // Holds the messages that are pending to be sent to the client - Andrew
        public StringBuilder pending = new StringBuilder();
    }
}
