using UnityEngine;
using Cinemachine;

[RequireComponent(typeof(BoxCollider))]
public class CameraZone : MonoBehaviour
{
  [SerializeField] private CinemachineVirtualCamera virtualCamera;
  [SerializeField] private CinemachineVirtualCamera invertedVirtualCamera;
  [SerializeField] private ObjectiveManager objectiveManager;

  private bool isObjectiveCompleted = false;
  
  void OnValidate()
  {
    if (!virtualCamera) Debug.LogWarning($"Cinematic Camera not assigned\nCameraZone Name: {name}", this);
    if (!invertedVirtualCamera) Debug.LogWarning($"Inverted Cinematic Camera not assigned\nCameraZone Name: {name}", this);
  }

  void Awake()
  {
    if (!virtualCamera)
      Debug.LogError($"Cinematic Camera not assigned\nCameraZone Name: {name}", this);
    if (!invertedVirtualCamera)
      Debug.LogError($"Inverted Cinematic Camera not assigned\nCameraZone Name: {name}", this);
  }

  void OnEnable()
  {
      if (objectiveManager != null)
          objectiveManager.OnGoalCompleted += HandleGoalCompleted;
  }

  void OnDisable()
  {
      if (objectiveManager != null)
          objectiveManager.OnGoalCompleted -= HandleGoalCompleted;
  }

  private void HandleGoalCompleted()
    {
      isObjectiveCompleted = true;
    }

  private void OnTriggerEnter(Collider other) {
    if (!virtualCamera) return;
    if (isObjectiveCompleted)
      invertedVirtualCamera.Priority = 20;
    else
      virtualCamera.Priority = 20;
  }

  private void OnTriggerExit(Collider other) {
    if (!virtualCamera) return;
    if (isObjectiveCompleted)
      invertedVirtualCamera.Priority = 0;
    else
      virtualCamera.Priority = 0;
  }
}
