using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PlanetHazard2D : MonoBehaviour
{
    [Header("Damage")]
    [Tooltip("Set very high if touching the planet should instantly kill the player.")]
    [SerializeField] private int collisionDamage = 999999;


    private void Awake()
    {
        Collider2D planetCollider =
            GetComponent<Collider2D>();

        planetCollider.isTrigger = true;
    }


    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
            return;


        playerHealth.TakeDamage(
            collisionDamage
        );
    }
}