using UnityEngine;

public class TutorialZoneTrigger : MonoBehaviour
{
    [Tooltip("Tetiklendikten sonra bu alan tekrar calismasin.")]
    [SerializeField] private bool oneShot = true;

    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered && oneShot)
        {
            return;
        }

        if (!other.CompareTag("Player") && other.GetComponent<FirstPersonController>() == null)
        {
            return;
        }

        TutorialPanelController tutorial = FindAnyObjectByType<TutorialPanelController>();
        if (tutorial != null && tutorial.TryCompleteManualStep(this))
        {
            hasTriggered = true;
        }
    }
}