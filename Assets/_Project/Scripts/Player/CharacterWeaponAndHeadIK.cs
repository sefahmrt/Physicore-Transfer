using UnityEngine;

[RequireComponent(typeof(Animator))]
public class CharacterWeaponAndHeadIK : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Transform rightHandGrip;
    [SerializeField] private Transform leftHandGrip;
    [SerializeField] private Transform rightElbowHint;
    [SerializeField] private Transform leftElbowHint;

    [Header("Head Look Settings")]
    [SerializeField] [Range(0f, 1f)] private float lookWeight = 1f;
    [SerializeField] [Range(0f, 1f)] private float bodyLookWeight = 0.25f;
    [SerializeField] [Range(0f, 1f)] private float headLookWeight = 1f;
    [SerializeField] [Range(0f, 1f)] private float clampWeight = 0.3f;
    [SerializeField] private float lookAheadDistance = 15f;

    [Header("Hand IK Settings")]
    [SerializeField] [Range(0f, 1f)] private float rightHandWeight = 1f;
    [SerializeField] [Range(0f, 1f)] private float leftHandWeight = 1f;
    [SerializeField] [Range(0f, 1f)] private float elbowHintWeight = 0.5f;
    [SerializeField] private float ikBlendSpeed = 12f;

    private Animator characterAnimator;
    private float currentRightHandWeight;
    private float currentLeftHandWeight;
    private bool isHoldingWeapon = true;

    private void Awake()
    {
        characterAnimator = GetComponent<Animator>();
    }

    public void SetWeaponHoldingState(bool holding)
    {
        isHoldingWeapon = holding;
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (characterAnimator == null)
        {
            return;
        }

        ApplyHeadLookIK();
        ApplyHandIK();
    }

    private void ApplyHeadLookIK()
    {
        if (cameraTransform == null)
        {
            characterAnimator.SetLookAtWeight(0f);
            return;
        }

        Vector3 lookTarget = cameraTransform.position + cameraTransform.forward * lookAheadDistance;
        characterAnimator.SetLookAtWeight(lookWeight, bodyLookWeight, headLookWeight, 0f, clampWeight);
        characterAnimator.SetLookAtPosition(lookTarget);
    }

    private void ApplyHandIK()
    {
        float targetRightWeight = isHoldingWeapon && rightHandGrip != null ? rightHandWeight : 0f;
        float targetLeftWeight = isHoldingWeapon && leftHandGrip != null ? leftHandWeight : 0f;

        currentRightHandWeight = Mathf.MoveTowards(currentRightHandWeight, targetRightWeight, ikBlendSpeed * Time.deltaTime);
        currentLeftHandWeight = Mathf.MoveTowards(currentLeftHandWeight, targetLeftWeight, ikBlendSpeed * Time.deltaTime);

        characterAnimator.SetIKPositionWeight(AvatarIKGoal.RightHand, currentRightHandWeight);
        characterAnimator.SetIKRotationWeight(AvatarIKGoal.RightHand, currentRightHandWeight);

        if (rightHandGrip != null)
        {
            characterAnimator.SetIKPosition(AvatarIKGoal.RightHand, rightHandGrip.position);
            characterAnimator.SetIKRotation(AvatarIKGoal.RightHand, rightHandGrip.rotation);
        }

        if (rightElbowHint != null && currentRightHandWeight > 0.01f)
        {
            characterAnimator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, currentRightHandWeight * elbowHintWeight);
            characterAnimator.SetIKHintPosition(AvatarIKHint.RightElbow, rightElbowHint.position);
        }
        else
        {
            characterAnimator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
        }

        characterAnimator.SetIKPositionWeight(AvatarIKGoal.LeftHand, currentLeftHandWeight);
        characterAnimator.SetIKRotationWeight(AvatarIKGoal.LeftHand, currentLeftHandWeight);

        if (leftHandGrip != null)
        {
            characterAnimator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandGrip.position);
            characterAnimator.SetIKRotation(AvatarIKGoal.LeftHand, leftHandGrip.rotation);
        }

        if (leftElbowHint != null && currentLeftHandWeight > 0.01f)
        {
            characterAnimator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, currentLeftHandWeight * elbowHintWeight);
            characterAnimator.SetIKHintPosition(AvatarIKHint.LeftElbow, leftElbowHint.position);
        }
        else
        {
            characterAnimator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
        }
    }
}