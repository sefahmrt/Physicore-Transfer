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

        if (other.GetComponentInParent<FirstPersonController>() == null)
        {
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
