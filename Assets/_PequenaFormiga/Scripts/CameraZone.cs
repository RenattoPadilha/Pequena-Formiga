using UnityEngine;
using Cinemachine;

[RequireComponent(typeof(BoxCollider))]
public class CameraZone : MonoBehaviour
{
  [SerializeField] private CinemachineVirtualCamera virtualCamera;
  
  void OnValidate()
  {
    if (!virtualCamera) Debug.LogWarning($"Cinematic Camera not assigned\nCameraZone Name: {name}", this);
  }

  void Awake()
  {
    if (!virtualCamera)
      Debug.LogError($"Cinematic Camera not assigned\nCameraZone Name: {name}", this);
  }

  private void OnTriggerEnter(Collider other) {
    if (!virtualCamera) return;
    virtualCamera.Priority = 20;
  }

  private void OnTriggerExit(Collider other) {
    if (!virtualCamera) return;
    virtualCamera.Priority = 0;
  }
}
