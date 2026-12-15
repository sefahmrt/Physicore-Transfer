using UnityEngine;

[DefaultExecutionOrder(150)]
public class ThirdPersonAimAndGripIK : MonoBehaviour
{
    private const float MinimumBoneLength = 0.05f;
    private const float ReachMargin = 0.001f;
    private const float DegenerateSqrMagnitude = 1e-6f;

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private Transform pitchSource;
    [SerializeField] private Transform aimAnchor;
    [SerializeField] private Transform rightElbowHint;
    [SerializeField] private Transform leftElbowHint;
    [SerializeField] private Transform worldWeaponLeftHandGrip;

    [Header("Hand Rotation Offsets")]
    [SerializeField] private Vector3 rightHandRotationOffset;
    [SerializeField] private Vector3 leftHandRotationOffset;

    [Header("Pitch Distribution")]
    [SerializeField] private float spinePitchWeight = 0.20f;
    [SerializeField] private float chestPitchWeight = 0.40f;
    [SerializeField] private float headPitchWeight = 0.40f;
    [SerializeField] private float aimAnchorExtraPitchWeight = 0.40f;
    [SerializeField] private float maxPitchDegrees = 75f;

    [Header("Arm Twist")]
    [SerializeField] private float rightArmPoleTwistOffset;
    [SerializeField] private float leftArmPoleTwistOffset;

    [Header("Testing / Override")]
    [SerializeField] private bool useOverridePitch;
    [SerializeField] private float overridePitchDegrees;

    private Transform spineBone;
    private Transform chestBone;
    private Transform upperChestBone;
    private Transform neckBone;
    private Transform headBone;

    private Transform rightUpperArm;
    private Transform rightLowerArm;
    private Transform rightHand;

    private Transform leftUpperArm;
    private Transform leftLowerArm;
    private Transform leftHand;

