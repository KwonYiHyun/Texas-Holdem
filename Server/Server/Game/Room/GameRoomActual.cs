using Holdem;
using System;
using System.Collections.Generic;
using System.Text;
using static S_GameRoomList;

namespace Server.Game.Room
{
    public class GameRoomActual : GameRoom
    {
        public int roomLimit;
        public string roomName;
        public User owner;
        public bool isStartGame = false;
        public bool isEndGame = false;

        public Table table;

        int playerCount = 0;
        int countStack = 0, contStack2 = 0;
        int index = 0;
        int loadingCount = 0;

        public override void OnEnter(User user)
        {
            // 이미 게임이 시작되있다면
            if (isStartGame)
            {
                SendError(user.Session, 101, "이미 게임이 진행중인 방입니다.");
                return;
            }

            // 이미 최대 인원이라면
            if (roomLimit <= _users.Count)
            {
                SendError(user.Session, 102, "방 인원이 가득 찼습니다.");
                return;
            }

            _users.Add(user);
            user.Room = this;

            S_EnterOk pkt = new S_EnterOk();
            user.Session.Send(pkt);
        }

        public override void OnLeave(User user)
        {
            int index = 0;
            foreach (var u in _users)
            {
                if (u.Session.SessionId == user.Session.SessionId && isEndGame == false)
                {
                    table[index].Fold(table.getPot(), index, table);

                    // 지금 내 차례였다면
                    if (table.getCurrentIndex() % 4 == index)
                    {
                        SetBet();
                    }

                    S_Fold fold = new S_Fold();
                    fold.playerId = index;
                    user.isFold = true;
                    Broadcast(fold);
                }
                index++;
            }

            _users.Remove(user);

            if (user.Room.RoomPlayers == 0)
            {
                GameLogic.Instance.Rooms.Remove(user.Room.RoomId);
            }
        }

        public void EnterOk(ClientSession session)
        {
            // 다른사람들한테 들어왔다고 알림
            S_BroadcastEnterGame enter = new S_BroadcastEnterGame();
            enter.playerName = session.MyUser.userName;
            enter.sessionId = session.SessionId;
            Broadcast(enter);
        }

        public void LeaveWaiting(User user)
        {
            if (user.Session == null) return;
            if (user.Room == null) return;

            _users.Remove(user);

            GameRoomActual room = user.Room as GameRoomActual;

            // 나간 사람이 방장이였다면
            if (user == owner)
            {
                // 방에 사람이 남아있는 상태에서 방장이 나간다면
                if (_users.Count > 0)
                {
                    owner = _users[0];
                    owner.isReady = true;
                    owner.isLeader = true;

                    user.isLeader = false;
                    user.isReady = false;
                    RefreshInGameRoom(user);
                }
                // 방에 아무도 없는 상태에서 방장이 나간다면
                else
                {
                    // 여기서 방터짐
                    // Program.RoomManager.Push(() => Program.RoomManager.Remove(session));
                    user.isLeader = false;
                    user.isReady = false;
                    RefreshInGameRoom(user);
                    GameLogic.Instance.Rooms.Remove(room.RoomId);
                }
            }

            user.Room = GameLogic.Instance.Lobby;

            S_LeaveGame leave = new S_LeaveGame();
            user.Session.Send(leave);

            user.isReady = false;
            user.isLeader = false;

            if (!isStartGame)
            {
                S_BroadcastEnterGame enter = new S_BroadcastEnterGame();
                enter.playerName = user.userName;
                enter.sessionId = user.Session.SessionId;
                Broadcast(enter);
            }
        }

        public void LeaveInGame(ClientSession session)
        {
            _users.Remove(session.MyUser);
            session.MyUser.Room = GameLogic.Instance.Lobby;
            session.MyUser.isLeader = false;
            session.MyUser.isReady = false;

            S_LeaveInGame pkt = new S_LeaveInGame();
            session.Send(pkt);
            if (_users.Count == 0)
            {
                GameLogic.Instance.Rooms.Remove(RoomId);
            }
        }

        public void Refresh(ClientSession session)
        {
            RefreshInGameRoom(session.MyUser);
        }

