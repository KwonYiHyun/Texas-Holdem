using Holdem;
using System;
using System.Collections.Generic;
using System.Text;

namespace Server.Contents
{
    class test
    {
        Table table = new Table();
        int timerCount = 0;
        int showdownCount = 0;

        void TurnMethod(object sender, EventArgs e)
        {
            timerCount++;

            if (table.PlayerWon())
            {
                table.setCurrentIndex(table.incrementIndexShowdown(table.getCurrentIndex()));
                table[table.getCurrentIndex()].CollectMoney(table.getPot());
                // Turn Loop Stop
                return;
            }

            if (table.beginNextTurn())
            {
                table.setCurrentIndex(table.incrementIndex(table.getCurrentIndex()));

                if (timerCount == 1)
                    table.PaySmallBlind();
                else if (timerCount == 2)
                    table.PayBigBlind();
                else if (table.getCurrentIndex() == 0)
                {
                    // Turn Loop Stop
                    return;
                }
            }
            else
            {
                table.TurnCount = 0;

                if (table[0].getHand().Count() == 2)
                    table.DealFlop();
                else if (table[0].getHand().Count() == 5)
                    table.DealTurn();
                else if (table[0].getHand().Count() == 6)
                    table.DealRiver();
                else if (table[0].getHand().Count() == 7)
                {
                    // Turn Loop Stop
                    // Showdown Loop Start
                    return;
                }

                int dealerPosition = table.getDealerPosition();
                table.setCurrentIndex(table.getDealerPosition());
                table.getPot().AgressorIndex = table.getDealerPosition();
            }
        }

        void ShowdownMethod(object sender, EventArgs e)
        {
            showdownCount++;

            if (showdownCount > table.getPot().getPlayersInPot().Count)
            {
                table.Showdown();
                // Showdown Loop Stop
            }
            else
            {
                int currentIndex = table.incrementIndexShowdown(table.getCurrentIndex());

                table.setCurrentIndex(currentIndex);
                table[currentIndex].getHand()[0].FaceUp = true;
                table[currentIndex].getHand()[1].FaceUp = true;

                Hand bestHand = HandCombination.getBestHand(new Hand(table[currentIndex].getHand()));
            }
        }
    }
}
