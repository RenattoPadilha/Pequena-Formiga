
using UnityEngine;

public partial class AntController3d
{

    [Header("Collection Audio")]
    [SerializeField] private AudioClip foodCollectionClip;
    [SerializeField] private AudioClip healingCollectionClip;

    private void TryFindNearestCollectible()
    {
        // Utiliza o centro do CapsuleCollider como origem.
        Vector3 searchCenter = capsule != null
            ? transform.TransformPoint(capsule.center)
            : transform.position;

        // Procura os colliders dentro do raio configurado.
        Collider[] hits = Physics.OverlapSphere(
            searchCenter,
            collectionRadius,
            collectibleLayer,
            QueryTriggerInteraction.Ignore
        );

        CollectibleItem nearestItem = null;
        float nearestDistance = float.MaxValue;

        foreach (Collider hit in hits)
        {
            // Procura o componente no objeto ou em seus pais.
            CollectibleItem item =
                hit.GetComponentInParent<CollectibleItem>();

            if (item == null)
                continue;

            // Calcula a distância até o ponto mais próximo do collider.
            Vector3 closestPoint = hit.ClosestPoint(searchCenter);

            float distance = Vector3.Distance(
                searchCenter,
                closestPoint
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestItem = item;
            }
        }

        if (nearestItem != null)
        {
            switch (nearestItem.Type)
            {
                case CollectibleType.ObjectiveFood:
                    inventory.AddObjectiveFood();

                    if (AudioManager.Instance != null && foodCollectionClip != null)
                    {
                        AudioManager.Instance.PlaySFX(foodCollectionClip);
                    }

                    break;

                case CollectibleType.Healing:
                    healthComponent.Heal(nearestItem.HealAmount);

                    if (AudioManager.Instance != null && healingCollectionClip != null)
                    {
                        AudioManager.Instance.PlaySFX(healingCollectionClip);
                    }

                    break;
            }

            nearestItem.Collect();
        }
        else
        {
            Debug.Log("Nenhum coletável encontrado no raio.");
        }
    }
}
