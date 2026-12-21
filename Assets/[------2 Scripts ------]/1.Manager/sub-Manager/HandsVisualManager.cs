using System.Collections.Generic;
using UnityEngine;
using Unity.Mathematics;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;

public class HandsVisualManager : MonoBehaviour
{
    GameManager _gm;
    [Header("Discarded Effect")]
    [SerializeField] GameObject prefabCard;
    [SerializeField] GameObject panelDiscard;

    [Header("Card Fans Customizer")]
    [SerializeField] Transform hand; //จุดกึ่งกลางของ hand
    [SerializeField] float horizontalSpacing;
    [SerializeField] float verticalSpacing;
    [SerializeField] float fanSpread;
    [SerializeField] float speed;

    [Header("Hovering")]
    [SerializeField] float hoveringYPos;
    [SerializeField] Vector3 baseCardScale;
    [SerializeField] float zoomSizeMultiplier;
    [SerializeField] float extraSpacingReduction;

    public void Init(GameManager gm)
    {
        _gm = gm;
    }

#region Discarding Effect
        public void PlayDisCardAnim()
        {
            if (prefabCard.TryGetComponent<Animator>(out Animator animator))
            {
                animator.Play("C_MiniRotate");
            }
        }
#endregion

    #region Card Fans Virtual Update
    public void UpdateHandVisuals(List<CardCardGame_Base> cardsInHand)
    {
        int cardCount = cardsInHand.Count;

        if (cardCount == 0) return;

        if (cardCount == 1)
        {
            cardsInHand[0].transform.position = Vector3.Lerp
            (cardsInHand[0].transform.position , hand.transform.position , speed * Time.deltaTime);

            cardsInHand[0].transform.rotation = Quaternion.Lerp
            (cardsInHand[0].transform.rotation , Quaternion.Euler(Vector3.zero) , speed * Time.deltaTime);
            return;
        }

        for (int i = 0; i < cardCount; i++)
        {
            Vector3 worldPos = CalculateCardPosition(cardsInHand, cardCount, i);
            Quaternion worldRotation = CalculateCardRotation(cardCount, i);
            ApplyPositionAndRotationToCard(cardsInHand, i, worldPos, worldRotation);
            ApplyScaleToCard(cardsInHand, i);

        }
    }


    private void ApplyPositionAndRotationToCard(List<CardCardGame_Base> cardsInHand, int i, Vector3 worldPos, quaternion worldRotation)
    {
        if (cardsInHand[i] == _gm.HandsManager.holdingCard) return;

        Vector2 targetPosition = new Vector3(worldPos.x, worldPos.y, -i * 0.01f);
        cardsInHand[i].transform.position = Vector2.Lerp(
        cardsInHand[i].transform.position,
        targetPosition,
        speed * Time.deltaTime);


        if (cardsInHand[i] != _gm.HandsManager.hoveringCard)
        {
            cardsInHand[i].transform.rotation = Quaternion.Lerp(
            cardsInHand[i].transform.rotation,
            worldRotation,
            speed * Time.deltaTime);
        }

        cardsInHand[i].GetComponent<SortingGroup>().sortingOrder = i + 1;
        cardsInHand[i].ApplySortingLayerToCanvas(i + 1);
    }

    private void ApplyScaleToCard(List<CardCardGame_Base> cardsInHand, int i)
    {
        if (cardsInHand[i] == _gm.HandsManager.hoveringCard) return;
        cardsInHand[i].transform.localScale = Vector3.Lerp(
        cardsInHand[i].transform.localScale,
        baseCardScale,
        speed * Time.deltaTime);

    }

    private Vector3 CalculateCardPosition(List<CardCardGame_Base> cardsInHand, int cardCount, int i)
    {

        // Vertical offset based on normalized curve
        float normalizedPosition = (2f * i / (cardCount - 1) - 1f);   // -1 to 1
        float verticalOffset = verticalSpacing * (1 - normalizedPosition * normalizedPosition);

        // Horizontal offset (X axis in world)
        float horizontalOffset = horizontalSpacing * (i - (cardCount - 1) / 2f);

        if (_gm.HandsManager.hoveringCard != null && cardsInHand[i] != _gm.HandsManager.hoveringCard)
        {
            int expandedCardIndex = cardsInHand.IndexOf(_gm.HandsManager.hoveringCard);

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
    #region Card Holding
    public void CardDrag(CardCardGame_Base holdingCard)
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
    #endregion
    #region Card Hovering
    public void CardHovering(CardCardGame_Base hoveringCard)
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


