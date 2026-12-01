using System.Collections;
using UnityEngine;

// Put this on the player.
// Remembers the last spot the player stood fully on solid ground, and sends them back there
// when they hit a spike (Hollow Knight style). Fragile platforms and ledge edges never count as safe.
[RequireComponent(typeof(PlayerController))]
public class SafeGroundTracker : MonoBehaviour
{
    [Header("Safe Ground")]
    [SerializeField] private string groundTag = "Ground";
    [Tooltip("How far below the feet to look for ground.")]
    [SerializeField] private float checkDepth = 0.1f;
    [Tooltip("How far in from each side of the collider the two foot checks sit.")]
    [SerializeField] private float footInset = 0.05f;

    [Header("Hazard Return")]
    [Tooltip("Freeze on hit before the fade starts.")]
    [SerializeField] private float hitPause = 0.15f;
    [SerializeField] private float fadeOutTime = 0.2f;
    [Tooltip("Time spent fully black at the safe spot.")]
    [SerializeField] private float holdTime = 0.1f;
    [SerializeField] private float fadeInTime = 0.2f;
    [Tooltip("Optional. CanvasGroup on a full-screen black UI Image. Leave empty for no fade.")]
    [SerializeField] private CanvasGroup screenFade;

    private PlayerController player;
    private Rigidbody2D rb;
    private Collider2D col;
    private Vector2 lastSafePosition;
    private bool returning;

    public bool IsReturning => returning;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
    }

    void Start()
    {
        lastSafePosition = rb.position;
        if (screenFade != null) screenFade.alpha = 0f;

        // Start (not Awake) so CheckpointManager.Instance is already set
        if (CheckpointManager.Instance != null)
            CheckpointManager.Instance.PlayerRespawned += OnRespawned;
    }

    void OnDestroy()
    {
        if (CheckpointManager.Instance != null)
            CheckpointManager.Instance.PlayerRespawned -= OnRespawned;
    }

    // Safe = not moving up, and BOTH sides of the feet are on solid, non-fragile ground.
    // Checking both sides means a spot half hanging off a ledge never counts.
    void FixedUpdate()
    {
        if (returning || rb.linearVelocity.y > 0.1f) return;

        Bounds bounds = col.bounds;
        float y = bounds.min.y - checkDepth / 2f;
        Vector2 leftFoot = new Vector2(bounds.min.x + footInset, y);
        Vector2 rightFoot = new Vector2(bounds.max.x - footInset, y);

        if (IsSolidGround(leftFoot) && IsSolidGround(rightFoot))
            lastSafePosition = rb.position;
    }

    bool IsSolidGround(Vector2 point)
    {
        Vector2 size = new Vector2(footInset, checkDepth);
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(point, size, 0f))
        {
            if (hit.isTrigger || !hit.CompareTag(groundTag)) continue;
            if (hit.GetComponent<FragilePlatforms>() != null) continue; // the Temporary tilemap
            return true;
        }
        return false;
    }

    // Called by SpikeHazard
    public void HitHazard(float damage)
    {
        if (returning) return;

        player.TakeDamage(damage);

        // Spikes killed the player: let CheckpointManager respawn them at the checkpoint instead
        if (player.CurrentHealth <= 0f) return;

        StartCoroutine(ReturnToSafeGround());
    }

    IEnumerator ReturnToSafeGround()
    {
        returning = true;
        player.SetInputEnabled(false);
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false; // freeze in place, and enemies can't hit you during the fade

        yield return new WaitForSeconds(hitPause);
        yield return Fade(0f, 1f, fadeOutTime);

        transform.position = lastSafePosition;
        rb.simulated = true;
        rb.position = lastSafePosition;
        rb.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(holdTime);
        yield return Fade(1f, 0f, fadeInTime);

        player.SetInputEnabled(true);
        returning = false;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        if (screenFade == null || duration <= 0f) yield break;

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            screenFade.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        screenFade.alpha = to;
    }

    // Died to something else mid-return (or any normal death): clean up and start fresh at the checkpoint
    void OnRespawned()
    {
        if (returning)
        {
            StopAllCoroutines();
            rb.simulated = true;
            if (screenFade != null) screenFade.alpha = 0f;
            player.SetInputEnabled(true);
            returning = false;
        }
        lastSafePosition = rb.position;
    }

    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(lastSafePosition, 0.25f);
    }
}