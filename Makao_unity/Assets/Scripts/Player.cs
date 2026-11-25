
using System.Collections.Generic;

public enum PlayerStrategy
{
    Manual,
    Random,
    Offensive,
    Passive
}

public class Player
{
    public string Name { get; private set; }
    public List<Card> Hand { get; private set; }
    public PlayerStrategy Strategy { get; private set; }

    public Player(string name, PlayerStrategy strategy = PlayerStrategy.Manual)
    {
        Name = name;
        Hand = new List<Card>();
        Strategy = strategy;
    }

    public void AddCard(Card card)
    {
        if (card != null)
        {
            Hand.Add(card);
        }
    }

    public void RemoveCard(Card card)
    {
        if (Hand.Contains(card))
        {
            Hand.Remove(card);
        }
    }
}
