using UnityEngine;

public class PitRespawnZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other == null)
        {
            return;
        }

        if (other.TryGetComponent(out FirstPersonController _))
        {
            LevelFlowController flow = FindAnyObjectByType<LevelFlowController>();
            if (flow != null)
            {
                flow.RespawnPlayer();
            }
            return;
        }

        RespawnableObject respawnable = other.GetComponentInParent<RespawnableObject>();
        if (respawnable != null)
        {
            respawnable.Respawn();
        }
    }
}