        public void RefreshInGameRoom(User user)
        {
            S_GameRoomInfo gameRoomInfo = new S_GameRoomInfo();
            GameRoomActual room = user.Room as GameRoomActual;

            gameRoomInfo.roomLimit = room.roomLimit;
            gameRoomInfo.roomName = room.roomName;
            gameRoomInfo.playerCount = room.RoomPlayers;

            S_GameRoomInfo.Players player;

            foreach (User u in _users)
            {
                player.playerName = u.userName;
                if (u.Session.SessionId == user.Session.SessionId)
                {
                    player.isMine = true;
                }
                else
                {
                    player.isMine = false;
                }
                if (u.Session.SessionId == room.owner.Session.SessionId)
                {
                    player.isLeader = true;
                }
                else
                {
                    player.isLeader = false;
                }
                player.isReady = u.isReady;
                player.sessionId = u.Session.SessionId;
                gameRoomInfo.playerss.Add(player);
            }
            user.Session.Send(gameRoomInfo);
        }

        public void GameStart()
        {
            PlayerList playerList = new PlayerList();
            foreach (var s in _users)
            {
                Player p = new Player(s.userName, 100000);
                playerList.Add(p);
                s.isFold = false;
            }
            playerCount = _users.Count;
            table = new Table(playerList);

            UserDataSync();
        }

        public void AfterUserDataSync()
        {
            S_DealerButton dealerButton = new S_DealerButton();
            dealerButton.index = table.getDealerPosition();

            // 돈 동기화
            chipStackSync();

            Broadcast(dealerButton);
        }

        public void Bet(ClientSession session, C_Bet pkt)
        {
            switch (pkt.info)
            {
                case "check":
                    table[table.getCurrentIndex()].Check(table.getPot(), table.getCurrentIndex(), table);
                    break;
                case "call":
                    table[table.getCurrentIndex()].Call(table.getPot(), table.getCurrentIndex(), table);
                    Console.WriteLine($"Call chip : {table.getPot().getMaximumAmountPutIn()}");
                    break;
                case "bet":
                    table[table.getCurrentIndex()].Bet(pkt.chip, table.getPot(), table.decrementIndex(table.getCurrentIndex()), table);
                    break;
                case "raise":
                    table[table.getCurrentIndex()].Raise(pkt.chip, table.getPot(), table.decrementIndex(table.getCurrentIndex()), table);
                    break;
                case "fold":
                    table[table.getCurrentIndex()].Fold(table.getPot(), table.getCurrentIndex(), table);
                    S_Fold fold = new S_Fold();
                    fold.playerId = table.getCurrentIndex() % 4;
                    session.MyUser.isFold = true;
                    Broadcast(fold);
                    break;
                case "allin":
                    // table[table.getCurrentIndex()].AllIn(table.getPot(), table.getCurrentIndex());
                    table[table.getCurrentIndex()].AllIn(table.getPot(), table.decrementIndex(table.getCurrentIndex()), table);
                    break;
                default:
                    Console.WriteLine($"Bet Exception! [roomId : {RoomId}]");
                    break;
            }

            if (table.beginNextTurn() && !table.PlayerWon())
            {
                SetBet();
                chipStackSync();
                if (table.PlayerWon())
                {
                    Console.WriteLine($"PlayerWon! [roomId : {RoomId}]");
                    table.DealFlop();
                    DealFlop();
                }
            }
            else
            {
                // 턴이 넘어갔다고

                // chipStackSync();

                // table.TurnCount = 0;

                if (table[0].getHand().Count() == 2)
                {
                    table.DealFlop();
                    DealFlop();
                }
                else if (table[0].getHand().Count() == 5)
                {
                    table.DealTurn();
                    DealTurn();
                }
                else if (table[0].getHand().Count() == 6)
                {
                    table.DealRiver();
                    DealRiver();
                }
                else if (table[0].getHand().Count() == 7)
                {
                    Showdown();
                    return;
                }
                SetBet();
            }
        }

        public void Result(ClientSession session)
        {
            Console.WriteLine($"Call Result! roomId : {RoomId}");
            if (table == null) return;
            // int pcount = table.getWinners().Count;
            int pcount = table.getMainPotWinners().getWinners().Count;
            string mainPot = "";
            string sidePot = "";
            if (pcount == 0)
            {
                mainPot = "No Won!";
            }
            else if (pcount == 1)
            {
                mainPot = $"Winner is {table.getMainPotWinners().getWinners()[0].Name} {table.getMainPotWinners().getWinners()[0].myHand}";
            }
            else
            {
                string winners = "Winner is ";
                string hand = "";
                int k = pcount - 1;
                for (int i = 0; i < pcount; i++)
                {
                    if (i == k)
                    {
                        winners = winners.Substring(0, winners.Length - 2);
                        winners += " and " + table.getMainPotWinners().getWinners()[i].Name + "!!";
                    }
                    else
                    {
                        winners += table.getMainPotWinners().getWinners()[i].Name + ", ";
                        hand += "\n" + table.getMainPotWinners().getWinners()[i].myHand;
                    }
                }

                mainPot = winners + hand;
            }


            S_Winner pkt = new S_Winner();
            pkt.mainPot = mainPot;
            pkt.sidePot = sidePot;

            session.Send(pkt);
        }

