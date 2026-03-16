using Server;
using Server.Game;
using Server.Game.Room;
using ServerCore;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

class PacketHandler
{
    public static void C_ErrorCodeHandler(PacketSession session, IPacket packet)
    {

    }

    /// <summary>
    /// 게임에 접속했을 경우
    /// </summary>
    /// <param name="session"></param>
    /// <param name="packet"></param>
    public static void C_PlayerConnectHandler(PacketSession session, IPacket packet)
    {
        C_PlayerConnect connectPacket = packet as C_PlayerConnect;
        ClientSession clientSession = session as ClientSession;
        
        clientSession.HandleConnect(connectPacket);
        GameLogic.Instance.Push(GameLogic.Instance.Lobby.Enter, clientSession.MyUser);
        Console.WriteLine($"Call PlayerConnect [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}]");
    }

    /// <summary>
    /// 게임 대기실에서 떠날 경우
    /// </summary>
    /// <param name="session"></param>
    /// <param name="packet"></param>
    public static void C_LeaveGameHandler(PacketSession session, IPacket packet)
    {
        C_LeaveGame leavePacket = packet as C_LeaveGame;
        ClientSession clientSession = session as ClientSession;

        if (clientSession.MyUser.Room == null)
        {
            return;
        }

        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;
        Console.WriteLine($"Call Leave Room [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}]");
        room.Push(room.LeaveWaiting, clientSession.MyUser);
    }

    /// <summary>
    /// 게임 방 목록 요청
    /// </summary>
    /// <param name="session"></param>
    /// <param name="packet"></param>
    public static void C_GameRoomListHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;

        GameRoomLobby room = clientSession.MyUser.Room as GameRoomLobby;

        room.Push(() =>
        {
            S_GameRoomList pkt = new S_GameRoomList();
            pkt.rooms.AddRange(GameLogic.Instance.CachedRoomList);
            clientSession.Send(pkt);
        });

