
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public Deck deck;
    public List<Player> players;
    [SerializeField] private CardView cardPrefab;
    [SerializeField] private CardImages cardImages;
    [SerializeField] private Transform[] handPanel;
    [SerializeField] private Transform discardPilePanel;
    [SerializeField] private Button drawCardButton;

    [SerializeField] private PlayerStrategy firstPlayerStrategy = PlayerStrategy.Random;
    [SerializeField] private PlayerStrategy secondPlayerStrategy = PlayerStrategy.Offensive;
    [SerializeField] private PlayerStrategy thirdPlayerStrategy = PlayerStrategy.Passive;
    [SerializeField] private float botTurnDelay = 0.5f;

    public int currentPlayerIndex = 0;
    public int playDirection = 1;
    public Card topCard;
    public int numberCardsToDraw = 0;
    private int turnToSkip = 0;
    public CardRank? requestedRank = null;
    public CardSuit? requestedSuit = null;

    private bool gameOver = false;
    private float nextBotTurnTime = 0f;

    void Start()
    {
        StartGame();
    }

    void Update()
    {
        if (gameOver || Time.time < nextBotTurnTime)
        {
            return;
        }

        Player player = players[currentPlayerIndex];
        if (player.Strategy == PlayerStrategy.Manual)
        {
            return;
        }

        List<Card> legalCards = new List<Card>();
        foreach (Card card in player.Hand)
        {
            if (IsMoveLegal(card))
            {
                legalCards.Add(card);
            }
        }

        Card cardToPlay = BotStrategy.ChooseCard(player.Strategy, legalCards);
        if (cardToPlay != null)
        {
            TryPlayCard(player, cardToPlay);
        }
        else
        {
            DrawCard(player);
        }
    }

    void StartGame()
    {
        deck = new Deck();
        deck.Shuffle();

        players = new List<Player>();
        PlayerStrategy[] strategies = { firstPlayerStrategy, secondPlayerStrategy, thirdPlayerStrategy };

        for (int i = 0; i < strategies.Length; i++)
        {
            players.Add(new Player("Gracz " + (i + 1), strategies[i]));
        }

        // Rozdajemy po 5 kart kazdemu graczowi
        for (int round = 0; round < 5; round++)
        {
            foreach (Player player in players)
            {
                player.AddCard(deck.DrawCard());
            }
        }

        topCard = deck.DrawCard();
        nextBotTurnTime = Time.time + botTurnDelay;
        Player firstPlayer = players[currentPlayerIndex];
        Debug.Log($"Start gry. Tura gracza: {firstPlayer.Name} ({firstPlayer.Strategy})");
        UpdateUI();
    }

    public void NextPlayer()
    {
        currentPlayerIndex += playDirection;
        WrapPlayerIndex();

        while (turnToSkip > 0 && numberCardsToDraw == 0)
        {
            turnToSkip--;
            currentPlayerIndex += playDirection;
            WrapPlayerIndex();
        }
        nextBotTurnTime = Time.time + botTurnDelay;
        Player nextPlayer = players[currentPlayerIndex];
        Debug.Log($"Tura gracza: {nextPlayer.Name} ({nextPlayer.Strategy})");
    }

    private void WrapPlayerIndex()
    {
        if (currentPlayerIndex >= players.Count)
        {
            currentPlayerIndex = 0;
        }
        else if (currentPlayerIndex < 0)
        {
            currentPlayerIndex = players.Count - 1;
        }
    }

    public bool IsMoveLegal(Card cardToPlay)
    {
        // Dobieranie
        if (numberCardsToDraw > 0)
        {
            if (cardToPlay.Rank == topCard.Rank)
            {
                return true;
            }

            if (cardToPlay.Suit == topCard.Suit)
            {
                if (cardToPlay.Rank == CardRank.Two || cardToPlay.Rank == CardRank.Three)
                {
                    return true;
                }
                if (cardToPlay.Rank == CardRank.King && (cardToPlay.Suit == CardSuit.Hearts || cardToPlay.Suit == CardSuit.Spades))
                {
                    return true;
                }
                return false;
            }
            return false;
        }

        // Pominiecie tury
        if (turnToSkip > 0)
        {
            return cardToPlay.Rank == CardRank.Four;
        }

        // Żądanie Jack'a
        if (requestedRank.HasValue)
        {
            return cardToPlay.Rank == requestedRank.Value || cardToPlay.Rank == CardRank.Jack || cardToPlay.Rank == CardRank.Queen;
        }

        // Żądanie Ace
        if (requestedSuit.HasValue)
        {
            return cardToPlay.Suit == requestedSuit.Value || cardToPlay.Rank == CardRank.Ace || cardToPlay.Rank == CardRank.Queen;
        }

        // Queen
        if (cardToPlay.Rank == CardRank.Queen || topCard.Rank == CardRank.Queen)
        {
            return true;
        }

        // Podstawowe zasady
        if (cardToPlay.Suit == topCard.Suit || cardToPlay.Rank == topCard.Rank)
        {
            return true;
        } 

        return false;
    }

    public void TryPlayCard(Player player, Card card)
    {
        if (gameOver || players[currentPlayerIndex] != player)
        {
            Debug.Log("Tura złego gracza");
            return;
        }

        if (player.Hand.Contains(card) && IsMoveLegal(card))
        {
            player.RemoveCard(card);
            topCard = card;
            Debug.Log($"{player.Name} zagrał {card}");

            if (card.Rank != CardRank.Jack)
            {
                requestedRank = null;
            }
           
            if (card.Rank != CardRank.Ace)
            {
                requestedSuit = null;
            }

            ApplySpecialCardEffect(card);
            if (player.Hand.Count == 0)
            {
                gameOver = true;
                Debug.Log($"Wygrywa {player.Name} ({player.Strategy}).");
            }
            else
            {
                NextPlayer();
            }

            UpdateUI();
        }
        else
        {
            Debug.Log("Nielegalny ruch");
        }
    }

    public void DrawCard(Player player)
    {
        if (gameOver || players[currentPlayerIndex] != player)
        {
            return;
        }

        int drawCount = numberCardsToDraw > 0 ? numberCardsToDraw : 1;
        int cardsDrawn = 0;

        for (int i = 0; i < drawCount; i++)
        {
            Card drawnCard = deck.DrawCard();
            if (drawnCard == null)
            {
                break;
            }

            player.AddCard(drawnCard);
            cardsDrawn++;
        }

        Debug.Log($"{player.Name} dobrał {cardsDrawn} kart");
        numberCardsToDraw = 0;
        requestedSuit = null;
        requestedRank = null;

        if (cardsDrawn == 0 && turnToSkip == 0 && !CanAnyPlayerPlay())
        {
            gameOver = true;
            Debug.Log("Partia nierozstrzygnięta. Talia jest pusta i żaden gracz nie może zagrać karty.");
        }
        else
        {
            NextPlayer();
        }

        UpdateUI();
    }

    private bool CanAnyPlayerPlay()
    {
        foreach (Player player in players)
        {
            foreach (Card card in player.Hand)
            {
                if (IsMoveLegal(card))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void ApplySpecialCardEffect(Card card)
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
                turnToSkip += 1;
                break;

            case CardRank.Jack:
                CardRank[] possibleRanks = { CardRank.Five, CardRank.Six, CardRank.Seven, CardRank.Eight, CardRank.Nine, CardRank.Ten, };
                requestedRank = possibleRanks[Random.Range(0, possibleRanks.Length)];
                Debug.Log($"Został zagrany Jack. Żądana karta: {requestedRank.Value}");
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
                requestedSuit = (CardSuit)Random.Range(0, 4);
                topCard = new Card(requestedSuit.Value, CardRank.Ace);
                break;
        }
    }

    private void UpdateUI()
    {
        bool manualTurn = !gameOver && players[currentPlayerIndex].Strategy == PlayerStrategy.Manual;
        if (drawCardButton != null)
        {
            drawCardButton.interactable = manualTurn;
        }

        foreach (Transform child in discardPilePanel)
        {
            Destroy(child.gameObject);
        }

        if (topCard != null)
        {
            CardView topView = Instantiate(cardPrefab, discardPilePanel);
            topView.Setup(topCard, cardImages);
            Button topBtn = topView.GetComponent<Button>();
            if (topBtn != null)
            {
                topBtn.interactable = false;
            }
        }

        for (int i = 0; i < handPanel.Length; i++)
        {
            foreach (Transform child in handPanel[i])
            {
                Destroy(child.gameObject);
            }

            if (i < players.Count)
            {
                foreach (Card card in players[i].Hand)
                {
                    CardView view = Instantiate(cardPrefab, handPanel[i]);
                    view.Setup(card, cardImages);
                    Button btn = view.GetComponent<Button>();
                    if (btn != null)
                    {
                        btn.interactable = manualTurn && i == currentPlayerIndex;
                        Player owner = players[i];
                        Card cardToPlay = card;

                        btn.onClick.AddListener(() => TryPlayCard(owner, cardToPlay));
                    }
                }
            }
        }
    }

    public void OnDrawCardButtonClicked()
    {
        Player player = players[currentPlayerIndex];
        if (player.Strategy == PlayerStrategy.Manual)
        {
            DrawCard(player);
        }
    }
}
