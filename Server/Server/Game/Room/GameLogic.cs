using Server.Game.Room;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Server.Game
{
    public class GameLogic : JobSerializer
    {
        public static GameLogic Instance { get; } = new GameLogic();

        public GameRoomLobby Lobby { get; set; }
        Dictionary<int, GameRoomActual> _rooms = new Dictionary<int, GameRoomActual>();
        int _roomId = 1;

        private List<S_GameRoomList.Room> _cachedRoomList = new List<S_GameRoomList.Room>();
        public IReadOnlyList<S_GameRoomList.Room> CachedRoomList => _cachedRoomList;

        public Dictionary<int, GameRoomActual> Rooms { get { return _rooms; } }

        public void Init()
        {
            CreateLobby();
            PushAfter(250, UpdateRoomListCache);
        }

        public void TryEnterRoom(User user, int roomId)
        {
            if (_rooms.TryGetValue(roomId, out var room))
            {
                room.Enter(user);
            }
            else
            {
                S_ErrorCode error = new S_ErrorCode();
                error.code = 103;
                error.message = "존재하지 않는 방입니다.";

                user.Session.Send(error);
            }
        }

        // 0.25초마다 방 목록을 캐싱
        private void UpdateRoomListCache()
        {
            List<S_GameRoomList.Room> newList = new List<S_GameRoomList.Room>();
            foreach (GameRoomActual room in _rooms.Values)
            {
                newList.Add(new S_GameRoomList.Room()
                {
                    roomId = room.RoomId,
                    roomName = room.roomName,
                    roomLimit = room.roomLimit,
                    roomPlayers = room.RoomPlayers
                });
            }
            _cachedRoomList = newList;

            PushAfter(250, UpdateRoomListCache);
        }

        public void Update()
        {
            Flush();

            Lobby.Update();

            List<GameRoomActual> rooms = _rooms.Values.ToList();
            foreach (GameRoomActual room in rooms)
            {
                room.Update();
            }
        }

        public GameRoomLobby CreateLobby()
        {
            Lobby = new GameRoomLobby();
            Lobby.Push(Lobby.Init);
            Lobby.type = RoomType.Lobby;
            return Lobby;
        }

        public GameRoomActual AddActual(User user)
        {
            GameRoomActual gameRoom = new GameRoomActual();
            gameRoom.Push(gameRoom.Init);
            gameRoom.type = RoomType.Actual;
            gameRoom.owner = user;
            gameRoom.isStartGame = false;
            gameRoom.isEndGame = false;
            user.isReady = true;
            user.isLeader = true;
            gameRoom.RoomId = _roomId;
            _rooms.Add(_roomId, gameRoom);
            _roomId++;
            return gameRoom;
        }

        //public bool Remove(int roomId)
        //{
        //    return _rooms.Remove(roomId);
        //}

        //public GameRoomActual Find(int roomId)
        //{
        //    GameRoomActual room = null;
        //    if (_rooms.TryGetValue(roomId, out room))
        //        return room;

        //    return null;
        //}
    }
}
