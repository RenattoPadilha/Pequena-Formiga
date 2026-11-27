
using UnityEngine;

public class AntInventory : MonoBehaviour
{
    private int objectiveFoodCount;

    public int ObjectiveFoodCount => objectiveFoodCount;

    public void AddObjectiveFood(int amount = 1)
    {
        if (amount <= 0)
            return;

        objectiveFoodCount += amount;

        Debug.Log(
            $"Comida coletada! Total no inventário: {objectiveFoodCount}"
        );
    }
}
