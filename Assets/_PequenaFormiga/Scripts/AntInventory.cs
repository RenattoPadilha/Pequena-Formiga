
using System;
using UnityEngine;

public class AntInventory : MonoBehaviour
{
    private int objectiveFoodCount;

    public int ObjectiveFoodCount => objectiveFoodCount;

    public event Action<int> OnObjectiveFoodChanged;

    public void AddObjectiveFood(int amount = 1)
    {
        if (amount <= 0)
            return;

        objectiveFoodCount += amount;

        OnObjectiveFoodChanged?.Invoke(objectiveFoodCount);

        Debug.Log(
            $"Comida coletada! Total no inventário: {objectiveFoodCount}"
        );
    }
}
