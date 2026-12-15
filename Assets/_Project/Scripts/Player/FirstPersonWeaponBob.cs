using UnityEngine;

[DefaultExecutionOrder(50)]
public class FirstPersonWeaponBob : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FirstPersonController playerController;
    [SerializeField] private bool respectHeadBobSetting = true;

    [Header("Walk Bob")]
    [SerializeField] private float walkBobFrequency = 9.5f;
    [SerializeField] private float walkBobAmplitudeX = 0.012f;
    [SerializeField] private float walkBobAmplitudeY = 0.010f;
    [SerializeField] private float walkRollAngle = 1.1f;

    [Header("Sprint Bob")]
    [SerializeField] private float sprintBobFrequency = 13.5f;
    [SerializeField] private float sprintBobAmplitudeX = 0.020f;
    [SerializeField] private float sprintBobAmplitudeY = 0.016f;
    [SerializeField] private float sprintRollAngle = 2.0f;

    [Header("Idle Breathing")]
    [SerializeField] private float idleBreathFrequency = 1.6f;
    [SerializeField] private float idleBreathAmplitudeY = 0.0025f;

    [Header("Transitions")]
    [SerializeField] private float positionSmoothSpeed = 10f;
    [SerializeField] private float rotationSmoothSpeed = 10f;
    [SerializeField] private float minMoveSpeed = 0.25f;

    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;
    private float bobTimer;
    private float idleTimer;

    private void Awake()
    {
        initialLocalPosition = transform.localPosition;
        initialLocalRotation = transform.localRotation;
        if (playerController == null)
        {
            playerController = GetComponentInParent<FirstPersonController>();
        }
    }

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f || playerController == null)
        {
            return;
        }

        float dt = Time.deltaTime;
        Vector3 targetPosition = initialLocalPosition;
        Quaternion targetRotation = initialLocalRotation;

        bool headBobAllowed = !respectHeadBobSetting || SettingsManager.HeadBobEnabled;
        if (headBobAllowed)
        {
            Vector3 vel = playerController.CurrentVelocity;
            float horizontalSpeed = new Vector3(vel.x, 0f, vel.z).magnitude;
            bool isGrounded = playerController.IsGrounded;
            bool isSwimming = playerController.IsSwimming;

            if (isGrounded && !isSwimming && horizontalSpeed >= minMoveSpeed)
            {
                bool isSprinting = playerController.IsSprinting;
                float frequency = isSprinting ? sprintBobFrequency : walkBobFrequency;
                float amplitudeX = isSprinting ? sprintBobAmplitudeX : walkBobAmplitudeX;
                float amplitudeY = isSprinting ? sprintBobAmplitudeY : walkBobAmplitudeY;
                float rollAngle = isSprinting ? sprintRollAngle : walkRollAngle;

                float referenceSpeed = isSprinting ? 8f : 5f;
                float speedScale = Mathf.Clamp01(horizontalSpeed / referenceSpeed);

                bobTimer += dt * frequency;

                float offsetX = Mathf.Cos(bobTimer * 0.5f) * amplitudeX * speedScale;
                float offsetY = -Mathf.Abs(Mathf.Sin(bobTimer * 0.5f)) * amplitudeY * speedScale;
                float targetRoll = Mathf.Cos(bobTimer * 0.5f) * -rollAngle * speedScale;

                targetPosition = initialLocalPosition + new Vector3(offsetX, offsetY, 0f);
                targetRotation = initialLocalRotation * Quaternion.Euler(0f, 0f, targetRoll);
            }
            else if (isGrounded && !isSwimming)
            {
                idleTimer += dt * idleBreathFrequency;
                float breathOffsetY = Mathf.Sin(idleTimer) * idleBreathAmplitudeY;
                targetPosition = initialLocalPosition + new Vector3(0f, breathOffsetY, 0f);
            }
        }

        float posBlend = 1f - Mathf.Exp(-positionSmoothSpeed * dt);
        float rotBlend = 1f - Mathf.Exp(-rotationSmoothSpeed * dt);

        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPosition, posBlend);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, rotBlend);
    }
}
