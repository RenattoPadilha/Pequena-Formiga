
using UnityEngine;

public partial class AntController3d
{
    [Header("Footsteps")]
    [SerializeField] private AudioClip[] walkFootsteps;
    [SerializeField] private AudioClip[] runFootsteps;

    [SerializeField, Min(0.05f)]
    private float walkStepInterval = 0.48f;

    [SerializeField, Min(0.05f)]
    private float runStepInterval = 0.32f;

    [SerializeField, Min(0f)]
    private float minimumFootstepSpeed = 0.3f;

    private float footstepTimer;
    private int lastWalkIndex = -1;
    private int lastRunIndex = -1;

    private void UpdateFootsteps()
    {
        // Não reproduz passos durante escalada, escorregamento
        // ou quando a formiga não está no chão.
        if (isClimbing || isSlipping || !IsGrounded)
        {
            footstepTimer = 0f;
            return;
        }

        // Considera somente a velocidade horizontal.
        Vector3 horizontalVelocity = Vector3.ProjectOnPlane(
            rb.linearVelocity,
            Vector3.up
        );

        float currentSpeed = horizontalVelocity.magnitude;

        if (currentSpeed < minimumFootstepSpeed)
        {
            footstepTimer = 0f;
            return;
        }

        bool running = IsRunning;

        AudioClip[] selectedClips = running
            ? runFootsteps
            : walkFootsteps;

        if (selectedClips == null || selectedClips.Length == 0)
            return;

        float interval = running
            ? runStepInterval
            : walkStepInterval;

        footstepTimer -= Time.deltaTime;

        if (footstepTimer <= 0f)
        {
            PlayRandomFootstep(selectedClips, running);
            footstepTimer = interval;
        }
    }

    private void PlayRandomFootstep(
        AudioClip[] clips,
        bool running
    )
    {
        if (AudioManager.Instance == null)
            return;

        int index;

        if (clips.Length == 1)
        {
            index = 0;
        }
        else
        {
            int lastIndex = running
                ? lastRunIndex
                : lastWalkIndex;

            do
            {
                index = Random.Range(0, clips.Length);
            }
            while (index == lastIndex);

        }

        if (running)
            lastRunIndex = index;
        else
            lastWalkIndex = index;

        AudioManager.Instance.PlaySFX(clips[index]);
    }
}