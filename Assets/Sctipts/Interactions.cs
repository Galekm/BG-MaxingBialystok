using UnityEngine;
using UnityEngine.Events;

public class Interactable : MonoBehaviour
{
    [Header("Dymek / Ikonka podpowiedzi [E]")]
    [Tooltip("Obiekt dymku (np. Sprite z literą E), który pojawia się po podejściu")]
    [SerializeField] private GameObject promptBubble;

    [Header("Co ma się stać po wciśnięciu E?")]
    public UnityEvent onInteract;

    private void Start()
    {
        // Na starcie dymek jest ukryty
        HidePrompt();
    }

    public void ShowPrompt()
    {
        if (promptBubble != null)
            promptBubble.SetActive(true);
    }

    public void HidePrompt()
    {
        if (promptBubble != null)
            promptBubble.SetActive(false);
    }

    public void Interact()
    {
        onInteract?.Invoke();
    }
}
