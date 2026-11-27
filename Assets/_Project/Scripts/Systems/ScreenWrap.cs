using UnityEngine;

[DefaultExecutionOrder(-100)]
public class ScreenWrap : MonoBehaviour
{
    private Rigidbody2D rb;


    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }


    private void LateUpdate()
    {
        Vector2 currentPosition = rb != null
            ? rb.position
            : (Vector2)transform.position;

        Vector2 wrappedPosition =
            ToroidalWorld.WrapPosition(currentPosition);

        if (wrappedPosition == currentPosition)
            return;

        // Teleport the physics body without modifying
        // the object's manually calculated velocity.
        if (rb != null)
        {
            rb.position = wrappedPosition;
        }

        // Keep the visual transform synchronized.
        transform.position = new Vector3(
            wrappedPosition.x,
            wrappedPosition.y,
            transform.position.z
        );
    }
}