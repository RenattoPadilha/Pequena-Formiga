using UnityEngine;

/// <summary>
/// Movimento lento da câmera de fundo da tela de início: balança de um lado para o outro
/// em volta de um alvo, para o cenário não parecer uma imagem parada.
/// </summary>
public class MenuCameraDrift : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float swingDegrees = 12f;
    [SerializeField] private float period = 18f;
    [SerializeField] private Vector3 lookOffset;

    private Vector3 startOffset;

    private void Start()
    {
        if (target) startOffset = transform.position - target.position;
    }

    private void LateUpdate()
    {
        if (!target) return;

        float angle = Mathf.Sin(Time.time * 2f * Mathf.PI / period) * swingDegrees;
        transform.position = target.position + Quaternion.Euler(0f, angle, 0f) * startOffset;
        transform.LookAt(target.position + lookOffset);
    }
}
