using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ExperimentManager : MonoBehaviour
{
    [Header("Ustawienia eksperymentu")]
    [SerializeField] private int numberOfGames = 1000;
    [SerializeField] private int maximumTurns = 1000;
    [SerializeField] private bool runOnStart = false;

    [Header("Strategie graczy")]
    [SerializeField] private PlayerStrategy firstPlayerStrategy = PlayerStrategy.Random;
    [SerializeField] private PlayerStrategy secondPlayerStrategy = PlayerStrategy.Offensive;
    [SerializeField] private PlayerStrategy thirdPlayerStrategy = PlayerStrategy.Passive;

    [Header("Interfejs")]
    [SerializeField] private TMP_Text resultsText;
    [SerializeField] private Button runExperimentButton;

    private readonly List<ExperimentResult> results = new List<ExperimentResult>();

    private void Start()
    {
        if (runExperimentButton != null)
        {
            runExperimentButton.onClick.AddListener(RunExperiment);
        }

        if (runOnStart)
        {
            RunExperiment();
        }
    }

    public void RunExperiment()
    {
        results.Clear();

        PlayerStrategy[] strategies =
        {
            firstPlayerStrategy,
            secondPlayerStrategy,
            thirdPlayerStrategy
        };

        for (int gameNumber = 1; gameNumber <= numberOfGames; gameNumber++)
        {
            ExperimentResult result = RunSingleGame(gameNumber, strategies);
            results.Add(result);
        }

        DisplayResults();
        SaveResultsToCsv();

        Debug.Log($"Eksperyment zakoñczony. Liczba partii: {results.Count}");
        Debug.Log($"Plik CSV zapisano w: {GetCsvPath()}");
    }

    private ExperimentResult RunSingleGame(
        int gameNumber,
        PlayerStrategy[] strategies)
    {
        Deck deck = new Deck();
        deck.Shuffle();

        List<Player> players = new List<Player>
        {
            new Player("Gracz 1", NormalizeStrategy(strategies[0])),
            new Player("Gracz 2", NormalizeStrategy(strategies[1])),
            new Player("Gracz 3", NormalizeStrategy(strategies[2]))
        };

        for (int round = 0; round < 5; round++)
        {
            foreach (Player player in players)
            {
                player.AddCard(deck.DrawCard());
            }
        }

        Card topCard = deck.DrawCard();

        int currentPlayerIndex = 0;
        int playDirection = 1;
        int numberCardsToDraw = 0;
        int turnsToSkip = 0;
        int turns = 0;

        CardRank? requestedRank = null;
        CardSuit? requestedSuit = null;

        while (turns < maximumTurns)
        {
            Player currentPlayer = players[currentPlayerIndex];
            List<Card> legalCards = GetLegalCards(
                currentPlayer,
                topCard,
                numberCardsToDraw,
                turnsToSkip,
                requestedRank,
                requestedSuit);

            Card cardToPlay = BotStrategy.ChooseCard(
                currentPlayer.Strategy,
                legalCards);

            if (cardToPlay != null)
            {
                currentPlayer.RemoveCard(cardToPlay);
                topCard = cardToPlay;

                if (cardToPlay.Rank != CardRank.Jack)
                {
                    requestedRank = null;
                }

                if (cardToPlay.Rank != CardRank.Ace)
                {
                    requestedSuit = null;
                }

                ApplySpecialCardEffect(
                    cardToPlay,
                    ref numberCardsToDraw,
                    ref turnsToSkip,
                    ref playDirection,
                    ref requestedRank,
                    ref requestedSuit,
                    ref topCard);

                if (currentPlayer.Hand.Count == 0)
                {
                    return new ExperimentResult(
                        gameNumber,
                        strategies,
                        currentPlayer,
                        turns + 1,
                        "Completed");
                }
            }
            else
            {
                int drawCount = numberCardsToDraw > 0
                    ? numberCardsToDraw
                    : 1;

                int cardsDrawn = 0;

                for (int i = 0; i < drawCount; i++)
                {
                    Card drawnCard = deck.DrawCard();

                    if (drawnCard == null)
                    {
                        break;
                    }

                    currentPlayer.AddCard(drawnCard);
                    cardsDrawn++;
                }

                numberCardsToDraw = 0;
                requestedRank = null;
                requestedSuit = null;

                if (cardsDrawn == 0)
                {
                    return new ExperimentResult(
                        gameNumber,
                        strategies,
                        null,
                        turns + 1,
                        "Draw");
                }
            }

            turns++;

            currentPlayerIndex += playDirection;

            if (currentPlayerIndex >= players.Count)
            {
                currentPlayerIndex = 0;
            }
            else if (currentPlayerIndex < 0)
            {
                currentPlayerIndex = players.Count - 1;
            }

            while (turnsToSkip > 0 && numberCardsToDraw == 0)
            {
                turnsToSkip--;
                currentPlayerIndex += playDirection;

                if (currentPlayerIndex >= players.Count)
                {
                    currentPlayerIndex = 0;
                }
                else if (currentPlayerIndex < 0)
                {
                    currentPlayerIndex = players.Count - 1;
                }
            }
        }

        return new ExperimentResult(
            gameNumber,
            strategies,
            null,
            turns,
            "MaximumTurns");
    }

    private List<Card> GetLegalCards(
        Player player,
        Card topCard,
        int numberCardsToDraw,
        int turnsToSkip,
        CardRank? requestedRank,
        CardSuit? requestedSuit)
    {
        List<Card> legalCards = new List<Card>();

        foreach (Card card in player.Hand)
        {
            if (IsMoveLegal(
                card,
                topCard,
                numberCardsToDraw,
                turnsToSkip,
                requestedRank,
                requestedSuit))
            {
                legalCards.Add(card);
            }
        }

        return legalCards;
    }

    private bool IsMoveLegal(
        Card card,
        Card topCard,
        int numberCardsToDraw,
        int turnsToSkip,
        CardRank? requestedRank,
        CardSuit? requestedSuit)
    {
        if (numberCardsToDraw > 0)
        {
            if (card.Rank == topCard.Rank)
            {
                return true;
            }

            if (card.Suit == topCard.Suit)
            {
                return card.Rank == CardRank.Two ||
                       card.Rank == CardRank.Three ||
                       (card.Rank == CardRank.King &&
                        (card.Suit == CardSuit.Hearts ||
                         card.Suit == CardSuit.Spades));
            }

            return false;
        }

        if (turnsToSkip > 0)
        {
            return card.Rank == CardRank.Four;
        }

        if (requestedRank.HasValue)
        {
            return card.Rank == requestedRank.Value ||
                   card.Rank == CardRank.Jack ||
                   card.Rank == CardRank.Queen;
        }

        if (requestedSuit.HasValue)
        {
            return card.Suit == requestedSuit.Value ||
                   card.Rank == CardRank.Ace ||
                   card.Rank == CardRank.Queen;
        }

        if (card.Rank == CardRank.Queen ||
            topCard.Rank == CardRank.Queen)
        {
            return true;
        }

        return card.Suit == topCard.Suit ||
               card.Rank == topCard.Rank;
    }

    private void ApplySpecialCardEffect(
        Card card,
        ref int numberCardsToDraw,
        ref int turnsToSkip,
        ref int playDirection,
        ref CardRank? requestedRank,
        ref CardSuit? requestedSuit,
        ref Card topCard)
    {
        switch (card.Rank)
        {
            case CardRank.Two:
                numberCardsToDraw += 2;
                break;

            case CardRank.Three:
                numberCardsToDraw += 3;
                break;

            case CardRank.Four:
                turnsToSkip++;
                break;

            case CardRank.Jack:
                CardRank[] possibleRanks =
                {
                    CardRank.Five,
                    CardRank.Six,
                    CardRank.Seven,
                    CardRank.Eight,
                    CardRank.Nine,
                    CardRank.Ten
                };

                requestedRank =
                    possibleRanks[UnityEngine.Random.Range(
                        0,
                        possibleRanks.Length)];
                break;

            case CardRank.King:
                if (card.Suit == CardSuit.Hearts)
                {
                    numberCardsToDraw += 5;
                }
                else if (card.Suit == CardSuit.Spades)
                {
                    numberCardsToDraw += 5;
                    playDirection *= -1;
                }

                break;

            case CardRank.Ace:
                requestedSuit = (CardSuit)UnityEngine.Random.Range(0, 4);
                topCard = new Card(requestedSuit.Value, CardRank.Ace);
                break;
        }
    }

    private PlayerStrategy NormalizeStrategy(PlayerStrategy strategy)
    {
        return strategy == PlayerStrategy.Manual
            ? PlayerStrategy.Random
            : strategy;
    }

    private void DisplayResults()
    {
        if (resultsText == null)
        {
            return;
        }

        StringBuilder builder = new StringBuilder();

        builder.AppendLine(
            "Nr\tGracz 1\tGracz 2\tGracz 3\tZwyciêzca\tStrategia\tTury\tStatus");

        foreach (ExperimentResult result in results)
        {
            builder.AppendLine(
                $"{result.GameNumber}\t" +
                $"{result.Strategies[0]}\t" +
                $"{result.Strategies[1]}\t" +
                $"{result.Strategies[2]}\t" +
                $"{result.WinnerName}\t" +
                $"{result.WinnerStrategy}\t" +
                $"{result.Turns}\t" +
                $"{result.Status}");
        }

        resultsText.text = builder.ToString();
    }

    private void SaveResultsToCsv()
    {
        StringBuilder builder = new StringBuilder();

        builder.AppendLine(
            "GameNumber,Player1Strategy,Player2Strategy," +
            "Player3Strategy,Winner,WinnerStrategy,Turns,Status");

        foreach (ExperimentResult result in results)
        {
            builder.AppendLine(
                $"{result.GameNumber}," +
                $"{result.Strategies[0]}," +
                $"{result.Strategies[1]}," +
                $"{result.Strategies[2]}," +
                $"{EscapeCsvValue(result.WinnerName)}," +
                $"{result.WinnerStrategy}," +
                $"{result.Turns}," +
                $"{result.Status}");
        }

        int[] wins = new int[3];
        int unresolvedGames = 0;

        foreach (ExperimentResult result in results)
        {
            if (string.IsNullOrEmpty(result.WinnerName))
            {
                unresolvedGames++;
                continue;
            }

            for (int playerIndex = 0; playerIndex < 3; playerIndex++)
            {
                string playerName = "Gracz " + (playerIndex + 1);

                if (result.WinnerName == playerName)
                {
                    wins[playerIndex]++;
                    break;
                }
            }
        }

        PlayerStrategy[] strategies =
        {
            firstPlayerStrategy,
            secondPlayerStrategy,
            thirdPlayerStrategy
        };

        builder.AppendLine();
        builder.AppendLine("PODSUMOWANIE");
        builder.AppendLine("Gracz,Strategia,Liczba zwyciêstw");

        for (int playerIndex = 0; playerIndex < 3; playerIndex++)
        {
            builder.AppendLine(
                $"Gracz {playerIndex + 1}," +
                $"{strategies[playerIndex]}," +
                $"{wins[playerIndex]}");
        }

        builder.AppendLine();
        builder.AppendLine("Liczba partii nierozstrzygniêtych");
        builder.AppendLine(unresolvedGames.ToString());

        File.WriteAllText(
            GetCsvPath(),
            builder.ToString(),
            Encoding.UTF8);
    }

    private string GetCsvPath()
    {
        return Path.Combine(
            Application.persistentDataPath,
            "experiment_results.csv");
    }

    private string EscapeCsvValue(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (value.Contains(",") || value.Contains("\""))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        return value;
    }

    private class ExperimentResult
    {
        public int GameNumber { get; private set; }
        public PlayerStrategy[] Strategies { get; private set; }
        public string WinnerName { get; private set; }
        public string WinnerStrategy { get; private set; }
        public int Turns { get; private set; }
        public string Status { get; private set; }

        public ExperimentResult(
            int gameNumber,
            PlayerStrategy[] strategies,
            Player winner,
            int turns,
            string status)
        {
            GameNumber = gameNumber;
            Strategies = strategies;
            WinnerName = winner == null ? string.Empty : winner.Name;
            WinnerStrategy = winner == null
                ? string.Empty
                : winner.Strategy.ToString();
            Turns = turns;
            Status = status;
        }
    }
}