        Console.WriteLine($"Call Room List [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}]");
    }

    /// <summary>
    /// 채팅 패킷
    /// </summary>
    /// <param name="session"></param>
    /// <param name="packet"></param>
    public static void C_GameChatHandler(PacketSession session, IPacket packet)
    {
        C_GameChat pkt = packet as C_GameChat;
        ClientSession clientSession = session as ClientSession;

        S_GameChat chatPacket = new S_GameChat();
        chatPacket.playerId = clientSession.SessionId;
        chatPacket.chat = pkt.chat;
        chatPacket.playerName = pkt.playerName;

        var room = clientSession.MyUser.Room;

        room.Push(room.Broadcast, chatPacket);
        Console.WriteLine($"Call GameChat [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}], [chat : {pkt.playerName} : {pkt.chat}]");
    }

    /// <summary>
    /// 방을 생성해서 들어왔을 경우
    /// </summary> 
    /// <param name="session"></param>
    /// <param name="packet"></param>
    public static void C_CreateGameRoomHandler(PacketSession session, IPacket packet)
    {
        C_CreateGameRoom pkt = packet as C_CreateGameRoom;
        ClientSession clientSession = session as ClientSession;

        User user = clientSession.MyUser;

        GameLogic.Instance.Lobby.Push(() =>
        {
            GameLogic.Instance.Lobby.Leave(user);

            GameLogic.Instance.Push(() =>
            {
                GameRoomActual room = GameLogic.Instance.AddActual(user);
                room.roomName = pkt.roomName;
                room.roomLimit = pkt.roomLimit;

                room.Push(room.Enter, user);
            });
        });

        Console.WriteLine($"Call CreateGameRoom [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}], [roomInfo : Name - {pkt.roomName} / Limit - {pkt.roomLimit}]");
    }

    /// <summary>
    /// 로비에서 방을 골라서 접속했을 경우
    /// </summary>
    /// <param name="session"></param>
    /// <param name="packet"></param>
    public static void C_GameRoomConnectCallHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;
        C_GameRoomConnectCall pkt = packet as C_GameRoomConnectCall;

        Console.WriteLine($"Call GameRoomConnectCall [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}]");
        //GameRoomActual room = null;
        //if (GameLogic.Instance.Rooms.TryGetValue(pkt.roomId, out room))
        //{
        //    GameLogic.Instance.Push(() => GameLogic.Instance.Rooms[pkt.roomId].Enter(clientSession.MyUser));
        //}
        //else
        //{
        //    Console.WriteLine("Server-Error [존재하지 않는 방입니다.]");
        //    S_ErrorCode error = new S_ErrorCode();
        //    error.code = 103;
        //    error.message = "존재하지 않는 방입니다.";

        //    clientSession.Send(error);
        //}
        GameLogic.Instance.Lobby.Push(GameLogic.Instance.TryEnterRoom, clientSession.MyUser, pkt.roomId);
    }

    public static void C_EnterOkHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;
        C_GameRoomConnectCall pkt = packet as C_GameRoomConnectCall;


        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;

        Console.WriteLine($"Call EnterOkCall [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}]");
        room.Push(room.EnterOk, clientSession);
    }

    public static void C_GameRoomInfoHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;

        //GameRoom room = clientSession.Room;

        Console.WriteLine($"Call GameRoomConnectSucess [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}]");
    }

    public static void C_GameRoomInfoRefreshHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;

        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;

        Console.WriteLine($"Call GameRoomInfoRefresh [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}]");
        // Program.RoomManager.Push(() => room.Refresh(clientSession));
        room.Push(room.RefreshInGameRoom, clientSession.MyUser);
    }

    public static void C_InGameReadyHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;
        User user = clientSession.MyUser;
        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;

        Console.WriteLine($"Call InGameReady [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}], [Status : {user.isReady} -> {!user.isReady}], [roomId : {user.Room.RoomId}]");
        room.Push(room.setReady, clientSession);
    }

    public static void C_GameRoomPlayerListHandler(PacketSession session, IPacket packet)
    {

    }

    public static void C_GameStartHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;

        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;

        Console.WriteLine($"Call GameStart [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}], [roomId : {clientSession.MyUser.Room.RoomId}]");
        room.Push(room.GameStartCall, clientSession);
    }

    public static void C_DealHoleCardsHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;
        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;
        /*
         * 11-18일 이후 수정사항
         * DealHole체크를 방장한테만 받기 때문에 다른 유저가 로딩이 안료되기 이전에
         * 게임을 시작하여 NULL문제가 뜨는 현상을 수정함
         * InGameLoadingComplete 패킷을 이용하여 로딩이 완료된 플레이어의 카운트를 새는 방식으로 변경함
         * 따라서 이제 사용하지 않음
         */
        Console.WriteLine($"Call DealHoleCards [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}], [roomId : {clientSession.MyUser.Room.RoomId}]");
        room.Push(room.GameStart);
    }

    public static void C_ChipStackSyncHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;
        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;

        Console.WriteLine($"Call ChipStackSync [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}], [roomId : {clientSession.MyUser.Room.RoomId}]");
        room.Push(room.chipStackSync);
    }

    public static void C_UserDataSyncHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;
        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;

        Console.WriteLine($"Call UserDataSync [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}], [roomId : {clientSession.MyUser.Room.RoomId}]");
        room.Push(room.AfterUserDataSync);
    }

    public static void C_DealerButtonHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;
        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;

        Console.WriteLine($"Call SetDealerButton [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}], [roomId : {clientSession.MyUser.Room.RoomId}]");
        room.Push(room.PayBlind);
    }
    
    public static void C_BetHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;
        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;
        C_Bet bet = packet as C_Bet;

        Console.WriteLine($"Call Bet [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}], [Action : {bet.info}, Pay : {bet?.chip}], [roomId : {clientSession.MyUser.Room.RoomId}]");
        room.Push(room.Bet, clientSession, bet);
    }

    public static void C_DealHoleCardsTriggerHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;


        Console.WriteLine($"Call DealHoleCardsTrigger [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}], [roomId : {clientSession.MyUser.Room.RoomId}]");
    }

    public static void C_InGameLoadingCompleteHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;
        C_InGameLoadingComplete pkt = packet as C_InGameLoadingComplete;

        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;

        Console.WriteLine($"Call InGameLoadingComplete [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}]");
        room.Push(room.LoadingComplete, clientSession, pkt);
    }

    public static void C_CommunityCardsHandler(PacketSession session, IPacket packet)
    {

    }

    public static void C_FoldHandler(PacketSession session, IPacket packet)
    {

    }

    public static void C_ShowDownHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;
        C_ShowDown pkt = packet as C_ShowDown;

        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;

        Console.WriteLine($"Call ShowDown [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}], [roomId : {clientSession.MyUser.Room.RoomId}]");
        room.Push(room.Result, clientSession);
    }

    public static void C_WinnerHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;
        C_ShowDown pkt = packet as C_ShowDown;

        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;

        Console.WriteLine($"Call Winner [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}], [roomId : {clientSession.MyUser.Room.RoomId}]");
        room.Push(room.chipStackSync);
    }

    public static void C_LeaveInGameHandler(PacketSession session, IPacket packet)
    {
        ClientSession clientSession = session as ClientSession;
        C_ShowDown pkt = packet as C_ShowDown;

        GameRoomActual room = clientSession.MyUser.Room as GameRoomActual;

        Console.WriteLine($"Call LeaveInGame [session : {clientSession.SessionId}], [endPoint : {clientSession.endPoint}], [roomId : {clientSession.MyUser.Room.RoomId}]");
        room.Push(room.LeaveInGame, clientSession);
    }
}