using UnityEngine;

public class SavePoint : MonoBehaviour, IInteractable
{
    public string Prompt => "[E] Save game";
    public bool CanInteract => true;

    public void Interact(GameObject interactor)
    {
        var manager = SaveManager.Instance;
        if (manager == null)
        {
            GameMessages.Show("No SaveManager in this scene");
            return;
        }

        GameMessages.Show(manager.Save() ? "Game saved" : "Can't save right now");
    }
}
