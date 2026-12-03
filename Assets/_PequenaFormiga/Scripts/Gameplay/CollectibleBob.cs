using UnityEngine;

/// <summary>
/// Faz o visual de um item coletável flutuar e girar devagar, para chamar a atenção do jogador.
/// Fica no objeto filho (visual); o collider do item continua parado no pai.
/// </summary>
public class CollectibleBob : MonoBehaviour
{
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 2f;
    [SerializeField] private float spinSpeed = 45f;

    private Vector3 startLocalPos;
    private float phase;

    private void Start()
    {
        startLocalPos = transform.localPosition;
        phase = Random.value * Mathf.PI * 2f; // itens não balançam todos juntos
    }

    private void Update()
    {
        transform.localPosition = startLocalPos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight);
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
    }
}
