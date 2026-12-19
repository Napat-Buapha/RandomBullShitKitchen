using UnityEngine;

public class PopUp : MonoBehaviour
{
    [SerializeField] float popUpDelay = 0.5f;
    [SerializeField] GameManager.GameState targetGameState;
    Animator _animator;


    public void Enable()
    {
        if(_animator == null)
        {
            _animator = GetComponent<Animator>();
        }

        GameManager.Instance.SwitchGameState(GameManager.GameState.Waiting);
        Invoke("Disable" , popUpDelay);
    }

    void Disable()
    {
        _animator.SetTrigger("Disable");
    }

    //Call via Animation 
    public void DisableEvent()
    {
        gameObject.SetActive(false);
        GameManager.Instance.SwitchGameState(targetGameState);
    }
}
