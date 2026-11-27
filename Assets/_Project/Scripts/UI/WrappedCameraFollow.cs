using UnityEngine;

[DefaultExecutionOrder(50)]
public class WrappedCameraFollow : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;

    [Header("Camera Settings")]
    [SerializeField] private Vector2 offset;

    private Rigidbody2D playerBody;

    private float cameraZ;
    private float nextSearchTime;


    private void Awake()
    {
        cameraZ = transform.position.z;

        CachePlayerBody();
    }


    private void LateUpdate()
    {
        if (player == null)
        {
            FindPlayer();

            if (player == null)
                return;
        }

        Vector2 playerPosition = playerBody != null
            ? playerBody.position
            : (Vector2)player.position;

        Vector2 cameraPosition =
            playerPosition + offset;

        transform.position = new Vector3(
            cameraPosition.x,
            cameraPosition.y,
            cameraZ
        );
    }


    private void FindPlayer()
    {
        if (Time.unscaledTime < nextSearchTime)
            return;

        nextSearchTime = Time.unscaledTime + 0.25f;

        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;

            CachePlayerBody();
        }
    }


    private void CachePlayerBody()
    {
        playerBody = player != null
            ? player.GetComponent<Rigidbody2D>()
            : null;
    }
}