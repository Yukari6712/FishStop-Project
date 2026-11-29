using UnityEngine;

public class PickupItem : MonoBehaviour, IInteractable
{
    public ItemData item;

    [HideInInspector] public bool saveProgress = true;

    string saveKey;

    public string Prompt => item != null ? $"[E] Take {item.itemName}" : "";
    public bool CanInteract => item != null;

    void Awake()
    {
        saveKey = SaveManager.MakeKey(this);
    }

    void Start()
    {
        if (saveProgress && SaveManager.IsCollected(saveKey)) Destroy(gameObject);
    }

    public void Interact(GameObject interactor)
    {
        if (item == null) return;

        var inv = interactor.GetComponent<Inventory>();
        if (inv == null) return;

        if (!inv.TryAdd(item))
        {
            GameMessages.Show("Backpack is full");
            return;
        }

        if (saveProgress) SaveManager.MarkCollected(saveKey);
        GameMessages.Show($"Picked up {item.itemName}");
        Destroy(gameObject);
    }
}
