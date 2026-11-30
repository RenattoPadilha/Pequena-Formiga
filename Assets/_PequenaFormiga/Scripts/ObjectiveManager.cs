
using UnityEngine;
using System;

public class ObjectiveManager : MonoBehaviour
{
    [Header("Objective Settings")]
    [SerializeField] private AntInventory playerInventory;
    [SerializeField, Min(1)] private int requiredFood = 5;

    public bool GoalDone { get; private set; }

    public event Action OnGoalCompleted;

    private void OnEnable()
    {
        if (playerInventory != null)
        {
            playerInventory.OnObjectiveFoodChanged +=
                CheckObjective;
        }
    }

    private void Start()
    {
        if (playerInventory == null)
        {
            Debug.LogError(
                "Player Inventory not assigned.",
                this
            );
            return;
        }

        CheckObjective(playerInventory.ObjectiveFoodCount);
    }

    private void OnDisable()
    {
        if (playerInventory != null)
        {
            playerInventory.OnObjectiveFoodChanged -=
                CheckObjective;
        }
    }

    private void CheckObjective(int currentFood)
    {
        if (GoalDone)
            return;

        if (currentFood >= requiredFood)
        {
            GoalDone = true;

            Debug.Log("Objetivo cumprido! Retorne ao formigueiro.");

            OnGoalCompleted?.Invoke();
        }
    }
}