        public void Showdown()
        {
            Console.WriteLine("showdown!");
            chipStackSync();
            //owner = null;
            isEndGame = true;
            // TODO 마지막 칩 동기화
            // chipStackSync();

            S_ShowDown pkt = new S_ShowDown();

            foreach (var s in table.getPlayers())
            {
                S_ShowDown.Hand1 hand1;
                hand1.rank1 = s.myHand.getCard(0).getRank();
                hand1.suit1 = s.myHand.getCard(0).getSuit();
                S_ShowDown.Hand2 hand2;
                hand2.rank2 = s.myHand.getCard(1).getRank();
                hand2.suit2 = s.myHand.getCard(1).getSuit();
                pkt.hand1s.Add(hand1);
                pkt.hand2s.Add(hand2);
            }
            Broadcast(pkt);

            table.Showdown();
            //chipStackSync();
        }

        public void DealFlop()
        {
            S_CommunityCards pkt = new S_CommunityCards();

            S_CommunityCards.Card card = new S_CommunityCards.Card();
            card.rank = table.getCommunityCards()[0].getRank();
            card.suit = table.getCommunityCards()[0].getSuit();
            pkt.cards.Add(card);

            card.rank = table.getCommunityCards()[1].getRank();
            card.suit = table.getCommunityCards()[1].getSuit();
            pkt.cards.Add(card);

            card.rank = table.getCommunityCards()[2].getRank();
            card.suit = table.getCommunityCards()[2].getSuit();
            pkt.cards.Add(card);

            Broadcast(pkt);

            table.setCurrentIndex(table.incrementIndex(table.getCurrentIndex()));
            if (table.beginNextTurn() == false && table[0].getHand().Count() == 5 || table.PlayerWon())
            {
                table.DealTurn();
                DealTurn();
                return;
            }
            else
            {
                table.setCurrentIndex(table.decrementIndex(table.getCurrentIndex()));
            }
            chipStackSync();
            Console.WriteLine($"DealFlop [roomId : {RoomId}]");
        }

        public void DealTurn()
        {
            S_CommunityCards pkt = new S_CommunityCards();

            S_CommunityCards.Card card;
            card.rank = table.getCommunityCards()[3].getRank();
            card.suit = table.getCommunityCards()[3].getSuit();
            pkt.cards.Add(card);

            Broadcast(pkt);

            table.setCurrentIndex(table.incrementIndex(table.getCurrentIndex()));
            if (table.beginNextTurn() == false && table[0].getHand().Count() == 6 || table.PlayerWon())
            {
                table.DealRiver();
                DealRiver();
                return;
            }
            else
            {
                table.setCurrentIndex(table.decrementIndex(table.getCurrentIndex()));
            }
            chipStackSync();
            Console.WriteLine($"DealTurn [roomId : {RoomId}]");
        }

        public void DealRiver()
        {
            S_CommunityCards pkt = new S_CommunityCards();

            S_CommunityCards.Card card;
            card.rank = table.getCommunityCards()[4].getRank();
            card.suit = table.getCommunityCards()[4].getSuit();
            pkt.cards.Add(card);

            Broadcast(pkt);

            table.setCurrentIndex(table.incrementIndex(table.getCurrentIndex()));
            if (table.beginNextTurn() == false && table[0].getHand().Count() == 7 || table.PlayerWon())
            {
                Showdown();
                return;
            }
            else
            {
                table.setCurrentIndex(table.decrementIndex(table.getCurrentIndex()));
            }
            chipStackSync();
            Console.WriteLine($"DealRiver [roomId : {RoomId}]");
        }

