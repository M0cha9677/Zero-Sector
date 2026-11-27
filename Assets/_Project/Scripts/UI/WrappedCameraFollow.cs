using UnityEngine;

public class WrappedCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private BoxCollider2D wrapBounds;

    [SerializeField] private float followSpeed = 10f;

    private float width;
    private float height;

    private float cameraZ;

    private Vector2 previousPlayerPosition;

    private bool initialized;


    private void Start()
    {
        if (player == null || wrapBounds == null)
        {
            Debug.LogError(
                "WrappedCameraFollow requires Player and Wrap Bounds."
            );

            enabled = false;
            return;
        }

        Bounds bounds = wrapBounds.bounds;

        width =
            bounds.max.x -
            bounds.min.x;

        height =
            bounds.max.y -
            bounds.min.y;

        cameraZ = transform.position.z;

        previousPlayerPosition =
            player.position;

        SnapToPlayer();

        initialized = true;
    }


    private void LateUpdate()
    {
        if (!initialized)
            return;


        Vector2 playerPosition =
            player.position;


        // Check whether the player wrapped.
        float xDifference =
            playerPosition.x -
            previousPlayerPosition.x;

        float yDifference =
            playerPosition.y -
            previousPlayerPosition.y;


        bool wrapped =
            Mathf.Abs(xDifference) > width * 0.5f ||
            Mathf.Abs(yDifference) > height * 0.5f;


        /*
         * If the player wrapped, immediately move the camera
         * to them instead of interpolating across the map.
         */
        if (wrapped)
        {
            SnapToPlayer();
        }
        else
        {
            Vector3 targetPosition =
                new Vector3(
                    playerPosition.x,
                    playerPosition.y,
                    cameraZ
                );


            transform.position =
                Vector3.Lerp(
                    transform.position,
                    targetPosition,
                    followSpeed * Time.deltaTime
                );
        }


        previousPlayerPosition =
            playerPosition;
    }


    private void SnapToPlayer()
    {
        transform.position =
            new Vector3(
                player.position.x,
                player.position.y,
                cameraZ
            );
    }
}