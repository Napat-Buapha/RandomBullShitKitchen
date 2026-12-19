using System.Collections.Generic;

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CardCardGame_KitchenWare : CardCardGame_Base , IPointerInteractAble
{
    public KitchenWare_Variable kitchenWareVariable { get; private set; }

    [Header("KitchenWare Card Visual")]
    [SerializeField] private TMP_Text ingredientSlotT;


    public override void Init(CardSnapShot card)
    {       
        base.Init(card);
        ApplyKitchenWareVisual();
    }

    public void ApplyKitchenWareVisual()
    {
        ingredientSlotT.text =  kitchenWareVariable.ingredientSlot.ToString();
    }

    protected override void RecordCardData(CardSnapShot card)
    {
        base.RecordCardData(card);
        if(card.baseCard is Card_KitchenWare kitchenwareCard)
        kitchenWareVariable = kitchenwareCard.kitchenWare_Variable;
    }

    public virtual void ExecuteEffects(Stove stove)
    {
        foreach(var effect in cardData.effects)
        {
            effect.Init(this);
            if(effect is Effect_StoveBase stoveBase)
            {
                stoveBase.RegisterStoveRefference(stove);
            }
            GameManager.Instance.CardEffectManager.AddEffect(effect);
        }
    }

    public void OnClick()
    {
        OnClickEvent.Invoke(this);
    }

    public void OnMouseEnter()
    {
        OnHoverEvent.Invoke(this);
    }

    public void OnMouseExit()
    {
        OnUnHoverEvent.Invoke(this);
    }

public void OnHold()
    {
        if (GameManager.Instance.currentGameState != GameManager.GameState.NormalMode) return;
        GameManager.Instance.HandsManager.Holding(this);
    }

    public void OnDrop()
    {
        if (GameManager.Instance.currentGameState != GameManager.GameState.CardHolding) return;
        GameManager.Instance.HandsManager.Drop(this);

        if(DetectDropAbleObject())
        {
            GameManager.Instance.HandsManager.Discard(this);
        }
    }

    private bool DetectDropAbleObject()
    {
        Collider2D[] detectedCollider = Physics2D.OverlapBoxAll(
        _col.bounds.center,
        _col.bounds.size,
        10f);

        foreach (var detected in detectedCollider)
        {
            if (detected.TryGetComponent(out IDropReceiver dropReceiver))
            {
                return dropReceiver.DropReceive(this);
            }
        }

        return false;
    }
}


