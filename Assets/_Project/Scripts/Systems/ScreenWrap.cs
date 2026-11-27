using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ScreenWrap : MonoBehaviour
{
    [Header("Wrap Bounds")]
    [SerializeField] private BoxCollider2D bounds;

   

    private Rigidbody2D rb;

    private float minX;
    private float minY;
    private float maxX;
    private float maxY;

    private float width;
    private float height;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        if (bounds == null)
        {
            Debug.LogError("ScreenWrap requires a bounds BoxCollider2D.");
            enabled = false;
            return;
        }

        Bounds b = bounds.bounds;

        minX = b.min.x;
        minY = b.min.y;

        maxX = b.max.x;
        maxY = b.max.y;

        width = maxX - minX;
        height = maxY - minY;
    }

    private void FixedUpdate()
    {
        Vector2 position = rb.position;

        bool wrapped = false;

        // --------------------------------------------------------
        // Horizontal wrapping
        // --------------------------------------------------------

        if (position.x > maxX)
        {
            position.x -= width;
            wrapped = true;
        }
        else if (position.x < minX)
        {
            position.x += width;
            wrapped = true;
        }

        // --------------------------------------------------------
        // Vertical wrapping
        // --------------------------------------------------------

        if (position.y > maxY)
        {
            position.y -= height;
            wrapped = true;
        }
        else if (position.y < minY)
        {
            position.y += height;
            wrapped = true;
        }

        if (wrapped)
        {
            rb.position = position;
        }
    }
}