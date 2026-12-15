using UnityEngine;

[DefaultExecutionOrder(200)]
public class HandFingerPose : MonoBehaviour
{
    private struct FingerBone
    {
        public Transform transform;
        public Quaternion restRotation;
    }

    [Header("References")]
    [SerializeField] private Animator rigAnimator;
    [SerializeField] private bool useCachedRestPose = true;
    [SerializeField] private bool applyRightHand = true;
    [SerializeField] private bool applyLeftHand = true;

    [Header("Right Hand Curl")]
    [SerializeField] private Vector3 rightThumbProximalCurl = new Vector3(20f, 0f, 35f);
    [SerializeField] private Vector3 rightThumbIntermediateCurl = new Vector3(35f, 0f, 15f);
    [SerializeField] private Vector3 rightIndexProximalCurl = new Vector3(40f, 0f, 0f);
    [SerializeField] private Vector3 rightIndexIntermediateCurl = new Vector3(55f, 0f, 0f);
    [SerializeField] private Vector3 rightGripProximalCurl = new Vector3(70f, 0f, 0f);
    [SerializeField] private Vector3 rightGripIntermediateCurl = new Vector3(80f, 0f, 0f);
    [SerializeField] private Vector3 rightGripDistalCurl = new Vector3(45f, 0f, 0f);

    [Header("Left Hand Curl")]
    [SerializeField] private Vector3 leftThumbProximalCurl = new Vector3(20f, 0f, -35f);
    [SerializeField] private Vector3 leftThumbIntermediateCurl = new Vector3(30f, 0f, -15f);
    [SerializeField] private Vector3 leftFingerProximalCurl = new Vector3(55f, 0f, 0f);
    [SerializeField] private Vector3 leftFingerIntermediateCurl = new Vector3(65f, 0f, 0f);
    [SerializeField] private Vector3 leftFingerDistalCurl = new Vector3(40f, 0f, 0f);

    private FingerBone rThumb1, rThumb2, rThumb3;
    private FingerBone rIndex1, rIndex2, rIndex3;
    private FingerBone rMiddle1, rMiddle2, rMiddle3;
    private FingerBone rRing1, rRing2, rRing3;
    private FingerBone rLittle1, rLittle2, rLittle3;

    private FingerBone lThumb1, lThumb2, lThumb3;
    private FingerBone lIndex1, lIndex2, lIndex3;
    private FingerBone lMiddle1, lMiddle2, lMiddle3;
    private FingerBone lRing1, lRing2, lRing3;
    private FingerBone lLittle1, lLittle2, lLittle3;

    private void Awake()
    {
        if (rigAnimator == null)
        {
            rigAnimator = GetComponent<Animator>();
        }

        ResolveAllBones();
    }

    private void LateUpdate()
    {
        if (applyRightHand)
        {
            ApplyBoneCurl(rThumb1, rightThumbProximalCurl);
            ApplyBoneCurl(rThumb2, rightThumbIntermediateCurl);
            ApplyBoneCurl(rThumb3, rightThumbIntermediateCurl * 0.5f);

            ApplyBoneCurl(rIndex1, rightIndexProximalCurl);
            ApplyBoneCurl(rIndex2, rightIndexIntermediateCurl);
            ApplyBoneCurl(rIndex3, rightIndexIntermediateCurl * 0.5f);

            ApplyBoneCurl(rMiddle1, rightGripProximalCurl);
            ApplyBoneCurl(rMiddle2, rightGripIntermediateCurl);
            ApplyBoneCurl(rMiddle3, rightGripDistalCurl);

            ApplyBoneCurl(rRing1, rightGripProximalCurl);
            ApplyBoneCurl(rRing2, rightGripIntermediateCurl);
            ApplyBoneCurl(rRing3, rightGripDistalCurl);

            ApplyBoneCurl(rLittle1, rightGripProximalCurl);
            ApplyBoneCurl(rLittle2, rightGripIntermediateCurl);
            ApplyBoneCurl(rLittle3, rightGripDistalCurl);
        }

        if (applyLeftHand)
        {
            ApplyBoneCurl(lThumb1, leftThumbProximalCurl);
            ApplyBoneCurl(lThumb2, leftThumbIntermediateCurl);
            ApplyBoneCurl(lThumb3, leftThumbIntermediateCurl * 0.5f);

            ApplyBoneCurl(lIndex1, leftFingerProximalCurl);
            ApplyBoneCurl(lIndex2, leftFingerIntermediateCurl);
            ApplyBoneCurl(lIndex3, leftFingerDistalCurl);

            ApplyBoneCurl(lMiddle1, leftFingerProximalCurl);
            ApplyBoneCurl(lMiddle2, leftFingerIntermediateCurl);
            ApplyBoneCurl(lMiddle3, leftFingerDistalCurl);

            ApplyBoneCurl(lRing1, leftFingerProximalCurl);
            ApplyBoneCurl(lRing2, leftFingerIntermediateCurl);
            ApplyBoneCurl(lRing3, leftFingerDistalCurl);

            ApplyBoneCurl(lLittle1, leftFingerProximalCurl);
            ApplyBoneCurl(lLittle2, leftFingerIntermediateCurl);
            ApplyBoneCurl(lLittle3, leftFingerDistalCurl);
        }
    }

