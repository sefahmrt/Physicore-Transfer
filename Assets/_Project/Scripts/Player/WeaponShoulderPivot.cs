using UnityEngine;

[DefaultExecutionOrder(50)]
public class WeaponShoulderPivot : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraHolder;
    [SerializeField] private Animator characterAnimator;
    [SerializeField] private Transform rightHandGrip;

    [Header("Pitch Follow")]
    [SerializeField] private float minPitch = -60f;
    [SerializeField] private float maxPitch = 60f;
    [SerializeField] private float followSpeed = 35f;
    [SerializeField] private float upwardBackwardOffset = 0.08f;
    [SerializeField] private float downwardForwardOffset = 0.06f;

    [Header("Hand Reach Clamp")]
    [SerializeField] private float allowedHandGap = 0.005f;
    [SerializeField] private float maxHandPullDistance = 0.22f;

    private Transform rightHandBone;
    private Vector3 initialLocalPosition;
    private Vector3 baseLocalPosition;

    private void Awake()
    {
        initialLocalPosition = transform.localPosition;
        baseLocalPosition = initialLocalPosition;

        if (characterAnimator != null)
        {
            rightHandBone = characterAnimator.GetBoneTransform(HumanBodyBones.RightHand);
        }
    }

    private void Update()
    {
        if (cameraHolder == null)
        {
            return;
        }

        float rawPitch = NormalizeAngle(cameraHolder.localEulerAngles.x);
        float clampedPitch = Mathf.Clamp(rawPitch, minPitch, maxPitch);
        Quaternion targetRotation = Quaternion.Euler(clampedPitch, 0f, 0f);

        float blend = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, blend);

        float zOffset = 0f;
        if (clampedPitch < 0f && minPitch < 0f)
        {
            float upRatio = clampedPitch / minPitch;
            zOffset = -upRatio * upwardBackwardOffset;
        }
        else if (clampedPitch > 0f && maxPitch > 0f)
        {
            float downRatio = clampedPitch / maxPitch;
            zOffset = downRatio * downwardForwardOffset;
        }

        Vector3 targetPosition = initialLocalPosition + new Vector3(0f, 0f, zOffset);
        baseLocalPosition = Vector3.Lerp(baseLocalPosition, targetPosition, blend);
        transform.localPosition = baseLocalPosition;
    }

    private void LateUpdate()
    {
        if (rightHandBone == null || rightHandGrip == null)
        {
            return;
        }

        Vector3 gripToHand = rightHandBone.position - rightHandGrip.position;
        float distance = gripToHand.magnitude;

        if (distance <= allowedHandGap)
        {
            return;
        }

        float pullAmount = Mathf.Min(distance - allowedHandGap, maxHandPullDistance);
        transform.position += gripToHand.normalized * pullAmount;
    }

    private float NormalizeAngle(float angle)
    {
        if (angle > 180f)
        {
            angle -= 360f;
        }

        return angle;
    }
}