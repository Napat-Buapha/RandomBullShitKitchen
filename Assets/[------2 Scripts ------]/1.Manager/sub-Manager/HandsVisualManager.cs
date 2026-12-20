using UnityEngine;

public class HandsVisualManager : MonoBehaviour
{
    [SerializeField]GameObject prefabCard;
    [SerializeField]GameObject panelDiscard;

    public void PlayDisCardAnim()
    {
        if (prefabCard.TryGetComponent<Animator>(out Animator animator))
        {
            animator.Play("C_Discard");
        }
    }
}
