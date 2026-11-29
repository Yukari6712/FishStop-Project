using System.Text;
using UnityEngine;

public enum ItemCategory { Food, Other }

[CreateAssetMenu(menuName = "Survival/Item", fileName = "NewItem")]
public class ItemData : ScriptableObject
{
    public string itemName = "New Item";
    public ItemCategory category = ItemCategory.Food;
    [Tooltip("รูปไอเท็มในกระเป๋า (ลากรูป Texture ใส่ ใช้กับ RawImage)")]
    public Texture2D icon;
    [TextArea(1, 4)] public string description;

    [Header("Food only")]
    [Min(0)] public int healthRestore = 1;
    [Min(0f)] public float staminaRestore = 0f;

    public bool IsFood => category == ItemCategory.Food;

    public string BuildTooltip()
    {
        var sb = new StringBuilder();
        sb.Append("<b>").Append(itemName).Append("</b>");
        if (healthRestore > 0f)
            sb.Append("\nRestores ").Append(healthRestore.ToString("0.#")).Append(" Health");
        if (staminaRestore > 0f)
            sb.Append("\nRestores ").Append(staminaRestore.ToString("0.#")).Append(" Stamina");
        if (!string.IsNullOrWhiteSpace(description))
            sb.Append('\n').Append(description);
        return sb.ToString();
    }
}
