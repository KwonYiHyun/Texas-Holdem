using ServerCore;
using System;
using System.Collections.Generic;
using System.Text;
using Holdem;

public enum RoomType
{
    Lobby,
    Actual
}

namespace Server.Game
{
    public abstract class GameRoom : JobSerializer
    {
        public int RoomId { get; set; }
        public RoomType type;
        public List<User> _users = new List<User>();
        public int RoomPlayers { get { return _users.Count; } }

        public void Init() {
            OnInit();
        }

        public void Enter(User user) {
            if (user == null) return;
            OnEnter(user);
        }

        public void Leave(User user) {
            if (user == null) return;
            OnLeave(user);
        }

        public void Update()
        {
            Flush();
        }

        public void Broadcast(IPacket pkt)
        {
            foreach (User u in _users)
            {
                u.Session.Send(pkt);
            }
        }

        public void SendError(ClientSession session, int code, string message)
        {
            S_ErrorCode error = new S_ErrorCode();
            error.code = code;
            error.message = message;
            session.Send(error);
        }

        public abstract void OnInit();
        public abstract void OnEnter(User user);
        public abstract void OnLeave(User user);
    }
}
