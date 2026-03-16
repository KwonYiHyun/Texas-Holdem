using Server.Game.Room;
using System;
using System.Collections.Generic;
using System.Text;

namespace Server.Game
{
    public class User
    {
        public ClientSession Session { get; set; }
        public GameRoom Room { get; set; }
        public bool isReady { get; set; }
        public bool isLeader { get; set; }
        public bool isFold { get; set; }
        public string userName { get; set; }
    }
}