    private Quaternion aimAnchorRestLocalRotation = Quaternion.identity;
    private bool hasAimAnchorRest;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        ResolveBones();
        CacheAimAnchorRest();
    }

    private void LateUpdate()
    {
        if (animator == null)
        {
            return;
        }

        float pitch = ReadClampedPitch();
        Vector3 pitchAxis = transform.right;

        ApplyTorsoAndHeadPitch(pitch, pitchAxis);
        ApplyAimAnchorPitch(pitch, pitchAxis);

        if (aimAnchor != null)
        {
            SolveArm(rightUpperArm, rightLowerArm, rightHand, aimAnchor, rightElbowHint, rightHandRotationOffset, rightArmPoleTwistOffset);
        }

        if (worldWeaponLeftHandGrip != null)
        {
            SolveArm(leftUpperArm, leftLowerArm, leftHand, worldWeaponLeftHandGrip, leftElbowHint, leftHandRotationOffset, leftArmPoleTwistOffset);
        }
    }

    private void ResolveBones()
    {
        if (animator == null)
        {
            return;
        }

        spineBone = animator.GetBoneTransform(HumanBodyBones.Spine);
        chestBone = animator.GetBoneTransform(HumanBodyBones.Chest);
        if (chestBone == null && spineBone != null)
        {
            chestBone = spineBone.Find("Chest");
        }
        upperChestBone = animator.GetBoneTransform(HumanBodyBones.UpperChest);
        neckBone = animator.GetBoneTransform(HumanBodyBones.Neck);
        headBone = animator.GetBoneTransform(HumanBodyBones.Head);

        rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        rightLowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);

        leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        leftLowerArm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
    }

    private void CacheAimAnchorRest()
    {
        if (aimAnchor != null)
        {
            aimAnchorRestLocalRotation = aimAnchor.localRotation;
            hasAimAnchorRest = true;
        }
    }

    private float ReadClampedPitch()
    {
        float rawPitch = 0f;
        if (useOverridePitch)
        {
            rawPitch = overridePitchDegrees;
        }
        else if (pitchSource != null)
        {
            rawPitch = pitchSource.localEulerAngles.x;
        }

        if (rawPitch > 180f)
        {
            rawPitch -= 360f;
        }

        return Mathf.Clamp(rawPitch, -maxPitchDegrees, maxPitchDegrees);
    }

    private void ApplyTorsoAndHeadPitch(float pitch, Vector3 pitchAxis)
    {
        ApplyWorldPitch(spineBone, pitch * spinePitchWeight, pitchAxis);

        if (upperChestBone != null)
        {
            ApplyWorldPitch(chestBone, pitch * (chestPitchWeight * 0.5f), pitchAxis);
            ApplyWorldPitch(upperChestBone, pitch * (chestPitchWeight * 0.5f), pitchAxis);
        }
        else
        {
            ApplyWorldPitch(chestBone, pitch * chestPitchWeight, pitchAxis);
        }

        if (neckBone != null)
        {
            ApplyWorldPitch(neckBone, pitch * (headPitchWeight * 0.35f), pitchAxis);
            ApplyWorldPitch(headBone, pitch * (headPitchWeight * 0.65f), pitchAxis);
        }
        else
        {
            ApplyWorldPitch(headBone, pitch * headPitchWeight, pitchAxis);
        }
    }

    private void ApplyAimAnchorPitch(float pitch, Vector3 pitchAxis)
    {
        if (aimAnchor == null)
        {
            return;
        }

        if (!hasAimAnchorRest)
        {
            CacheAimAnchorRest();
        }

        aimAnchor.localRotation = aimAnchorRestLocalRotation;
        float extraPitch = pitch * aimAnchorExtraPitchWeight;
        if (Mathf.Abs(extraPitch) > 0.0001f)
        {
            aimAnchor.rotation = Quaternion.AngleAxis(extraPitch, pitchAxis) * aimAnchor.rotation;
        }
    }

    private static void ApplyWorldPitch(Transform bone, float angleDegrees, Vector3 axis)
    {
        if (bone == null || Mathf.Abs(angleDegrees) <= 0.0001f)
        {
            return;
        }

        bone.rotation = Quaternion.AngleAxis(angleDegrees, axis) * bone.rotation;
    }

    private void SolveArm(
        Transform upperArm,
        Transform lowerArm,
        Transform hand,
        Transform target,
        Transform elbowHint,
        Vector3 handRotationOffset,
        float poleTwistOffset)
    {
        if (upperArm == null || lowerArm == null || hand == null || target == null)
        {
            return;
        }

        float upperLength = Mathf.Max(MinimumBoneLength, Vector3.Distance(upperArm.position, lowerArm.position));
        float lowerLength = Mathf.Max(MinimumBoneLength, Vector3.Distance(lowerArm.position, hand.position));

        Vector3 rootPosition = upperArm.position;
        Vector3 toTarget = target.position - rootPosition;
        float rawDistance = toTarget.magnitude;
        Vector3 targetDirection = rawDistance > ReachMargin ? toTarget / rawDistance : transform.forward;

        float minimumReach = Mathf.Abs(upperLength - lowerLength) + ReachMargin;
        float maximumReach = upperLength + lowerLength - ReachMargin;
        float reach = Mathf.Clamp(rawDistance, minimumReach, Mathf.Max(minimumReach, maximumReach));
        Vector3 clampedTargetPosition = rootPosition + targetDirection * reach;

        float cosAngle = Mathf.Clamp((upperLength * upperLength + reach * reach - lowerLength * lowerLength) / (2f * upperLength * reach), -1f, 1f);
        float sinAngle = Mathf.Sqrt(1f - cosAngle * cosAngle);

        Vector3 bendDirection = ResolveBendDirection(rootPosition, targetDirection, elbowHint);
        Vector3 elbowPosition = rootPosition + targetDirection * (upperLength * cosAngle) + bendDirection * (upperLength * sinAngle);

        Quaternion upperAlignment = Quaternion.FromToRotation(lowerArm.position - rootPosition, elbowPosition - rootPosition);
        upperArm.rotation = upperAlignment * upperArm.rotation;

        if (Mathf.Abs(poleTwistOffset) > 0.0001f)
        {
            Vector3 upperAxis = (elbowPosition - rootPosition).normalized;
            upperArm.rotation = Quaternion.AngleAxis(poleTwistOffset, upperAxis) * upperArm.rotation;
        }

        Vector3 lowerPosition = lowerArm.position;
        Quaternion lowerAlignment = Quaternion.FromToRotation(hand.position - lowerPosition, clampedTargetPosition - lowerPosition);
        lowerArm.rotation = lowerAlignment * lowerArm.rotation;

        hand.rotation = target.rotation * Quaternion.Euler(handRotationOffset);
    }

    private Vector3 ResolveBendDirection(Vector3 rootPosition, Vector3 targetDirection, Transform elbowHint)
    {
        if (elbowHint != null)
        {
            Vector3 projectedHint = Vector3.ProjectOnPlane(elbowHint.position - rootPosition, targetDirection);
            if (projectedHint.sqrMagnitude > DegenerateSqrMagnitude)
            {
                return projectedHint.normalized;
            }
        }

        Vector3 downFallback = Vector3.ProjectOnPlane(-transform.up, targetDirection);
        if (downFallback.sqrMagnitude > DegenerateSqrMagnitude)
        {
            return downFallback.normalized;
        }

        return Vector3.ProjectOnPlane(transform.right, targetDirection).normalized;
    }
}