    private void ResolveAllBones()
    {
        if (rigAnimator == null)
        {
            return;
        }

        rThumb1 = ResolveBone(HumanBodyBones.RightThumbProximal);
        rThumb2 = ResolveBone(HumanBodyBones.RightThumbIntermediate);
        rThumb3 = ResolveBone(HumanBodyBones.RightThumbDistal);
        rIndex1 = ResolveBone(HumanBodyBones.RightIndexProximal);
        rIndex2 = ResolveBone(HumanBodyBones.RightIndexIntermediate);
        rIndex3 = ResolveBone(HumanBodyBones.RightIndexDistal);
        rMiddle1 = ResolveBone(HumanBodyBones.RightMiddleProximal);
        rMiddle2 = ResolveBone(HumanBodyBones.RightMiddleIntermediate);
        rMiddle3 = ResolveBone(HumanBodyBones.RightMiddleDistal);
        rRing1 = ResolveBone(HumanBodyBones.RightRingProximal);
        rRing2 = ResolveBone(HumanBodyBones.RightRingIntermediate);
        rRing3 = ResolveBone(HumanBodyBones.RightRingDistal);
        rLittle1 = ResolveBone(HumanBodyBones.RightLittleProximal);
        rLittle2 = ResolveBone(HumanBodyBones.RightLittleIntermediate);
        rLittle3 = ResolveBone(HumanBodyBones.RightLittleDistal);

        lThumb1 = ResolveBone(HumanBodyBones.LeftThumbProximal);
        lThumb2 = ResolveBone(HumanBodyBones.LeftThumbIntermediate);
        lThumb3 = ResolveBone(HumanBodyBones.LeftThumbDistal);
        lIndex1 = ResolveBone(HumanBodyBones.LeftIndexProximal);
        lIndex2 = ResolveBone(HumanBodyBones.LeftIndexIntermediate);
        lIndex3 = ResolveBone(HumanBodyBones.LeftIndexDistal);
        lMiddle1 = ResolveBone(HumanBodyBones.LeftMiddleProximal);
        lMiddle2 = ResolveBone(HumanBodyBones.LeftMiddleIntermediate);
        lMiddle3 = ResolveBone(HumanBodyBones.LeftMiddleDistal);
        lRing1 = ResolveBone(HumanBodyBones.LeftRingProximal);
        lRing2 = ResolveBone(HumanBodyBones.LeftRingIntermediate);
        lRing3 = ResolveBone(HumanBodyBones.LeftRingDistal);
        lLittle1 = ResolveBone(HumanBodyBones.LeftLittleProximal);
        lLittle2 = ResolveBone(HumanBodyBones.LeftLittleIntermediate);
        lLittle3 = ResolveBone(HumanBodyBones.LeftLittleDistal);
    }

    private FingerBone ResolveBone(HumanBodyBones bone)
    {
        Transform boneTransform = rigAnimator.GetBoneTransform(bone);
        return new FingerBone
        {
            transform = boneTransform,
            restRotation = boneTransform != null ? boneTransform.localRotation : Quaternion.identity
        };
    }

    private void ApplyBoneCurl(FingerBone bone, Vector3 eulerCurl)
    {
        if (bone.transform == null)
        {
            return;
        }

        Quaternion baseRotation = useCachedRestPose ? bone.restRotation : bone.transform.localRotation;
        bone.transform.localRotation = baseRotation * Quaternion.Euler(eulerCurl);
    }
}
