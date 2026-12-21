using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class HandsManager : MonoBehaviour
{
    GameManager _gm;

    // Card in hand //
    [SerializeField] Dictionary<CardType, GameObject> cardPrefabs;
    
    [SerializeField] Transform deck;
    [SerializeField] Transform hand; //จุดกึ่งกลางของ hand

    // Card Selecting //
    public List<CardCardGame_Base> cardsInHand { get; private set; }
    List<CardCardGame_Ingredient> currentSelectingIngredient;
    CardCardGame_KitchenWare currentSeletingKitchenWare;

    public CardCardGame_Base holdingCard { get; private set; }
    public CardCardGame_Base hoveringCard { get; private set; }

    public void Init(GameManager gm)
    {
        gm.OnGameStateChange.AddListener(OnGameStateChange);

        _gm = gm;
        cardsInHand = new();
        currentSelectingIngredient = new();
    }
    void Update()
    {
        _gm.HandsVisualManager.UpdateHandVisuals(cardsInHand);

        if (_gm.currentGameState == GameManager.GameState.CardHolding)
            _gm.HandsVisualManager.CardDrag(holdingCard);

        else if (_gm.currentGameState == GameManager.GameState.NormalMode)
            _gm.HandsVisualManager.CardHovering(hoveringCard);
    }


    #region GameState Event
    void OnGameStateChange(GameManager.GameState currentGameState)
    {
        switch (currentGameState)
        {
            case GameManager.GameState.NormalMode:
                SetNormal();
                break;

            case GameManager.GameState.SelectingHand:
                SetHandSelect();
                break;

            default:
                SetOther();
                break;
        }
    }
    private void SetNormal()
    {
        foreach (var card in cardsInHand)
        {
            card.OnClickEvent?.RemoveAllListeners();
            card.OnClickEvent.AddListener(CardSelect);

            card.OnHoverEvent.AddListener(SetHovering);
            card.OnUnHoverEvent.AddListener(SetUnHovering);
        }
    }
    private void SetHandSelect()
    {
        foreach (var card in cardsInHand)
        {
            card.OnClickEvent?.RemoveAllListeners();
            card.OnClickEvent.AddListener(SelectCardForEffect);
        }
    }
    private void SetOther()
    {
        foreach (var card in cardsInHand)
        {
            card.OnClickEvent?.RemoveAllListeners();

        }
    }
    #endregion
    #region Hand Public Method
    public void AddedCard(CardSnapShot card)
    {
        // อย่าลืมเปลี่ยนไปใช้ Pool 
        //GameObject card_ = Instantiate(cardPrefabs[card.cardType], hand.transform.position, quaternion.identity, hand.transform);
        var card_ = _gm.ObjectPooling.Spawn(cardPrefabs[card.baseCard.cardType].gameObject, deck.transform.position, Quaternion.identity, hand);
        //card_.gameObject.transform.localScale = Vector3.zero;

        var cardComponent = card_.GetComponent<CardCardGame_Base>();

        cardComponent.Init(card);
        cardComponent.OnClickEvent.AddListener(CardSelect);
        cardsInHand.Add(cardComponent);
    }
    public void DiscardHand()
    {
        List<CardCardGame_Base> discardedList = new();
        UnSelectAllCard();

        foreach (var card in cardsInHand)
        {
            //กรณีไม่อยากให้ทิ้งให้สร้างเงื่อนไขเช็คที่นี่

            discardedList.Add(card);
        }

        foreach (var card in discardedList)
        {
            Discard(card, true);
        }
    }
    public void Discard(CardCardGame_Base card, bool IsSendToTrash = false)
    {
        
        cardsInHand.Remove(card);
        card.RemoveAllListerner();

        if (IsSendToTrash)
        {
            _gm.HandsVisualManager.PlayDisCardAnim();
            _gm.TrashBinManager.Receive(card.snapShotData);
            
            //เรียก effect return ลอยเข้าถังขยะตรงนี้
            _gm.ObjectPooling.Return(card.gameObject);
        }
        else
        {
            _gm.ObjectPooling.Return(card.gameObject);
        }
    }

    #endregion
    #region BaseCardEvent
    public void CardSelect(CardCardGame_Base card)
    {
        if (card is CardCardGame_Ingredient ingredientCard)
        {
            SelectIngredient(ingredientCard);
        }

        if (card is CardCardGame_KitchenWare kitchenWareCard)
        {
            SelectKitchenWare(kitchenWareCard);
        }
    }
    public void UnSelectAllCard()
    {
        while (currentSelectingIngredient.Count > 0)
        {
            UnSelectIngredient(currentSelectingIngredient[0]);
        }

        UnselectKitchenWare();
    }

    public void SetHovering(CardCardGame_Base card)
    {
        hoveringCard = card;
    }
    public void SetUnHovering(CardCardGame_Base card)
    {
        hoveringCard = null;
    }

    #endregion
    #region IngredientCardEvent
    public void SelectIngredient(CardCardGame_Ingredient ingredient)
    {
        if (currentSeletingKitchenWare != null) UnselectKitchenWare();

        if (currentSelectingIngredient.Contains(ingredient))
        {
            UnSelectIngredient(ingredient);
            return;
        }

        GameManager.Instance.SceneManager.EnableAllAddButtons();
        currentSelectingIngredient.Add(ingredient);
        ingredient.OnSelect();
    }
    public void UnSelectIngredient(CardCardGame_Ingredient ingredient)
    {
        currentSelectingIngredient.Remove(ingredient);
        ingredient.OnDeSelect();

        if (currentSelectingIngredient.Count <= 0)
        {
            GameManager.Instance.SceneManager.DisableAllAddButtons();
        }
    }
    public void AddSelectedIngredientToStove(Stove targetStove)
    {
        var unSelectedList = new List<CardCardGame_Ingredient>();

        foreach (var ingredient in currentSelectingIngredient)
        {
            if (targetStove.AddIngredient(ingredient))
            {
                unSelectedList.Add(ingredient);
            }
        }

        foreach (var ingredient in unSelectedList)
        {
            UnSelectIngredient(ingredient);
            Discard(ingredient);
        }
    }
    #endregion
    #region KitchenWareCardEvent
    public void SelectKitchenWare(CardCardGame_KitchenWare kitchenWare)
    {
        if (currentSeletingKitchenWare == kitchenWare)
        {
            UnselectKitchenWare();
            return;
        }

        UnSelectAllCard();
        currentSeletingKitchenWare = kitchenWare;
        kitchenWare.OnSelect();

        GameManager.Instance.SceneManager.EnableAllPlaceButton();
    }

    public void UnselectKitchenWare()
    {
        if (currentSeletingKitchenWare == null) return;

        currentSeletingKitchenWare.OnDeSelect();
        currentSeletingKitchenWare = null;

        GameManager.Instance.SceneManager.DisableAllPlaceButton();
    }

    public void PlaceKitchenWareOnStove(Stove targetStove)
    {
        targetStove.PlaceKitchenWare(currentSeletingKitchenWare);
        GameManager.Instance.SceneManager.DisableAllPlaceButton();
        Discard(currentSeletingKitchenWare);

    }

    #endregion
    
    #region CardSelectionStateEvent
    void SelectCardForEffect(CardCardGame_Base card)
    {
        bool isApply = _gm.CardEffectManager.ApplyCardDataToEffect(card);

        if (isApply)
        {
            card.OnSelect();
        }
        else
        {
            card.OnDeSelect();
        }
    }
    #endregion
    #region CardHolding
    public void Holding(CardCardGame_Base card)
    {
        if (holdingCard != null) return;

        UnSelectAllCard();

        holdingCard = card;
        GameManager.Instance.SwitchGameState(GameManager.GameState.CardHolding);
        holdingCard.GetComponent<SortingGroup>().sortingOrder = 100;
        holdingCard.ApplySortingLayerToCanvas(100);

        //cardsInHand.Remove(card); //เอาออกจาก List เพื่อกันไม่ให้ถูกเรียงโดยอัตโนมัติ
    }

    public void Drop(CardCardGame_Base card)
    {
        holdingCard = null;

        if (GameManager.Instance.currentGameState == GameManager.GameState.CardHolding)
            GameManager.Instance.SwitchGameState(GameManager.GameState.NormalMode);
    }
    #endregion
}

