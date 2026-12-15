using UnityEngine;

public class CameraHeadFollow : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator characterAnimator;

    [Header("Head Follow Settings")]
    [SerializeField] private bool alwaysFollowHead = false;
    [SerializeField] private float startFollowPitch = 5f;
    [SerializeField] private float fullFollowPitch = 35f;
    [SerializeField] private Vector3 eyeOffsetFromHead = new Vector3(0f, 0.1f, 0.16f);
    [SerializeField] private float positionSmoothSpeed = 20f;

    private Transform headBone;
    private Vector3 initialLocalPosition;

    private void Awake()
    {
        initialLocalPosition = transform.localPosition;

        if (characterAnimator != null)
        {
            headBone = characterAnimator.GetBoneTransform(HumanBodyBones.Head);
        }
    }

    private void LateUpdate()
    {
        if (headBone == null)
        {
            return;
        }

        Transform parentTransform = transform.parent;
        if (parentTransform == null)
        {
            return;
        }

        float followWeight = CalculateFollowWeight();
        Vector3 headLocalPosition = parentTransform.InverseTransformPoint(headBone.position);
        Vector3 headTargetLocalPosition = headLocalPosition + eyeOffsetFromHead;
        Vector3 desiredLocalPosition = Vector3.Lerp(initialLocalPosition, headTargetLocalPosition, followWeight);

        float blend = 1f - Mathf.Exp(-positionSmoothSpeed * Time.deltaTime);
        transform.localPosition = Vector3.Lerp(transform.localPosition, desiredLocalPosition, blend);
    }

    private float CalculateFollowWeight()
    {
        if (alwaysFollowHead)
        {
            return 1f;
        }

        float pitch = NormalizeAngle(transform.localEulerAngles.x);
        if (pitch <= startFollowPitch)
        {
            return 0f;
        }

        if (fullFollowPitch <= startFollowPitch)
        {
            return 1f;
        }

        return Mathf.Clamp01((pitch - startFollowPitch) / (fullFollowPitch - startFollowPitch));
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