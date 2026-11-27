using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[DefaultExecutionOrder(200)]
public class TiledSpaceBackground : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera gameplayCamera;

    [Header("Coverage")]
    [SerializeField] private int extraTiles = 2;

    private SpriteRenderer spriteRenderer;


    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        spriteRenderer.drawMode = SpriteDrawMode.Tiled;
        spriteRenderer.tileMode = SpriteTileMode.Continuous;

        if (gameplayCamera == null)
        {
            gameplayCamera = Camera.main;
        }
    }


    private void LateUpdate()
    {
        if (gameplayCamera == null)
        {
            gameplayCamera = Camera.main;
        }

        if (gameplayCamera == null ||
            spriteRenderer.sprite == null)
        {
            return;
        }

        UpdateBackground();
    }


    private void UpdateBackground()
    {
        Sprite sprite = spriteRenderer.sprite;

        // Calculate the natural size of one texture tile.
        float localTileWidth =
            sprite.rect.width / sprite.pixelsPerUnit;

        float localTileHeight =
            sprite.rect.height / sprite.pixelsPerUnit;

        float tileWidth =
            localTileWidth * Mathf.Abs(transform.lossyScale.x);

        float tileHeight =
            localTileHeight * Mathf.Abs(transform.lossyScale.y);

        if (tileWidth <= 0f || tileHeight <= 0f)
            return;


        // Calculate the camera's visible area.
        float cameraHeight =
            gameplayCamera.orthographicSize * 2f;

        float cameraWidth =
            cameraHeight * gameplayCamera.aspect;


        // Determine how many tiles are required
        // to cover the entire camera view.
        int tilesX = Mathf.CeilToInt(
            cameraWidth / tileWidth
        ) + Mathf.Max(2, extraTiles);

        int tilesY = Mathf.CeilToInt(
            cameraHeight / tileHeight
        ) + Mathf.Max(2, extraTiles);


        // Use odd tile counts to maintain a centered grid.
        if (tilesX % 2 == 0)
            tilesX++;

        if (tilesY % 2 == 0)
            tilesY++;


        // Expand automatically as the camera zoom changes.
        spriteRenderer.size = new Vector2(
            tilesX * localTileWidth,
            tilesY * localTileHeight
        );


        Vector2 origin = Vector2.zero;

        if (ToroidalWorld.TryGetBounds(out Bounds bounds))
        {
            origin = bounds.min;
        }


        Vector3 cameraPosition =
            gameplayCamera.transform.position;


        // Snap the background to the repeating tile grid.
        // This preserves the appearance of movement.
        float snappedX = origin.x +
            (Mathf.Floor(
                (cameraPosition.x - origin.x) / tileWidth
            ) + 0.5f) * tileWidth;

        float snappedY = origin.y +
            (Mathf.Floor(
                (cameraPosition.y - origin.y) / tileHeight
            ) + 0.5f) * tileHeight;


        transform.position = new Vector3(
            snappedX,
            snappedY,
            transform.position.z
        );
    }
}