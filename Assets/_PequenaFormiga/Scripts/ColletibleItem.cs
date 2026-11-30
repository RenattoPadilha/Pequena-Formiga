
using UnityEngine;

public enum CollectibleType
{
    ObjectiveFood,
    Healing
}

public class CollectibleItem : MonoBehaviour
{
    [Header("Collectible Settings")]
    [SerializeField] private CollectibleType type;

    [Header("Healing Settings")]
    [SerializeField, Min(1)]
    private int healAmount = 1;

    private bool isCollected;

    public CollectibleType Type => type;
    public int HealAmount => healAmount;

    public void Collect()
    {
        if (isCollected)
            return;

        isCollected = true;

        Debug.Log($"Item coletado: {name} | Tipo: {type}");

        Destroy(gameObject);
    }
}
