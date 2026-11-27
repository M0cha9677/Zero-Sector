using UnityEngine;

public class PlayerThrusterEffects : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerController player;

    [Header("Thrusters")]
    [SerializeField] private ParticleSystem[] thrusters;

    private bool wasThrusting;

    private void Awake()
    {
        if (player == null)
        {
            player = GetComponent<PlayerController>();
        }
    }

    private void OnEnable()
    {
        wasThrusting = false;

        StopThrusters(true);
    }

    private void LateUpdate()
    {
        bool isThrusting =
            player != null &&
            player.isActiveAndEnabled &&
            player.IsThrusting;

        // Only change the effect when the thrust state changes.
        if (isThrusting == wasThrusting)
            return;

        if (isThrusting)
        {
            PlayThrusters();
        }
        else
        {
            StopThrusters(false);
        }

        wasThrusting = isThrusting;
    }

    private void PlayThrusters()
    {
        if (thrusters == null)
            return;

        foreach (ParticleSystem thruster in thrusters)
        {
            if (thruster != null)
            {
                thruster.Play(false);
            }
        }
    }

    private void StopThrusters(bool clearParticles)
    {
        if (thrusters == null)
            return;

        ParticleSystemStopBehavior stopBehaviour =
            clearParticles
                ? ParticleSystemStopBehavior.StopEmittingAndClear
                : ParticleSystemStopBehavior.StopEmitting;

        foreach (ParticleSystem thruster in thrusters)
        {
            if (thruster != null)
            {
                thruster.Stop(false, stopBehaviour);
            }
        }
    }

    private void OnDisable()
    {
        StopThrusters(true);
        wasThrusting = false;
    }
}