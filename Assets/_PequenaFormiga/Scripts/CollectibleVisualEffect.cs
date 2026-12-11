using UnityEngine;

public class CollectibleVisualEffect : MonoBehaviour
{
  [Header("References")]
  [SerializeField] private Transform visual;
  [SerializeField] private ParticleSystem sparkles;

  [Header("Float")]
  [SerializeField, Min(0f)] private float floatHeight = 0.25f;
  [SerializeField, Min(0f)] private float floatSpeed = 2f;

  [Header("Rotation")]
  [SerializeField] private float rotationSpeed = 45f; // graus por segundo

  private Vector3 startLocalPosition;
  private float timeOffset;

  void OnValidate()
  {
    if (!visual) Debug.LogWarning($"Visual not assigned\nName: {name}", this);
  }

  void Awake()
  {
    if (!visual)
    {
      Debug.LogError("Visual not assigned", this);
      enabled = false;
      return;
    }

    startLocalPosition = visual.localPosition;
    timeOffset = Random.Range(0f, Mathf.PI * 2f);
  }

  void OnEnable()
  {
    if (sparkles)
      sparkles.Play();
  }

  void OnDisable()
  {
    if (sparkles)
      sparkles.Stop();
  }

  void Update()
  {
    float offset = Mathf.Sin(Time.time * floatSpeed + timeOffset) * floatHeight;
    visual.localPosition = startLocalPosition + Vector3.up * offset;

    visual.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
  }
}