        public void SetBet()
        {
            // index 다음사람으로 넘기는 함수
            table.setCurrentIndex(table.incrementIndex(table.getCurrentIndex()));
            index = table.getCurrentIndex() % playerCount;
            S_Bet bet = new S_Bet();
            bet.playerId = index;
            if (table.getPot().getMaximumAmountPutIn() > table[table.getCurrentIndex()].ChipStack)
            {
                bet.minAmount = table[table.getCurrentIndex()].ChipStack;
            }
            else
            {
                bet.minAmount = table.getPot().getMaximumAmountPutIn();
            }
            bet.canAllIn = table[table.getCurrentIndex()].canAllIn(table.getPot());
            bet.canFold = table[table.getCurrentIndex()].canFold(table.getPot());
            bet.canCall = table[table.getCurrentIndex()].canCall(table.getPot());
            bet.canCheck = table[table.getCurrentIndex()].canCheck(table.getPot());
            bet.canRaise = table[table.getCurrentIndex()].canRaise(table.getPot());
            bet.canBet = table[table.getCurrentIndex()].canBet(table.getPot());

            Broadcast(bet);

            Console.WriteLine($"SetBet [roomId : {RoomId}]");
        }

        public void PayBlind()
        {
            table.PaySmallBlind();
            table.PayBigBlind();

            chipStackSync();

            table.DealHoleCards();

            S_DealHoleCards pkt;
            countStack = 0;

            S_DealHoleCardsTrigger trigger = new S_DealHoleCardsTrigger();
            Broadcast(trigger);

            foreach (var players in table.getPlayers())
            {
                pkt = new S_DealHoleCards();

                S_DealHoleCards.Hand hand;
                hand.rank = players.myHand.getCard(0).getRank();
                hand.suit = players.myHand.getCard(0).getSuit();
                pkt.hands.Add(hand);
                hand.rank = players.myHand.getCard(1).getRank();
                hand.suit = players.myHand.getCard(1).getSuit();
                pkt.hands.Add(hand);
                _users[countStack].Session.Send(pkt);
                countStack++;
            }

            SetBet();
        }

        public void chipStackSync()
        {
            S_ChipStackSync pkt;
            countStack = 0;

            foreach (var players in table.getPlayers())
            {
                pkt = new S_ChipStackSync();
                S_ChipStackSync.Player player;

                contStack2 = 0;
                foreach (var playerss in table.getPlayers())
                {
                    player.playerId = contStack2;
                    player.chip = playerss.ChipStack;
                    if (players == playerss)
                    {
                        player.isMine = true;
                    }
                    else
                    {
                        player.isMine = false;
                    }

                    contStack2++;
                    pkt.players.Add(player);
                }
                pkt.pot = table.getPot().Amount;
                if (_users.Count > countStack)
                {
                    _users[countStack].Session.Send(pkt);
                }
                countStack++;
            }
            Console.WriteLine($"Call chipSync [roomId : {RoomId}]");
        }

        public void UserDataSync()
        {
            S_UserDataSync pkt;

            countStack = 0;

            foreach (var players in table.getPlayers())
            {
                pkt = new S_UserDataSync();
                S_UserDataSync.Player player;

                contStack2 = 0;
                foreach (var playerss in table.getPlayers())
                {
                    player.playerId = contStack2;
                    player.playerName = playerss.Name;
                    if (players == playerss)
                    {
                        player.isMine = true;
                    }
                    else
                    {
                        player.isMine = false;
                    }

                    contStack2++;
                    pkt.players.Add(player);
                }

                _users[countStack].Session.Send(pkt);
                countStack++;
            }
        }

        public void LoadingComplete(ClientSession session, C_InGameLoadingComplete pkt)
        {
            loadingCount++;

            if (loadingCount == _users.Count)
            {
                GameStart();
            }
        }

        public void setReady(ClientSession session)
        {
            int index = 0;
            for (int i = 0; i < _users.Count; i++)
            {
                if (session.SessionId == _users[i].Session.SessionId)
                {
                    index = i;
                }
            }
            _users[index].isReady = !_users[index].isReady;

            S_BroadcastEnterGame enter = new S_BroadcastEnterGame();
            enter.playerName = session.MyUser.userName;
            enter.sessionId = session.SessionId;
            Broadcast(enter);
        }

        public void GameStartCall(ClientSession session)
        {
            bool isStart = true;
            foreach (var s in _users)
            {
                isStart &= s.isReady;
            }

            isStartGame = isStart;
            if (isStartGame)
            {
                S_GameStart pkt = new S_GameStart();
                pkt.isStart = isStart;
                Broadcast(pkt);
            }
        }

        public override void OnInit()
        {
            
        }
    }
}
