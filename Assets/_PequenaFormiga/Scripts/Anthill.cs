
using UnityEngine;

public class Anthill : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ObjectiveManager objectiveManager;
    [SerializeField] private LevelController levelController;

    [Header("Audio")]
    [SerializeField] private AudioClip phaseCompletedClip;

    private bool phaseCompleted;

    private void OnTriggerEnter(Collider other)
    {
        if (phaseCompleted)
            return;

        AntController3d ant =
            other.GetComponentInParent<AntController3d>();

        if (ant == null)
            return;

        if (objectiveManager == null)
        {
            Debug.LogError(
                "ObjectiveManager não configurado.",
                this
            );
            return;
        }

        if (objectiveManager.GoalDone)
        {
            CompletePhase();
        }
        else
        {
            Debug.Log(
                "Você ainda não cumpriu o objetivo! Continue a expedição."
            );
        }
    }

    private void CompletePhase()
    {
        phaseCompleted = true;

        Debug.Log("FASE CONCLUÍDA! A formiga retornou ao formigueiro.");

        if (AudioManager.Instance != null && phaseCompletedClip != null)
        {
            AudioManager.Instance.PlaySFX(phaseCompletedClip);
        }

        if (levelController == null)
        {
            Debug.LogError(
                "LevelController não configurado.",
                this
            );
            return;
        }

        levelController.HandlePlayerVictory();
    }
}
