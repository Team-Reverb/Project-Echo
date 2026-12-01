using UnityEngine;

// Spikes, pits, etc. Deals a fixed hit of damage, then the player's SafeGroundTracker
// sends them back to the last solid ground. Works on a normal collider or a spike tilemap.
// (Keep HazardZone for damage-over-time areas.)
[RequireComponent(typeof(Collider2D))]
public class SpikeHazard : MonoBehaviour
{
    [SerializeField] private float damage = 20f;

    // Sets the collider to trigger automatically when the script is first added
    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // Only the player's solid body counts. Child trigger colliders (like the
        // InteractionDetector's range) would otherwise set the spikes off from far away.
        if (other.isTrigger) return;

        SafeGroundTracker tracker = other.GetComponentInParent<SafeGroundTracker>();
        if (tracker != null)
        {
            tracker.HitHazard(damage);
        }
    }
}