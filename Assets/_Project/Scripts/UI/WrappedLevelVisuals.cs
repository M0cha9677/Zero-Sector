using UnityEngine;

public class WrappedLevelVisuals : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform levelVisualRoot;
    [SerializeField] private BoxCollider2D wrapBounds;

    private float width;
    private float height;

    private void Start()
    {
        if (levelVisualRoot == null || wrapBounds == null)
        {
            Debug.LogError("WrappedLevelVisuals is missing references.");
            return;
        }

        Bounds bounds = wrapBounds.bounds;

        width = bounds.size.x;
        height = bounds.size.y;

        CreateWrappedCopies();
    }

    private void CreateWrappedCopies()
    {
        Vector2[] offsets =
        {
            new Vector2(-width, 0f),
            new Vector2(width, 0f),

            new Vector2(0f, height),
            new Vector2(0f, -height),

            new Vector2(-width, height),
            new Vector2(width, height),

            new Vector2(-width, -height),
            new Vector2(width, -height)
        };

        foreach (Vector2 offset in offsets)
        {
            GameObject copy =
                Instantiate(
                    levelVisualRoot.gameObject,
                    levelVisualRoot.position + (Vector3)offset,
                    levelVisualRoot.rotation,
                    transform
                );

            copy.name =
                $"WrappedVisual_{offset.x}_{offset.y}";
        }
    }
}