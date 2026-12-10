using UnityEngine;

public class CheckpointZone : MonoBehaviour
{
    [Tooltip("Oyuncu R tusuna bastiginda dogacagi hedef nokta. Bos ise bu objenin konumu kullanilir.")]
    [SerializeField] private Transform checkpointSpawnPoint;

    private bool activated;

    private void OnTriggerEnter(Collider other)
    {
        if (activated || other == null)
        {
            return;
        }

        if (other.GetComponentInParent<FirstPersonController>() == null)
        {
            return;
        }

        LevelFlowController flow = FindAnyObjectByType<LevelFlowController>();
        if (flow != null)
        {
            Transform target = checkpointSpawnPoint != null ? checkpointSpawnPoint : transform;
            flow.SetCheckpoint(target.position, target.rotation);
            activated = true;
            AudioManager.Play(SfxId.Checkpoint);
        }
    }
}