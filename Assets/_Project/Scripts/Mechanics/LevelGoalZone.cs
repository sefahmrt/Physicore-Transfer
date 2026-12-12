using Unity.Netcode;
using UnityEngine;

public class LevelGoalZone : MonoBehaviour
{
    private bool triggered;

    private void OnTriggerEnter(Collider other)
    {
        if (triggered || other == null)
        {
            return;
        }

        FirstPersonController player = other.GetComponentInParent<FirstPersonController>();
        if (player == null)
        {
            return;
        }

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            if (!player.IsOwner)
            {
                return;
            }

            triggered = true;
            player.NotifyReachedGoalZone();
            return;
        }

        triggered = true;
        LevelFlowController flow = FindAnyObjectByType<LevelFlowController>();
        if (flow != null)
        {
            flow.CompleteLevel();
        }
    }
}
