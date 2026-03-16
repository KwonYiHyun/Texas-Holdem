using System;
using System.Collections.Generic;
using System.Text;

namespace Server.Game.Room
{
    public class GameRoomLobby : GameRoom
    {
        public override void OnInit()
        {

        }

        public override void OnEnter(User user)
        {
            _users.Add(user);
            user.Room = this;
        }

        public override void OnLeave(User user)
        {
            _users.Remove(user);
        }
    }
}
