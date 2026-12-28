using TMPro;
using System.Collections.Generic;
using UnityEngine;

public class Shop_CardSlot : MonoBehaviour
{
    Shop_CardShop _shop;
    //public CardCardGame_Base CardInShop;


   [SerializeField] TMP_Text priceT;
   
    public void Init(Shop_CardShop shop)
    {
        _shop = shop;
    }

    public void Buy(CardCardGame_Base card)
    {
        if(!GameManager.Instance.ResourceManager.PayGold(card.snapShotData.baseCard.cardPirce))
        {
            return;
        }

        _shop.RemoveCard(card);
        SetSold();
        GameManager.Instance.DeckManager.AddCardToDeckList(card.snapShotData.baseCard);
        GameManager.Instance.UiManager.UpdateGoldAmout();
    }

    public void SetPriceTag(int price)
    {
        priceT.text = $"{price} gold";
    }

    public void SetSold()
    {
        priceT.text = "Sold!";
    }
}
