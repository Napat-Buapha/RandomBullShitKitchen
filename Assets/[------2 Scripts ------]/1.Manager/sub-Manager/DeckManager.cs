using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class DeckManager : MonoBehaviour
{
    GameManager _gm;
    [field: SerializeField] public List<Card> starterDeck { get; private set; }
    [field: SerializeField] public List<CardSnapShot> deckLists { get; private set; }
    private List<CardSnapShot> _deck;

    public void Init(GameManager gm)
    {
        Reset();
        _gm = gm;
    }

    public void Reset()
    {
        deckLists = new List<CardSnapShot>();

        foreach (var card in starterDeck)
        {
            TurnCardInToSnapShot(card);
        }
    }

    private void TurnCardInToSnapShot(Card card)
    {
        CardSnapShot nCard = new CardSnapShot
        {
            snapShotID = Guid.NewGuid().ToString("N"),
            baseCard = card,
            extraEffect = new List<Effect>(),
            extraPoint = 0,
        };

        deckLists.Add(nCard);
    }

    public void TurnDeckListActiveDeck()
    {
        _deck = new List<CardSnapShot>(deckLists);
        Shuffle();
    }

    public void AddCardToDeckList(Card card)
    {
        TurnCardInToSnapShot(card);
        TurnDeckListActiveDeck();
    }

    public void AddCardToDeckList(CardSnapShot card)
    {
        deckLists.Add(card);
        TurnDeckListActiveDeck();
    }

    public void RemoveCardFromDeckList(CardSnapShot card)
    {
        if (deckLists.Contains(card))
        {
            deckLists.Remove(card);
        }
    }


    /// <summary>
    /// if onTop = true card will place on top of deck, 
    /// if onTop = false it will place under the bottom of deck
    /// </summary>
    public void Receive(CardSnapShot card, bool onTop = true)
    {
        if (onTop)
        {
            _deck.Add(card);
        }
        else
        {
            _deck.Insert(0, card);
        }
    }

    public void Replace(CardSnapShot replacedCard, CardSnapShot card)
    {
        if (!deckLists.Contains(replacedCard))
            return;

        deckLists.Remove(replacedCard);
        Receive(card);
    }

    public void Shuffle()
    {
        for (int i = _deck.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);

            (_deck[i], _deck[j]) = (_deck[j], _deck[i]);
        }
    }


    public void DrawCard(int amout)
    {
        StartCoroutine(DelayDraw(amout));

        IEnumerator DelayDraw(int amout)
        {
            for (int i = 0; i < amout; i++)
            {
                yield return new WaitForSeconds(0.1f);

                if (_deck.Count > 0)
                {
                    Draw();
                }
                else
                {
                    RecycleDeck();
                    Draw();
                }
            }
        }
    }


    private void Draw()
    {
        if (_deck.Count == 0) return;

        if (_deck.Count == 1)
        {
            _gm.HandsManager.AddedCard(_deck[0]);
            _deck.RemoveAt(0);
            return;
        }

        var card = _deck[_deck.Count - 1];
        _gm.HandsManager.AddedCard(card);
        _deck.RemoveAt(_deck.Count - 1);
    }

    public void RecycleDeck()
    {
        var tbm = _gm.TrashBinManager;

        while (tbm.discardPile.Count > 0)
        {
            Receive(tbm.Remove(tbm.discardPile[0]));
        }

        Shuffle();
    }
}

[System.Serializable]
public struct CardSnapShot
{
    public string snapShotID;
    public Card baseCard;
    public int extraPoint;
    public List<Effect> extraEffect;
}
