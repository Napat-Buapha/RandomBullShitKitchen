using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class Stove : MonoBehaviour, IDropReceiver
{
    int totalTastePoint;

    [Header("UI Ref")]
    //Base Card Data Ref
    CardSnapShot _baseCardKitchenWareRef;
    public bool isOccupied { get; private set; } = false;
    [SerializeField] SpriteRenderer kitchenWareSpriteRenderer;
    [SerializeField] KitchenWare_Variable kitchenWareVariable;

    IngredientCharacteristics[] ingredientSlots;
    [SerializeField] Stove_IngredientUi slotUi;

    [Header("UI")]
    [SerializeField] GameObject addButton;
    [SerializeField] GameObject placeButton;
    [SerializeField] Button cookButton;
    [SerializeField] TMP_Text totalTastePointT;
    [SerializeField] Image kitchenWareIndicator;
    [SerializeField] Image ingredintIndicator;

    [Header("Bonus Stats")]
    [SerializeField] float bonusPlus;
    [SerializeField] float bonusMius;
    [SerializeField] float bonusMuliplier;
    [SerializeField] float bonusDivider;
    public void ModifyBonusStats(float amout , MathSymbol symbol)
    {
        switch(symbol)
        {
            case MathSymbol.plus:
            bonusPlus += amout;
            break;
            case MathSymbol.minus:
            bonusMius += amout;
            break;
            case MathSymbol.multiply:
            bonusMuliplier += amout;
            break;
            case MathSymbol.divide:
            bonusDivider += amout;
            break;
        }
    }



    public void Init()
    {
        ResetStove();
        UpdateTotalTastePoint();

        GameManager.Instance.OnGameStateChange.AddListener(OnGameStateChange);
    }

    private void OnDisable() 
    {
        GameManager.Instance.OnGameStateChange.RemoveListener(OnGameStateChange);
    }

    #region GameState Event
    void OnGameStateChange(GameManager.GameState currentGameState)
    {
        switch (currentGameState)
        {
            case GameManager.GameState.CardHolding:
                ManageIndicator(true);
                break;

            default:
                ManageIndicator(false);
                break;
        }
    }

    void ManageIndicator(bool activeState)
    {
        if (activeState == false)
        {
            DisableIndicator();
        }
        else
        {
            EnableIndicator(GameManager.Instance.HandsManager.holdingCard);
        }
    }

    private void EnableIndicator(CardCardGame_Base card)
    {
        if (card is CardCardGame_KitchenWare && !isOccupied)
        {
            kitchenWareIndicator.enabled = true;
            return;
        }

        if (card is CardCardGame_Ingredient && isOccupied)
        {
            if (string.IsNullOrEmpty(ingredientSlots[ingredientSlots.Length - 1].ingredientName))
                ingredintIndicator.enabled = true;
            return;
        }
    }

    private void DisableIndicator()
    {
        kitchenWareIndicator.enabled = false;
        ingredintIndicator.enabled = false;
    }
    #endregion

    public bool DropReceive(CardCardGame_Base card)
    {
        if (card is CardCardGame_Ingredient ingredientCard)
            return AddIngredient(ingredientCard);

        if (card is CardCardGame_KitchenWare kitchenWareCard)
            return PlaceKitchenWare(kitchenWareCard);

        return false;
    }

    private void ThrownInToTrashBin()
    {
        GameManager.Instance.TrashBinManager.Receive(_baseCardKitchenWareRef);
        foreach (var ingredientCard in ingredientSlots)
        {
            GameManager.Instance.TrashBinManager.Receive(ingredientCard.baseSnapShot);
        }
    }

    private void ResetStove()
    {
        _baseCardKitchenWareRef = new CardSnapShot();

        isOccupied = false;
        SetAddButtonState(false);
        SetCookButtonState(false);
        SetPlaceButtonState(false);

        kitchenWareSpriteRenderer.sprite = null;
        slotUi.DisableIngredientUI();
        ResetBonusStats();
        UpdateTotalTastePoint();
    }

    private void ResetBonusStats()
    {
        bonusPlus = 0;
        bonusMius = 0;
        bonusMuliplier = 1;
        bonusDivider = 1;
    }

    public bool PlaceKitchenWare(CardCardGame_KitchenWare kitchenWare)
    {
        if (isOccupied) return false;

        _baseCardKitchenWareRef = kitchenWare.snapShotData;
        kitchenWareVariable = kitchenWare.kitchenWareVariable;
        ingredientSlots = new IngredientCharacteristics[kitchenWareVariable.ingredientSlot];
        kitchenWareSpriteRenderer.sprite = kitchenWareVariable.kitchenWareActiveSprite;

        kitchenWare.ExecuteEffects(this);
        slotUi.EnableIngredientUI(kitchenWare);
        isOccupied = true;
        return true;
    }

    public void UpdateTotalTastePoint()
    {
        totalTastePoint = 0;

        if(!isOccupied)
        {
            totalTastePointT.text = totalTastePoint.ToString();
            return;
        }

        foreach (var ingredient in ingredientSlots)
        {
            totalTastePoint += (int)ingredient.ingredientVariable.tastePoint;
        }

        totalTastePoint *= (int)(bonusMuliplier / bonusDivider);
        totalTastePoint += (int)(bonusPlus - bonusMius);

        totalTastePointT.text = totalTastePoint.ToString();
    }


    /// <summary>
    /// Return false mean KitchenWare is full 
    /// </summary>
    public bool AddIngredient(CardCardGame_Ingredient ingredient)
    {
        if (!isOccupied) return false;

        if (!GameManager.Instance.ResourceManager.PayTimePoint(ingredient.ingredientVariable.cardCost))
        {
            Debug.Log("Not Enough Time Point");
            return false;
        }


        for (int i = 0; i < ingredientSlots.Length; i++)
        {
            if (string.IsNullOrEmpty(ingredientSlots[i].ingredientName))
            {
                ingredient.ExecuteEffects();

                ingredientSlots[i] = new IngredientCharacteristics
                (
                    ingredient.snapShotData,
                    ingredient.cardData.cardName,
                    ingredient.ingredientVariable,
                    ingredient.cardData.cardImage
                );

                CheckIsFull();
                slotUi.UpdateSlots(ingredientSlots);
                UpdateTotalTastePoint();

                return true;
            }

        }

        return false;
    }

    private void CheckIsFull()
    {
        if (!string.IsNullOrEmpty(ingredientSlots[ingredientSlots.Length - 1].ingredientName))
        {
            SetCookButtonState(true);
        }
    }

    #region Button Event

    // Place KitchenWare
    public void SetPlaceButtonState(bool activeState)
    {
        placeButton.SetActive(activeState);
    }

    public void PlaceKitchenWareButton()
    {
        GameManager.Instance.HandsManager.PlaceKitchenWareOnStove(this);
    }

    // Add ingredients
    public void SetAddButtonState(bool activeState)
    {
        addButton.SetActive(activeState);
    }

    public void AddIngredientButton()
    {
        GameManager.Instance.HandsManager.AddSelectedIngredientToStove(this);
    }

    // Cooking
    public void SetCookButtonState(bool activeState)
    {
        cookButton.interactable = activeState;
    }

    public void CookButton()
    {
        GameManager.Instance.CookingManager.Cook(kitchenWareVariable.recipeList, ingredientSlots.ToList(), totalTastePoint);
        Debug.Log("Cook Complete");
        ThrownInToTrashBin();
        ResetStove();
    }


    #endregion
}

[System.Serializable]
public struct IngredientCharacteristics
{
    public CardSnapShot baseSnapShot;
    public string ingredientName;
    public Ingredient_Variable ingredientVariable;
    public Sprite ingredientSprite;

    public IngredientCharacteristics(CardSnapShot baseSnapShot, string ingredientName, Ingredient_Variable ingredientVariable, Sprite ingredientSprite)
    {
        this.baseSnapShot = baseSnapShot;
        this.ingredientName = ingredientName;
        this.ingredientVariable = ingredientVariable;
        this.ingredientSprite = ingredientSprite;
    }
}
