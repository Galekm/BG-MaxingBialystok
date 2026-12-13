using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerInteractor : MonoBehaviour
{
    private readonly List<Interactable> nearbyInteractables = new List<Interactable>();
    private Interactable currentTarget;

    private void Update()
    {
        if (MenuManager.IsMenuOrPauseOpen || Time.timeScale == 0f) return;

        // Blokada interakcji podczas pauzy
      if (Time.timeScale == 0f) return;

        UpdateClosestInteractable();

        if (currentTarget != null && WasInteractPressed())
        {
            currentTarget.Interact();
        }
    }

    private void UpdateClosestInteractable()
    {
        // Usuwamy ewentualne obiekty, które zostały zniszczone lub wyłączone
        nearbyInteractables.RemoveAll(item => item == null || !item.gameObject.activeInHierarchy);

        Interactable closest = null;
        float minDistance = float.MaxValue;

        foreach (var item in nearbyInteractables)
        {
            float dist = Vector2.Distance(transform.position, item.transform.position);
            if (dist < minDistance)
            {
                minDistance = dist;
                closest = item;
            }
        }

        // Jeśli zmienił się najbliższy obiekt, przełączamy dymek [E]
        if (closest != currentTarget)
        {
            if (currentTarget != null) currentTarget.HidePrompt();
            currentTarget = closest;
            if (currentTarget != null) currentTarget.ShowPrompt();
        }
    }

    private bool WasInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out Interactable interactable))
        {
            if (!nearbyInteractables.Contains(interactable))
                nearbyInteractables.Add(interactable);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent(out Interactable interactable))
        {
            interactable.HidePrompt();
            nearbyInteractables.Remove(interactable);
            if (currentTarget == interactable)
                currentTarget = null;
        }
    }
}
