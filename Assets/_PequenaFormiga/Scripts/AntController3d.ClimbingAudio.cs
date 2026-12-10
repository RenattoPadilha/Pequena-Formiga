using UnityEngine;
using UnityEngine.Audio;

public partial class AntController3d
{
    [Header("Climbing Audio")]

    [SerializeField]
    private AudioMixerGroup sfxAudioMixerGroup;

    [SerializeField]
    private AudioClip[] climbingContactClips;

    [SerializeField]
    private AudioClip climbingFrictionClip;

    [SerializeField, Min(0.05f)]
    private float climbingContactInterval = 0.8f;

    [SerializeField, Range(0f, 1f)]
    private float climbingContactVolume = 0.7f;

    [SerializeField, Range(0f, 1f)]
    private float climbingFrictionVolume = 0.35f;

    [SerializeField]
    private AudioClip climbingSlipClip;

    [SerializeField, Range(0f, 1f)]
    private float climbingSlipVolume = 0.6f;

    private AudioSource climbingSlipSource;

    private float climbingContactTimer;
    private int lastClimbingContactIndex = -1;

    private AudioSource climbingFrictionSource;
    private AudioSource climbingContactSource;
    private Vector3 lastClimbingAudioPosition;
    private bool hasLastClimbingAudioPosition;
    private bool isClimbingMoving;

    private void InitializeClimbingAudio()
    {
        climbingContactSource = gameObject.AddComponent<AudioSource>();

        climbingContactSource.playOnAwake = false;
        climbingContactSource.loop = false;
        climbingContactSource.spatialBlend = 0f;
        climbingContactSource.volume = climbingContactVolume;
        climbingContactSource.outputAudioMixerGroup = sfxAudioMixerGroup;

        climbingFrictionSource = gameObject.AddComponent<AudioSource>();

        climbingFrictionSource.playOnAwake = false;
        climbingFrictionSource.loop = true;
        climbingFrictionSource.spatialBlend = 0f;
        climbingFrictionSource.volume = climbingFrictionVolume;
        climbingFrictionSource.clip = climbingFrictionClip;
        climbingFrictionSource.outputAudioMixerGroup = sfxAudioMixerGroup;

        climbingSlipSource = gameObject.AddComponent<AudioSource>();

        climbingSlipSource.playOnAwake = false;
        climbingSlipSource.loop = true;
        climbingSlipSource.spatialBlend = 0f;
        climbingSlipSource.volume = climbingSlipVolume;
        climbingSlipSource.clip = climbingSlipClip;
        climbingSlipSource.outputAudioMixerGroup = sfxAudioMixerGroup;
    }

    private void UpdateClimbingAudio()
    {
        UpdateClimbingSlipAudio();

        if (!isClimbing || isSlipping || !isClimbingMoving)
        {
            StopClimbingAudio();
            return;
        }

        UpdateClimbingContact();
        UpdateClimbingFriction();
    }

    private void UpdateClimbingContact()
    {
        if (climbingContactClips == null ||
            climbingContactClips.Length == 0)
            return;

        climbingContactTimer -= Time.deltaTime;

        if (climbingContactTimer <= 0f)
        {
            int index;

            do
            {
                index = Random.Range(0, climbingContactClips.Length);
            }
            while (climbingContactClips.Length > 1 &&
                index == lastClimbingContactIndex);

            lastClimbingContactIndex = index;

            climbingContactSource.PlayOneShot(
                climbingContactClips[index],
                climbingContactVolume
            );

            climbingContactTimer = climbingContactInterval;
        }
    }

    private void UpdateClimbingFriction()
    {
        if (!climbingFrictionSource.isPlaying)
        {
            climbingFrictionSource.Play();
        }
    }

    private void StopClimbingAudio()
    {
        climbingContactTimer = 0f;

        if (climbingContactSource != null)
            climbingContactSource.Stop();

        if (climbingFrictionSource != null)
            climbingFrictionSource.Stop();
    }

    private void UpdateClimbingSlipAudio()
    {
        if (isSlipping)
        {
            if (!climbingSlipSource.isPlaying &&
                climbingSlipClip != null)
            {
                climbingSlipSource.Play();
            }
        }
        else
        {
            if (climbingSlipSource.isPlaying)
            {
                climbingSlipSource.Stop();
            }
        }
    }
}