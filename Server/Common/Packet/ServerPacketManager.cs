using ServerCore;
using System;
using System.Collections.Generic;

public class PacketManager
{
    #region Singleton
    static PacketManager _instance = new PacketManager();
    public static PacketManager Instance { get { return _instance; } }
    #endregion

    PacketManager()
    {
        Register();
    }

    Dictionary<ushort, Func<PacketSession, ArraySegment<byte>, IPacket>> _makeFunc = new Dictionary<ushort, Func<PacketSession, ArraySegment<byte>, IPacket>>();
    Dictionary<ushort, Action<PacketSession, IPacket>> _handler = new Dictionary<ushort, Action<PacketSession, IPacket>>();

    public void Register()
    {

        _makeFunc.Add((ushort)PacketID.C_PlayerConnect, MakePacket<C_PlayerConnect>);
        _handler.Add((ushort)PacketID.C_PlayerConnect, PacketHandler.C_PlayerConnectHandler);


        _makeFunc.Add((ushort)PacketID.C_LeaveGame, MakePacket<C_LeaveGame>);
        _handler.Add((ushort)PacketID.C_LeaveGame, PacketHandler.C_LeaveGameHandler);


        _makeFunc.Add((ushort)PacketID.C_GameRoomList, MakePacket<C_GameRoomList>);
        _handler.Add((ushort)PacketID.C_GameRoomList, PacketHandler.C_GameRoomListHandler);


        _makeFunc.Add((ushort)PacketID.C_GameChat, MakePacket<C_GameChat>);
        _handler.Add((ushort)PacketID.C_GameChat, PacketHandler.C_GameChatHandler);


        _makeFunc.Add((ushort)PacketID.C_CreateGameRoom, MakePacket<C_CreateGameRoom>);
        _handler.Add((ushort)PacketID.C_CreateGameRoom, PacketHandler.C_CreateGameRoomHandler);


        _makeFunc.Add((ushort)PacketID.C_GameRoomInfo, MakePacket<C_GameRoomInfo>);
        _handler.Add((ushort)PacketID.C_GameRoomInfo, PacketHandler.C_GameRoomInfoHandler);


        _makeFunc.Add((ushort)PacketID.C_GameRoomConnectCall, MakePacket<C_GameRoomConnectCall>);
        _handler.Add((ushort)PacketID.C_GameRoomConnectCall, PacketHandler.C_GameRoomConnectCallHandler);


        _makeFunc.Add((ushort)PacketID.C_GameRoomPlayerList, MakePacket<C_GameRoomPlayerList>);
        _handler.Add((ushort)PacketID.C_GameRoomPlayerList, PacketHandler.C_GameRoomPlayerListHandler);


        _makeFunc.Add((ushort)PacketID.C_GameRoomInfoRefresh, MakePacket<C_GameRoomInfoRefresh>);
        _handler.Add((ushort)PacketID.C_GameRoomInfoRefresh, PacketHandler.C_GameRoomInfoRefreshHandler);


        _makeFunc.Add((ushort)PacketID.C_InGameReady, MakePacket<C_InGameReady>);
        _handler.Add((ushort)PacketID.C_InGameReady, PacketHandler.C_InGameReadyHandler);


        _makeFunc.Add((ushort)PacketID.C_GameStart, MakePacket<C_GameStart>);
        _handler.Add((ushort)PacketID.C_GameStart, PacketHandler.C_GameStartHandler);


        _makeFunc.Add((ushort)PacketID.C_DealHoleCards, MakePacket<C_DealHoleCards>);
        _handler.Add((ushort)PacketID.C_DealHoleCards, PacketHandler.C_DealHoleCardsHandler);


        _makeFunc.Add((ushort)PacketID.C_ChipStackSync, MakePacket<C_ChipStackSync>);
        _handler.Add((ushort)PacketID.C_ChipStackSync, PacketHandler.C_ChipStackSyncHandler);


        _makeFunc.Add((ushort)PacketID.C_UserDataSync, MakePacket<C_UserDataSync>);
        _handler.Add((ushort)PacketID.C_UserDataSync, PacketHandler.C_UserDataSyncHandler);


        _makeFunc.Add((ushort)PacketID.C_DealerButton, MakePacket<C_DealerButton>);
        _handler.Add((ushort)PacketID.C_DealerButton, PacketHandler.C_DealerButtonHandler);


        _makeFunc.Add((ushort)PacketID.C_Bet, MakePacket<C_Bet>);
        _handler.Add((ushort)PacketID.C_Bet, PacketHandler.C_BetHandler);


        _makeFunc.Add((ushort)PacketID.C_DealHoleCardsTrigger, MakePacket<C_DealHoleCardsTrigger>);
        _handler.Add((ushort)PacketID.C_DealHoleCardsTrigger, PacketHandler.C_DealHoleCardsTriggerHandler);


        _makeFunc.Add((ushort)PacketID.C_InGameLoadingComplete, MakePacket<C_InGameLoadingComplete>);
        _handler.Add((ushort)PacketID.C_InGameLoadingComplete, PacketHandler.C_InGameLoadingCompleteHandler);


        _makeFunc.Add((ushort)PacketID.C_CommunityCards, MakePacket<C_CommunityCards>);
        _handler.Add((ushort)PacketID.C_CommunityCards, PacketHandler.C_CommunityCardsHandler);


        _makeFunc.Add((ushort)PacketID.C_ErrorCode, MakePacket<C_ErrorCode>);
        _handler.Add((ushort)PacketID.C_ErrorCode, PacketHandler.C_ErrorCodeHandler);


        _makeFunc.Add((ushort)PacketID.C_EnterOk, MakePacket<C_EnterOk>);
        _handler.Add((ushort)PacketID.C_EnterOk, PacketHandler.C_EnterOkHandler);


        _makeFunc.Add((ushort)PacketID.C_Fold, MakePacket<C_Fold>);
        _handler.Add((ushort)PacketID.C_Fold, PacketHandler.C_FoldHandler);


        _makeFunc.Add((ushort)PacketID.C_ShowDown, MakePacket<C_ShowDown>);
        _handler.Add((ushort)PacketID.C_ShowDown, PacketHandler.C_ShowDownHandler);


        _makeFunc.Add((ushort)PacketID.C_Winner, MakePacket<C_Winner>);
        _handler.Add((ushort)PacketID.C_Winner, PacketHandler.C_WinnerHandler);


        _makeFunc.Add((ushort)PacketID.C_LeaveInGame, MakePacket<C_LeaveInGame>);
        _handler.Add((ushort)PacketID.C_LeaveInGame, PacketHandler.C_LeaveInGameHandler);


    }

    public void OnRecvPacket(PacketSession session, ArraySegment<byte> buffer, Action<PacketSession, IPacket> onRecvCallback = null)
    {
        ushort count = 0;

        ushort size = BitConverter.ToUInt16(buffer.Array, buffer.Offset);
        count += 2;
        ushort id = BitConverter.ToUInt16(buffer.Array, buffer.Offset + count);
        count += 2;

        Func<PacketSession, ArraySegment<byte>, IPacket> func = null;
        if(_makeFunc.TryGetValue(id, out func))
        {
            IPacket packet = func.Invoke(session, buffer);
            if (onRecvCallback != null)
            {
                onRecvCallback.Invoke(session, packet);
            }
            else
            {
                HandlePacket(session, packet);
            }
        }
    }

    T MakePacket<T>(PacketSession session, ArraySegment<byte> buffer) where T : IPacket, new()
    {
        T pkt = new T();
        pkt.Read(buffer);
        return pkt;
    }

    public void HandlePacket(PacketSession session, IPacket packet)
    {
        Action<PacketSession, IPacket> action = null;
        if (_handler.TryGetValue(packet.Protocol, out action))
        {
            action.Invoke(session, packet);
        }
    }
}
