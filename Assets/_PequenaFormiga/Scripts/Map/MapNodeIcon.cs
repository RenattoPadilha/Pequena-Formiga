using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(MapNode))]
public class MapNodeIcon : MonoBehaviour
{
  [SerializeField] private Sprite normalIcon;
  [SerializeField] private Sprite winIcon;
  private SpriteRenderer spriteRenderer;
  private MapNode mapNode;

  void Awake()
  {
    spriteRenderer = GetComponent<SpriteRenderer>();
    mapNode = GetComponent<MapNode>();
  }

  void Start()
  {
    if (mapNode.HasLevel)
    {
      int levelNumber = mapNode.Data.LevelNumber;
      if (GameSession.IsLevelCompleted(levelNumber))
        spriteRenderer.sprite = winIcon;
      else
        spriteRenderer.sprite = normalIcon;
    }
  }
}
