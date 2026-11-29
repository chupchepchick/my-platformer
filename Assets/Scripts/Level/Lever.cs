using UnityEngine;

public class Lever : MonoBehaviour, IInteractable
{
    [SerializeField] private GameObject target;   // платформа, двері, міст

    private bool isOn;

    public void Interact()
    {
        isOn = !isOn;
        if (target != null)
            target.SetActive(isOn);

        // Візуальний фідбек перемикання важеля (поворот/віддзеркалення)
        if (TryGetComponent<SpriteRenderer>(out var sr))
            sr.flipX = isOn;
    }
}
