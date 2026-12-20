using System.Collections.Generic;
using NUnit.Framework;
using Unity.Burst.Intrinsics;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class HandsManager : MonoBehaviour
{
    GameManager _gm;

    // Card in hand //
    [SerializeField] Dictionary<CardType, GameObject> cardPrefabs;
    public List<CardCardGame_Base> cardsInHand { get; private set; }
    [SerializeField] Transform hand; //จุดกึ่งกลางของ hand

    [Header("Hands Customizer")]
    [SerializeField] float horizontalSpacing;
    [SerializeField] float verticalSpacing;
    [SerializeField] float fanSpread;
    [SerializeField] float speed;

    // Card Selecting //
    [SerializeField] List<CardCardGame_Ingredient> currentSelectingIngredient;
    [SerializeField] CardCardGame_KitchenWare currentSeletingKitchenWare;
    public CardCardGame_Base holdingCard { get; private set; }

    [Header("Hovering")]
    [SerializeField] float hoveringYPos;
    [SerializeField] Vector3 baseCardScale;
    [SerializeField] float zoomSizeMultiplier;
    [SerializeField] float extraSpacingReduction;

    [field: SerializeField] public CardCardGame_Base hoveringCard { get; private set; }

    public void Init(GameManager gm)
    {
        gm.OnGameStateChange.AddListener(OnGameStateChange);

        _gm = gm;
        cardsInHand = new();
        currentSelectingIngredient = new();

        UpdateHandVisuals();
    }
    void Update()
    {
        UpdateHandVisuals();

        if (_gm.currentGameState == GameManager.GameState.CardHolding)
            CardDrag();

        else if (_gm.currentGameState == GameManager.GameState.NormalMode)
            CardHovering();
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
    #region Hand Virtual Update
    public void UpdateHandVisuals()
    {
        int cardCount = cardsInHand.Count;

        if (cardCount == 0) return;

        if (cardCount == 1)
        {
            cardsInHand[0].transform.position = hand.position;
            cardsInHand[0].transform.rotation = Quaternion.Euler(Vector3.zero);
            return;
        }

        for (int i = 0; i < cardCount; i++)
        {
            Vector3 worldPos = CalculateCardPosition(cardCount, i);
            Quaternion worldRotation = CalculateCardRotation(cardCount, i);
            ApplyPositionAndRotationToCard(i, worldPos, worldRotation);
            ApplyScaleToCard(i);

        }
    }


    private void ApplyPositionAndRotationToCard(int i, Vector3 worldPos, quaternion worldRotation)
    {
        if (cardsInHand[i] == holdingCard) return;

        Vector2 targetPosition = new Vector3(worldPos.x, worldPos.y, -i * 0.01f);
        cardsInHand[i].transform.position = Vector2.Lerp(
        cardsInHand[i].transform.position,
        targetPosition,
        speed * Time.deltaTime);


        if (cardsInHand[i] != hoveringCard)
        {
            cardsInHand[i].transform.rotation = Quaternion.Lerp(
            cardsInHand[i].transform.rotation,
            worldRotation,
            speed * Time.deltaTime);
        }

        cardsInHand[i].GetComponent<SortingGroup>().sortingOrder = i + 1;
        cardsInHand[i].ApplySortingLayerToCanvas(i + 1);
    }

    private void ApplyScaleToCard(int i)
    {
        if (cardsInHand[i] == hoveringCard) return;
        cardsInHand[i].transform.localScale = Vector3.Lerp(
        cardsInHand[i].transform.localScale,
        baseCardScale,
        speed * Time.deltaTime);

    }

    private Vector3 CalculateCardPosition(int cardCount, int i)
    {

        // Vertical offset based on normalized curve
        float normalizedPosition = (2f * i / (cardCount - 1) - 1f);   // -1 to 1
        float verticalOffset = verticalSpacing * (1 - normalizedPosition * normalizedPosition);

        // Horizontal offset (X axis in world)
        float horizontalOffset = horizontalSpacing * (i - (cardCount - 1) / 2f);

        if (hoveringCard != null && cardsInHand[i] != hoveringCard)
        {
            int expandedCardIndex = cardsInHand.IndexOf(hoveringCard);

            int distance = Mathf.Abs(i - expandedCardIndex);
            float extraSpacing = extraSpacingReduction * (cardCount - distance);

            horizontalOffset =
                horizontalSpacing * (i - (cardCount - 1) / 2f)
                + (i < expandedCardIndex ? -extraSpacing : extraSpacing);
        }

        // Final world position (relative to hand center)
        Vector3 worldPos = hand.position
                         + hand.right * horizontalOffset
                         + hand.up * verticalOffset;
        return worldPos;
    }

    private Quaternion CalculateCardRotation(int cardCount, int i)
    {
        // Card rotation angle (fan)
        float rotationAngle = fanSpread * (i - (cardCount - 1) / 2f);
        Quaternion worldRotation = Quaternion.Euler(0f, 0f, rotationAngle);
        return worldRotation;
    }
    #endregion
    #region Hand Public Method
    public void AddedCard(CardSnapShot card)
    {
        // อย่าลืมเปลี่ยนไปใช้ Pool 
        //GameObject card_ = Instantiate(cardPrefabs[card.cardType], hand.transform.position, quaternion.identity, hand.transform);
        var card_ = _gm.ObjectPooling.Spawn(cardPrefabs[card.baseCard.cardType].gameObject, hand.transform.position, Quaternion.identity, hand);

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

        if (IsSendToTrash)
        {
            _gm.HandsVisualManager.PlayDisCardAnim();
            _gm.TrashBinManager.Receive(card.snapShotData);
        }

        _gm.ObjectPooling.Return(card.gameObject);
    }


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

    public void CardDrag()
    {
        if (holdingCard != null)
        {
            var mousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            holdingCard.gameObject.transform.position = new Vector3(mousePos.x, mousePos.y, 0);

            holdingCard.transform.rotation = Quaternion.Lerp(
            holdingCard.transform.rotation,
            Quaternion.identity,
            speed * 2 * Time.deltaTime);

            Vector3 targetSize = new Vector3(baseCardScale.x * zoomSizeMultiplier,
            baseCardScale.y * zoomSizeMultiplier,
            baseCardScale.z);

            holdingCard.gameObject.transform.localScale = Vector3.Lerp
            (holdingCard.gameObject.transform.localScale
            , targetSize
            , speed * 3 * Time.deltaTime);
        }
        else
        {
            //Prevent Bug 
            if (GameManager.Instance.currentGameState == GameManager.GameState.CardHolding)
                GameManager.Instance.SwitchGameState(GameManager.GameState.NormalMode);
        }
    }

    public void Drop(CardCardGame_Base card)
    {
        holdingCard = null;

        if (GameManager.Instance.currentGameState == GameManager.GameState.CardHolding)
            GameManager.Instance.SwitchGameState(GameManager.GameState.NormalMode);
    }
    #endregion
    #region CardHovering
    public void CardHovering()
    {
        if (hoveringCard == null) return;

        //Rotation
        hoveringCard.transform.rotation = Quaternion.Lerp(
        hoveringCard.transform.rotation,
        Quaternion.identity,
        speed * 2 * Time.deltaTime);

        //Size
        Vector3 targetSize = new Vector3(baseCardScale.x * zoomSizeMultiplier,
        baseCardScale.y * zoomSizeMultiplier,
        baseCardScale.z);

        hoveringCard.gameObject.transform.localScale = Vector3.Lerp
        (hoveringCard.gameObject.transform.localScale
        , targetSize
        , speed * 3 * Time.deltaTime);

        //Position
        Vector3 targetPos = new Vector3(hoveringCard.transform.position.x,
        hand.transform.position.y + hoveringYPos,
        hoveringCard.transform.position.z);

        hoveringCard.gameObject.transform.position = Vector3.Lerp
        (hoveringCard.gameObject.transform.position
        , targetPos
        , speed * 3 * Time.deltaTime);
    }
    #endregion
}

