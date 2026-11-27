using UnityEngine;

[DefaultExecutionOrder(100)]
public class WorldGhostRenderer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera gameplayCamera;

    [Header("Rendering")]
    [SerializeField] private float visibilityPadding = 0.2f;

    private SpriteRenderer[] sourceRenderers;

    // Eight neighbouring representations of the world.
    private static readonly Vector2Int[] tileDirections =
    {
        new Vector2Int(-1, -1),
        new Vector2Int( 0, -1),
        new Vector2Int( 1, -1),

        new Vector2Int(-1,  0),
        new Vector2Int( 1,  0),

        new Vector2Int(-1,  1),
        new Vector2Int( 0,  1),
        new Vector2Int( 1,  1)
    };


    private class GhostGroup
    {
        public GameObject root;
        public SpriteRenderer[] renderers;
    }


    private readonly GhostGroup[] ghosts =
        new GhostGroup[8];


    // =========================================================
    // INITIALIZATION
    // =========================================================

    private void Awake()
    {
        sourceRenderers =
            GetComponentsInChildren<SpriteRenderer>(true);

        if (gameplayCamera == null)
        {
            gameplayCamera = Camera.main;
        }
    }


    // =========================================================
    // GHOST UPDATE
    // =========================================================

    private void LateUpdate()
    {
        if (gameplayCamera == null)
        {
            gameplayCamera = Camera.main;
        }

        if (gameplayCamera == null ||
            !ToroidalWorld.TryGetBounds(out Bounds worldBounds))
        {
            HideAllGhosts();
            return;
        }

        if (!TryGetVisualBounds(out Bounds visualBounds))
        {
            HideAllGhosts();
            return;
        }

        for (int i = 0; i < tileDirections.Length; i++)
        {
            Vector3 offset = new Vector3(
                tileDirections[i].x * worldBounds.size.x,
                tileDirections[i].y * worldBounds.size.y,
                0f
            );

            Bounds ghostBounds = visualBounds;

            ghostBounds.center += offset;

            // Do not create or display unnecessary copies.
            if (!IsVisible(ghostBounds))
            {
                HideGhost(i);
                continue;
            }

            if (ghosts[i] == null)
            {
                CreateGhost(i);
            }

            UpdateGhost(i, offset);
        }
    }


    // =========================================================
    // CREATION
    // =========================================================

    private void CreateGhost(int index)
    {
        GhostGroup group = new GhostGroup();

        group.root = new GameObject(
            gameObject.name + "_WorldGhost_" + index
        );

        group.renderers =
            new SpriteRenderer[sourceRenderers.Length];

        for (int i = 0; i < sourceRenderers.Length; i++)
        {
            GameObject visualCopy = new GameObject(
                sourceRenderers[i].gameObject.name + "_Copy"
            );

            visualCopy.transform.SetParent(
                group.root.transform
            );

            SpriteRenderer renderer =
                visualCopy.AddComponent<SpriteRenderer>();

            group.renderers[i] = renderer;
        }

        ghosts[index] = group;
    }


    // =========================================================
    // SYNCHRONIZATION
    // =========================================================

    private void UpdateGhost(
        int index,
        Vector3 offset)
    {
        GhostGroup ghost = ghosts[index];

        ghost.root.SetActive(true);

        for (int i = 0; i < sourceRenderers.Length; i++)
        {
            SpriteRenderer source = sourceRenderers[i];
            SpriteRenderer copy = ghost.renderers[i];

            if (source == null)
            {
                copy.enabled = false;
                continue;
            }

            copy.enabled =
                source.enabled &&
                source.gameObject.activeInHierarchy;

            if (!copy.enabled)
                continue;

            // Mirror the original renderer.
            copy.sprite = source.sprite;
            copy.color = source.color;

            copy.flipX = source.flipX;
            copy.flipY = source.flipY;

            copy.sharedMaterial = source.sharedMaterial;

            copy.sortingLayerID = source.sortingLayerID;
            copy.sortingOrder = source.sortingOrder;

            copy.drawMode = source.drawMode;
            copy.size = source.size;
            copy.tileMode = source.tileMode;

            copy.maskInteraction = source.maskInteraction;
            copy.spriteSortPoint = source.spriteSortPoint;

            // Mirror the current articulated pose or rotation.
            copy.transform.SetPositionAndRotation(
                source.transform.position + offset,
                source.transform.rotation
            );

            copy.transform.localScale =
                source.transform.lossyScale;

            copy.gameObject.layer =
                source.gameObject.layer;
        }
    }


    // =========================================================
    // VISIBILITY
    // =========================================================

    private bool TryGetVisualBounds(
        out Bounds result)
    {
        result = default;

        bool foundRenderer = false;

        foreach (SpriteRenderer renderer in sourceRenderers)
        {
            if (renderer == null ||
                !renderer.enabled ||
                !renderer.gameObject.activeInHierarchy ||
                renderer.sprite == null)
            {
                continue;
            }

            if (!foundRenderer)
            {
                result = renderer.bounds;

                foundRenderer = true;
            }
            else
            {
                result.Encapsulate(renderer.bounds);
            }
        }

        return foundRenderer;
    }


    private bool IsVisible(Bounds bounds)
    {
        // Assumes an axis-aligned orthographic 2D camera.
        float halfHeight =
            gameplayCamera.orthographicSize +
            visibilityPadding;

        float halfWidth =
            gameplayCamera.orthographicSize *
            gameplayCamera.aspect +
            visibilityPadding;

        Vector3 cameraPosition =
            gameplayCamera.transform.position;

        float minX = cameraPosition.x - halfWidth;
        float maxX = cameraPosition.x + halfWidth;

        float minY = cameraPosition.y - halfHeight;
        float maxY = cameraPosition.y + halfHeight;

        return bounds.max.x >= minX &&
               bounds.min.x <= maxX &&
               bounds.max.y >= minY &&
               bounds.min.y <= maxY;
    }


    // =========================================================
    // CLEANUP
    // =========================================================

    private void HideGhost(int index)
    {
        if (ghosts[index] != null)
        {
            ghosts[index].root.SetActive(false);
        }
    }


    private void HideAllGhosts()
    {
        for (int i = 0; i < ghosts.Length; i++)
        {
            HideGhost(i);
        }
    }


    private void OnDisable()
    {
        HideAllGhosts();
    }


    private void OnDestroy()
    {
        foreach (GhostGroup ghost in ghosts)
        {
            if (ghost != null)
            {
                Destroy(ghost.root);
            }
        }
    }
}