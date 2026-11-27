using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MinimapManager : MonoBehaviour
{
    public static MinimapManager Instance { get; private set; }

    [Header("World")]
    [SerializeField] private BoxCollider2D levelBounds;
    [SerializeField] private Transform player;

    [Header("UI")]
    [SerializeField] private RectTransform mapArea;
    [SerializeField] private GameObject markerPrefab;

    [Header("Enemy Detection")]
    [Tooltip("How close an enemy must be to the player before it appears.")]
    [SerializeField] private float enemyRevealRadius = 8f;

    [Header("Marker Sprites")]
    [SerializeField] private Sprite playerMarkerSprite;
    [SerializeField] private Sprite objectiveMarkerSprite;
    [SerializeField] private Sprite enemyMarkerSprite;

    [Header("Marker Sizes")]
    [SerializeField] private Vector2 playerMarkerSize = new Vector2(12f, 12f);
    [SerializeField] private Vector2 objectiveMarkerSize = new Vector2(14f, 14f);
    [SerializeField] private Vector2 enemyMarkerSize = new Vector2(8f, 8f);

    private readonly Dictionary<MinimapMarker, MarkerUI> markers =
        new Dictionary<MinimapMarker, MarkerUI>();

    private float minX;
    private float maxX;
    private float minY;
    private float maxY;

    private float worldWidth;
    private float worldHeight;

    private class MarkerUI
    {
        public RectTransform rectTransform;
        public Image image;
    }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (levelBounds == null)
        {
            Debug.LogError(
                "MinimapManager requires Level Bounds."
            );

            enabled = false;
            return;
        }

        if (mapArea == null)
        {
            Debug.LogError(
                "MinimapManager requires a Map Area."
            );

            enabled = false;
            return;
        }

        Bounds bounds = levelBounds.bounds;

        minX = bounds.min.x;
        maxX = bounds.max.x;

        minY = bounds.min.y;
        maxY = bounds.max.y;

        worldWidth = maxX - minX;
        worldHeight = maxY - minY;
    }

    private void LateUpdate()
    {
        UpdateMarkers();
    }

    // ============================================================
    // MARKER REGISTRATION
    // ============================================================

    public void RegisterMarker(MinimapMarker marker)
    {
        if (marker == null)
            return;

        if (markers.ContainsKey(marker))
            return;

        if (markerPrefab == null || mapArea == null)
            return;

        GameObject markerObject =
            Instantiate(
                markerPrefab,
                mapArea
            );

        RectTransform rectTransform =
            markerObject.GetComponent<RectTransform>();

        Image image =
            markerObject.GetComponent<Image>();

        if (rectTransform == null || image == null)
        {
            Debug.LogError(
                "Minimap marker prefab requires both RectTransform and Image."
            );

            Destroy(markerObject);
            return;
        }

        MarkerUI markerUI = new MarkerUI
        {
            rectTransform = rectTransform,
            image = image
        };

        SetupMarkerAppearance(
            marker,
            markerUI
        );

        markers.Add(
            marker,
            markerUI
        );
    }

    public void UnregisterMarker(MinimapMarker marker)
    {
        if (marker == null)
            return;

        if (!markers.TryGetValue(
            marker,
            out MarkerUI markerUI))
        {
            return;
        }

        if (markerUI.rectTransform != null)
        {
            Destroy(
                markerUI.rectTransform.gameObject
            );
        }

        markers.Remove(marker);
    }

    // ============================================================
    // MARKER UPDATE
    // ============================================================

    private void UpdateMarkers()
    {
        List<MinimapMarker> destroyedMarkers =
            null;

        foreach (
            KeyValuePair<MinimapMarker, MarkerUI> pair
            in markers)
        {
            MinimapMarker marker = pair.Key;
            MarkerUI markerUI = pair.Value;

            if (marker == null)
            {
                if (destroyedMarkers == null)
                {
                    destroyedMarkers =
                        new List<MinimapMarker>();
                }

                destroyedMarkers.Add(marker);
                continue;
            }

            bool shouldDisplay =
                ShouldDisplayMarker(marker);

            markerUI.image.enabled =
                shouldDisplay;

            if (!shouldDisplay)
                continue;

            markerUI.rectTransform.anchoredPosition =
                WorldToMinimapPosition(
                    marker.transform.position
                );
        }

        if (destroyedMarkers == null)
            return;

        foreach (MinimapMarker marker
                 in destroyedMarkers)
        {
            markers.Remove(marker);
        }
    }

    // ============================================================
    // VISIBILITY
    // ============================================================

    private bool ShouldDisplayMarker(
        MinimapMarker marker)
    {
        switch (marker.MarkerType)
        {
            case MinimapMarkerType.Player:

                return true;


            case MinimapMarkerType.Objective:

                return true;


            case MinimapMarkerType.Enemy:

                return IsEnemyNearby(marker);


            default:

                return false;
        }
    }

    private bool IsEnemyNearby(
        MinimapMarker marker)
    {
        if (player == null)
            return false;

        /*
         * We use wrapped distance here.
         *
         * This means an enemy across the world boundary
         * can still be considered nearby.
         */

        Vector2 delta =
            GetWrappedDelta(
                player.position,
                marker.transform.position
            );

        return delta.sqrMagnitude <=
               enemyRevealRadius *
               enemyRevealRadius;
    }

    // ============================================================
    // WORLD -> MINIMAP
    // ============================================================

    private Vector2 WorldToMinimapPosition(
        Vector2 worldPosition)
    {
        /*
         * Convert the object's world coordinate into
         * a percentage across the level.
         *
         * minX = 0%
         * maxX = 100%
         */

        float normalizedX =
            Mathf.InverseLerp(
                minX,
                maxX,
                worldPosition.x
            );

        float normalizedY =
            Mathf.InverseLerp(
                minY,
                maxY,
                worldPosition.y
            );

        /*
         * Convert that percentage into UI coordinates.
         *
         * The map's center is (0,0).
         */

        float uiX =
            (normalizedX - 0.5f) *
            mapArea.rect.width;

        float uiY =
            (normalizedY - 0.5f) *
            mapArea.rect.height;

        return new Vector2(
            uiX,
            uiY
        );
    }

    // ============================================================
    // WRAPPED WORLD DISTANCE
    // ============================================================

    private Vector2 GetWrappedDelta(
        Vector2 from,
        Vector2 to)
    {
        Vector2 delta =
            to - from;

        /*
         * If the normal distance is more than half the world,
         * going across the wrap boundary is actually shorter.
         */

        if (delta.x > worldWidth * 0.5f)
        {
            delta.x -= worldWidth;
        }
        else if (delta.x < -worldWidth * 0.5f)
        {
            delta.x += worldWidth;
        }

        if (delta.y > worldHeight * 0.5f)
        {
            delta.y -= worldHeight;
        }
        else if (delta.y < -worldHeight * 0.5f)
        {
            delta.y += worldHeight;
        }

        return delta;
    }

    // ============================================================
    // APPEARANCE
    // ============================================================

    private void SetupMarkerAppearance(
        MinimapMarker marker,
        MarkerUI markerUI)
    {
        switch (marker.MarkerType)
        {
            case MinimapMarkerType.Player:

                markerUI.image.sprite =
                    playerMarkerSprite;

                markerUI.rectTransform.sizeDelta =
                    playerMarkerSize;

                break;


            case MinimapMarkerType.Objective:

                markerUI.image.sprite =
                    objectiveMarkerSprite;

                markerUI.rectTransform.sizeDelta =
                    objectiveMarkerSize;

                break;


            case MinimapMarkerType.Enemy:

                markerUI.image.sprite =
                    enemyMarkerSprite;

                markerUI.rectTransform.sizeDelta =
                    enemyMarkerSize;

                break;
        }
    }

    // ============================================================
    // DEBUG
    // ============================================================

    private void OnDrawGizmosSelected()
    {
        if (player == null)
            return;

        Gizmos.DrawWireSphere(
            player.position,
            enemyRevealRadius
        );
    }
}