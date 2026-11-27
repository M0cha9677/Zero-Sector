using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class ToroidalWorld : MonoBehaviour
{
    public static ToroidalWorld Instance { get; private set; }

    private BoxCollider2D worldBounds;


    private void Awake()
    {
        worldBounds = GetComponent<BoxCollider2D>();
    }


    private void OnEnable()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError(
                "Only one active ToroidalWorld is allowed.",
                this
            );

            enabled = false;
            return;
        }

        Instance = this;
    }


    private void OnDisable()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }


    public static bool TryGetBounds(out Bounds bounds)
    {
        bounds = default;

        if (Instance == null ||
            Instance.worldBounds == null ||
            !Instance.worldBounds.isActiveAndEnabled)
        {
            return false;
        }

        bounds = Instance.worldBounds.bounds;

        return bounds.size.x > 0f &&
               bounds.size.y > 0f;
    }


    // =========================================================
    // WORLD WRAPPING
    // =========================================================

    public static Vector2 WrapPosition(Vector2 position)
    {
        if (!TryGetBounds(out Bounds bounds))
            return position;

        float width = bounds.size.x;
        float height = bounds.size.y;

        if (position.x >= bounds.max.x ||
            position.x < bounds.min.x)
        {
            position.x = bounds.min.x +
                Mathf.Repeat(
                    position.x - bounds.min.x,
                    width
                );
        }

        if (position.y >= bounds.max.y ||
            position.y < bounds.min.y)
        {
            position.y = bounds.min.y +
                Mathf.Repeat(
                    position.y - bounds.min.y,
                    height
                );
        }

        return position;
    }


    // =========================================================
    // SHORTEST WRAPPED DISPLACEMENT
    // =========================================================

    public static Vector2 GetShortestDelta(
        Vector2 from,
        Vector2 to)
    {
        Vector2 delta = to - from;

        if (!TryGetBounds(out Bounds bounds))
            return delta;

        float width = bounds.size.x;
        float height = bounds.size.y;

        // Select the shortest route along each axis,
        // accounting for the connected world edges.
        delta.x = Mathf.Repeat(
            delta.x + width * 0.5f,
            width
        ) - width * 0.5f;

        delta.y = Mathf.Repeat(
            delta.y + height * 0.5f,
            height
        ) - height * 0.5f;

        return delta;
    }


    public static float Distance(
        Vector2 from,
        Vector2 to)
    {
        return GetShortestDelta(from, to).magnitude;
    }


    public static float SqrDistance(
        Vector2 from,
        Vector2 to)
    {
        return GetShortestDelta(from, to).sqrMagnitude;
    }


    // Returns the periodic image of a position that
    // is closest to the reference position.
    public static Vector2 GetNearestImage(
        Vector2 reference,
        Vector2 position)
    {
        return reference +
            GetShortestDelta(reference, position);
    }


    // Returns the offset to a neighbouring copy.
    public static Vector2 GetTileOffset(int x, int y)
    {
        if (!TryGetBounds(out Bounds bounds))
            return Vector2.zero;

        return new Vector2(
            bounds.size.x * x,
            bounds.size.y * y
        );
    }


    private void OnDrawGizmosSelected()
    {
        BoxCollider2D collider =
            GetComponent<BoxCollider2D>();

        if (collider == null)
            return;

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireCube(
            collider.bounds.center,
            collider.bounds.size
        );
    }
}