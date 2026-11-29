using UnityEngine;

public class EndingTrigger : MonoBehaviour, IInteractable
{
    public string prompt = "[E] Escape";
    [Tooltip("ไอเท็มที่ต้องมีในกระเป๋า (เว้นว่าง = ไม่ต้องมี)")]
    public ItemData requiredItem;
    public string missingItemMessage = "You need something to escape";
    bool triggered;

    public string Prompt => prompt;
    public bool CanInteract => !triggered;

    public void Interact(GameObject interactor)
    {
        if (triggered) return;

        if (requiredItem != null)
        {
            var inv = interactor.GetComponentInParent<Inventory>();
            if (inv == null) inv = interactor.GetComponentInChildren<Inventory>();
            if (inv == null || !HasItem(inv, requiredItem))
            {
                GameMessages.Show(missingItemMessage);
                return;
            }
        }

        triggered = true;
        GameClock.BeginEnding();
        SaveManager.DeleteSave();

        var video = EndingVideo.Instance;
        if (video == null || !video.PlayGoodEnding(GameFlow.LoadMainMenu))
            GameFlow.LoadMainMenu();
    }

    static bool HasItem(Inventory inv, ItemData item)
    {
        for (int i = 0; i < inv.SlotCount; i++)
            if (inv.GetSlot(i) == item) return true;
        return false;
    }
}
