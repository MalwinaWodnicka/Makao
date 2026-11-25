
using System.Collections.Generic;
using UnityEngine;

internal static class BotStrategy
{
    public static Card ChooseCard(PlayerStrategy strategy, List<Card> legalCards)
    {
        if (legalCards.Count == 0 || strategy == PlayerStrategy.Manual)
        {
            return null;
        }

        if (strategy == PlayerStrategy.Random)
        {
            return legalCards[Random.Range(0, legalCards.Count)];
        }

        Card bestCard = legalCards[0];
        int bestScore = GetCardScore(strategy, bestCard);

        for (int i = 1; i < legalCards.Count; i++)
        {
            Card card = legalCards[i];
            int score = GetCardScore(strategy, card);

            if (score > bestScore)
            {
                bestCard = card;
                bestScore = score;
            }
        }

        return bestCard;
    }

    private static int GetCardScore(PlayerStrategy strategy, Card card)
    {
        int benefit = 0;
        int risk = 1;

        switch (card.Rank)
        {
            case CardRank.Two:
            case CardRank.Three:
                benefit = 5;
                risk = 5;
                break;

            case CardRank.Four:
                benefit = 4;
                risk = 4;
                break;

            case CardRank.Jack:
            case CardRank.Queen:
            case CardRank.Ace:
                benefit = 1;
                risk = 3;
                break;
                
            case CardRank.King:
                if (card.Suit == CardSuit.Hearts || card.Suit == CardSuit.Spades)
                {
                    benefit = 5;
                    risk = 5;
                }
                break;
        }
        if (strategy == PlayerStrategy.Offensive)
        {
            return 1 + 3 * benefit;
        }
        return 1 - 3 * risk;

    }
}
