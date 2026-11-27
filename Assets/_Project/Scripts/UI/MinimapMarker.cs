using UnityEngine;

public enum MinimapMarkerType
{
    Player,
    Objective,
    Enemy
}

public class MinimapMarker : MonoBehaviour
{
    [SerializeField]
    private MinimapMarkerType markerType;

    public MinimapMarkerType MarkerType
    {
        get
        {
            return markerType;
        }
    }

    private void Start()
    {
        if (MinimapManager.Instance != null)
        {
            MinimapManager.Instance.RegisterMarker(
                this
            );
        }
    }

    private void OnDestroy()
    {
        if (MinimapManager.Instance != null)
        {
            MinimapManager.Instance.UnregisterMarker(
                this
            );
        }
    }
}