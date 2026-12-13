using UnityEngine;

public class PitRespawnZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other == null)
        {
            return;
        }

        if (other.TryGetComponent(out FirstPersonController player))
        {
            if (player.IsControlledLocally)
            {
                LevelFlowController flow = FindAnyObjectByType<LevelFlowController>();
                if (flow != null)
                {
                    flow.RespawnPlayer();
                    AudioManager.Play(SfxId.Respawn);
                }
            }
            return;
        }

        RespawnableObject respawnable = other.GetComponentInParent<RespawnableObject>();
        if (respawnable != null)
        {
            respawnable.Respawn();
            AudioManager.Play(SfxId.Respawn);
        }
    }
}
