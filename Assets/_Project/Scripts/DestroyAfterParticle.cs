using System.Collections;
using UnityEngine;

public class DestroyAfterParticle : MonoBehaviour
{
    private ParticleSystem[] particles;

    private void Awake()
    {
        // Retrieve all child particle systems.
        particles = GetComponentsInChildren<ParticleSystem>();
    }

    private IEnumerator Start()
    {
        // Start every particle system.
        foreach (ParticleSystem particle in particles)
        {
            particle.Play(false);
        }

        yield return null;

        // Wait until all particle systems have finished.
        while (ParticlesAreAlive())
        {
            yield return null;
        }

        Destroy(gameObject);
    }

    private bool ParticlesAreAlive()
    {
        foreach (ParticleSystem particle in particles)
        {
            if (particle != null && particle.IsAlive(false))
            {
                return true;
            }
        }

        return false;
    }
}