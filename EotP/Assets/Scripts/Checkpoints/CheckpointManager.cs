using UnityEngine;

public class CheckpointManager : MonoBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    public event System.Action PlayerRespawned;

    [Header("References")]
    [SerializeField] private PlayerController player;

    private Checkpoint currentCheckpoint;
    private Vector3 respawnPosition;
    private Rigidbody2D playerRb;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (player == null)
        {
            Debug.LogWarning("CheckpointManager: Player is not assigned.");
            return;
        }

        playerRb = player.GetComponent<Rigidbody2D>();

        // Before any checkpoint is lit, respawn where the player started
        respawnPosition = player.transform.position;
    }

    // SaveManager fires PlayerRestored when Continue / New Game loads this level
    void OnEnable()
    {
        if (SaveManager.Instance != null) SaveManager.Instance.PlayerRestored += RestoreFromSave;
    }

    void OnDisable()
    {
        if (SaveManager.Instance != null) SaveManager.Instance.PlayerRestored -= RestoreFromSave;
    }

    void Update()
    {
        if (player != null && player.CurrentHealth <= 0f)
        {
            Respawn();
        }
    }

    public void ActivateCheckpoint(Checkpoint checkpoint, PlayerController activatingPlayer)
    {
        SetCurrentCheckpoint(checkpoint);

        // Resting refills health, like a bonfire
        activatingPlayer.Heal(activatingPlayer.MaxHealth);
        Debug.Log("Checkpoint activated: " + checkpoint.name);

        // Autosave on rest
        if (SaveManager.Instance != null) SaveManager.Instance.RestAtCheckpoint(checkpoint.SaveId);
    }

    // Loading a save: light the saved checkpoint and put the player there.
    // No heal and no save here, since nothing changed.
    void RestoreFromSave(GameObject checkpointObject)
    {
        if (checkpointObject == null) return; // no checkpoint yet, so stay at the level start

        if (!checkpointObject.TryGetComponent(out Checkpoint checkpoint))
        {
            Debug.LogWarning("CheckpointManager: Saved ID belongs to an object without a Checkpoint.", checkpointObject);
            return;
        }

        SetCurrentCheckpoint(checkpoint);
        MovePlayer(respawnPosition);
    }

    void SetCurrentCheckpoint(Checkpoint checkpoint)
    {
        // Only one checkpoint is lit at a time
        if (currentCheckpoint != null && currentCheckpoint != checkpoint)
        {
            currentCheckpoint.SetActiveState(false);
        }

        currentCheckpoint = checkpoint;
        currentCheckpoint.SetActiveState(true);
        respawnPosition = checkpoint.RespawnPosition;
    }

    void Respawn()
    {
        MovePlayer(respawnPosition);
        player.Heal(player.MaxHealth);
        PlayerRespawned?.Invoke();
    }

    void MovePlayer(Vector3 position)
    {
        if (player == null) return;

        if (playerRb != null)
        {
            playerRb.linearVelocity = Vector2.zero;
            playerRb.position = position;
        }
        player.transform.position = position;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}