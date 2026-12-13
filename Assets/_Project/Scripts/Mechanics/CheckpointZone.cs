using UnityEngine;

public class CheckpointZone : MonoBehaviour
{
    [Tooltip("Oyuncu R tusuna bastiginda dogacagi hedef nokta. Bos ise bu objenin konumu kullanilir.")]
    [SerializeField] private Transform checkpointSpawnPoint;

    private bool activated;

    public void MarkActivatedFromNetwork()
    {
        activated = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (activated || other == null)
        {
            return;
        }

        FirstPersonController player = other.GetComponentInParent<FirstPersonController>();
        if (player == null || !player.IsControlledLocally)
        {
            return;
        }

        LevelFlowController flow = FindAnyObjectByType<LevelFlowController>();
        if (flow != null)
        {
            Transform target = checkpointSpawnPoint != null ? checkpointSpawnPoint : transform;
            int checkpointIndex = flow.GetCheckpointIndex(this);
            activated = true;
            player.NotifyReachedCheckpoint(checkpointIndex, target.position, target.rotation);
        }
    }
}