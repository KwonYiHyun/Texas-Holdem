using Server.Game;
using Server.Game.Room;
using ServerCore;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Threading;

namespace Server
{
    public class ClientSession : PacketSession
    {
        public User MyUser { get; set; }
        public int SessionId { get; set; }
        public EndPoint endPoint;

        object _lock = new object();
        List<ArraySegment<byte>> _reserveQueue = new List<ArraySegment<byte>>();

        public void HandleConnect(C_PlayerConnect connectPacket)
        {
            User user = new User();
            user.Session = this;
            user.isReady = false;
            user.isLeader = false;
            user.isFold = false;
            user.userName = connectPacket.playerNickname;
            MyUser = user;

            S_PlayerConnect pkt = new S_PlayerConnect();
            Send(pkt);
        }

        public void Send(IPacket packet)
        {
            lock (_lock)
            {
                _reserveQueue.Add(packet.Write());
            }
        }

        public void FlushSend()
        {
            List<ArraySegment<byte>> sendList = null;

            lock (_lock)
            {
                if (_reserveQueue.Count == 0)
                    return;

                sendList = _reserveQueue;
                _reserveQueue = new List<ArraySegment<byte>>();
            }

            Send(sendList);
        }

        public override void OnConnected(EndPoint endPoint)
        {
            this.endPoint = endPoint;
            Console.WriteLine($"OnConnected : {endPoint}");


            //GameRoom lobby = GameLogic.Instance.Find(1);
            //lobby.Push(lobby.Enter, this);

            //Program.RoomManager.Push(() => Program.RoomManager.LobbyRoom.EnterLobby(this));
        }

        public override void OnRecvPacket(ArraySegment<byte> buffer)
        {
            PacketManager.Instance.OnRecvPacket(this, buffer);
        }

        public override void OnDisconnected(EndPoint endPoint)
        {
            if (MyUser.Room != null)
            {
                if (MyUser.Room.type == RoomType.Lobby)
                {
                    GameLogic.Instance.Push(() =>
                    {
                        GameLogic.Instance.Lobby.Push(GameLogic.Instance.Lobby.Leave, MyUser);
                    });
                } else if (MyUser.Room.type == RoomType.Actual)
                {
                    GameRoomActual room = MyUser.Room as GameRoomActual;

                    if (room.isStartGame == true)
                    {
                        room.Push(room.Leave, MyUser);
                    }
                    else
                    {
                        room.Push(room.LeaveWaiting, MyUser);
                    }
                }
            }

            SessionManager.Instance.Remove(this);
            Console.WriteLine($"OnDisconnected : [endPoint : {endPoint}, sessionId : {SessionId}]");
        }

        public override void OnSend(int numOfBytes)
        {
            //Console.WriteLine($"Transferred bytes: {numOfBytes}");
        }
    }
}
