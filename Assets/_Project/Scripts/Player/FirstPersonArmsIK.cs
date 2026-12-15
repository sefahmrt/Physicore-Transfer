using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(100)]
public class FirstPersonArmsIK : MonoBehaviour
{
    private const float MinimumBoneLength = 0.05f;
    private const float ReachMargin = 0.001f;
    private const float DegenerateSqrMagnitude = 1e-6f;

    private sealed class ArmChain
    {
        public Transform shoulder;
        public Transform upperArm;
        public Transform lowerArm;
        public Transform hand;
        public Vector3 shoulderRestPosition;
        public Quaternion shoulderRestRotation;
        public Vector3 upperArmRestPosition;
        public Quaternion upperArmRestRotation;
        public Vector3 lowerArmRestPosition;
        public Quaternion lowerArmRestRotation;
        public Vector3 handRestPosition;
        public Quaternion handRestRotation;
        public float upperArmLength;
        public float lowerArmLength;

        public bool IsValid => upperArm != null && lowerArm != null && hand != null;
    }

    [Header("References")]
    [SerializeField] private Animator rigAnimator;
    [SerializeField] private SkinnedMeshRenderer sourceBodyRenderer;

    [Header("Bone Overrides")]
    [SerializeField] private Transform rightShoulder;
    [SerializeField] private Transform rightUpperArm;
    [SerializeField] private Transform rightLowerArm;
    [SerializeField] private Transform rightHand;
    [SerializeField] private Transform leftShoulder;
    [SerializeField] private Transform leftUpperArm;
    [SerializeField] private Transform leftLowerArm;
    [SerializeField] private Transform leftHand;

    [Header("Targets")]
    [SerializeField] private Transform rightHandGrip;
    [SerializeField] private Transform leftHandGrip;
    [SerializeField] private Transform rightElbowHint;
    [SerializeField] private Transform leftElbowHint;

    [Header("Visible Arms")]
    [SerializeField] private bool showRightArm = true;
    [SerializeField] private bool showLeftArm = true;
    [SerializeField] private bool includeShoulder = false;
    [SerializeField] [Range(0.1f, 0.9f)] private float armWeightThreshold = 0.5f;
    [SerializeField] private string weaponLayerName = "WeaponViewmodel";

    [Header("Fine Tuning")]
    [SerializeField] private Vector3 rightShoulderOffset;
    [SerializeField] private Vector3 leftShoulderOffset;
    [SerializeField] private Vector3 rightHandRotationOffset;
    [SerializeField] private Vector3 leftHandRotationOffset;
    [SerializeField] private float rightArmPoleTwistOffset;
    [SerializeField] private float leftArmPoleTwistOffset;
    [SerializeField] private bool enableRightArmIK = true;
    [SerializeField] private bool enableLeftArmIK = true;

    private readonly ArmChain rightArm = new ArmChain();
    private readonly ArmChain leftArm = new ArmChain();
    private Mesh runtimeArmMesh;

    private void Awake()
    {
        if (sourceBodyRenderer != null)
        {
            sourceBodyRenderer.shadowCastingMode = ShadowCastingMode.Off;
            sourceBodyRenderer.enabled = false;
        }

        ResolveBones();

        if (rigAnimator != null)
        {
            rigAnimator.enabled = false;
        }

        CacheRestPose(rightArm);
        CacheRestPose(leftArm);
        BuildArmOnlyView();

        if (sourceBodyRenderer != null)
        {
            sourceBodyRenderer.enabled = false;
            if (sourceBodyRenderer.gameObject != gameObject)
            {
                sourceBodyRenderer.gameObject.SetActive(false);
            }
        }
    }

    private void OnDestroy()
    {
        if (runtimeArmMesh != null)
        {
            Destroy(runtimeArmMesh);
        }
    }

    private void LateUpdate()
    {
        if (enableRightArmIK)
        {
            SolveArm(rightArm, rightHandGrip, rightElbowHint, rightShoulderOffset, rightHandRotationOffset, rightArmPoleTwistOffset);
        }

        if (enableLeftArmIK)
        {
            SolveArm(leftArm, leftHandGrip, leftElbowHint, leftShoulderOffset, leftHandRotationOffset, leftArmPoleTwistOffset);
        }
    }

    private void ResolveBones()
    {
        rightArm.shoulder = ResolveBone(rightShoulder, HumanBodyBones.RightShoulder);
        rightArm.upperArm = ResolveBone(rightUpperArm, HumanBodyBones.RightUpperArm);
        rightArm.lowerArm = ResolveBone(rightLowerArm, HumanBodyBones.RightLowerArm);
        rightArm.hand = ResolveBone(rightHand, HumanBodyBones.RightHand);
        leftArm.shoulder = ResolveBone(leftShoulder, HumanBodyBones.LeftShoulder);
        leftArm.upperArm = ResolveBone(leftUpperArm, HumanBodyBones.LeftUpperArm);
        leftArm.lowerArm = ResolveBone(leftLowerArm, HumanBodyBones.LeftLowerArm);
        leftArm.hand = ResolveBone(leftHand, HumanBodyBones.LeftHand);
    }

    private Transform ResolveBone(Transform explicitBone, HumanBodyBones humanBone)
    {
        if (explicitBone != null)
        {
            return explicitBone;
        }

        return rigAnimator != null ? rigAnimator.GetBoneTransform(humanBone) : null;
    }

    private void CacheRestPose(ArmChain arm)
    {
        if (!arm.IsValid)
        {
            return;
        }

        if (arm.shoulder != null)
        {
            arm.shoulderRestPosition = arm.shoulder.localPosition;
            arm.shoulderRestRotation = arm.shoulder.localRotation;
        }

        arm.upperArmRestPosition = arm.upperArm.localPosition;
        arm.upperArmRestRotation = arm.upperArm.localRotation;
        arm.lowerArmRestPosition = arm.lowerArm.localPosition;
        arm.lowerArmRestRotation = arm.lowerArm.localRotation;
        arm.handRestPosition = arm.hand.localPosition;
        arm.handRestRotation = arm.hand.localRotation;

        arm.upperArmLength = Mathf.Max(MinimumBoneLength, Vector3.Distance(arm.upperArm.position, arm.lowerArm.position));
        arm.lowerArmLength = Mathf.Max(MinimumBoneLength, Vector3.Distance(arm.lowerArm.position, arm.hand.position));
    }

    private void RestorePose(ArmChain arm, Vector3 shoulderOffset)
    {
        if (arm.shoulder != null)
        {
            arm.shoulder.localPosition = arm.shoulderRestPosition + shoulderOffset;
            arm.shoulder.localRotation = arm.shoulderRestRotation;
            arm.upperArm.localPosition = arm.upperArmRestPosition;
        }
        else
        {
            arm.upperArm.localPosition = arm.upperArmRestPosition + shoulderOffset;
        }

        arm.upperArm.localRotation = arm.upperArmRestRotation;
        arm.lowerArm.localPosition = arm.lowerArmRestPosition;
        arm.lowerArm.localRotation = arm.lowerArmRestRotation;
        arm.hand.localPosition = arm.handRestPosition;
        arm.hand.localRotation = arm.handRestRotation;
    }

    private void SolveArm(ArmChain arm, Transform handGrip, Transform elbowHint, Vector3 shoulderOffset, Vector3 handRotationOffset, float poleTwistOffset)
    {
        if (!arm.IsValid || handGrip == null)
        {
            return;
        }

        RestorePose(arm, shoulderOffset);

        float upperLength = arm.upperArmLength;
        float lowerLength = arm.lowerArmLength;

        Vector3 rootPosition = arm.upperArm.position;
        Vector3 toTarget = handGrip.position - rootPosition;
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

        Quaternion upperAlignment = Quaternion.FromToRotation(arm.lowerArm.position - rootPosition, elbowPosition - rootPosition);
        arm.upperArm.rotation = upperAlignment * arm.upperArm.rotation;

        if (Mathf.Abs(poleTwistOffset) > 0.0001f)
        {
            Vector3 upperAxis = (elbowPosition - rootPosition).normalized;
            arm.upperArm.rotation = Quaternion.AngleAxis(poleTwistOffset, upperAxis) * arm.upperArm.rotation;
        }

        Vector3 lowerPosition = arm.lowerArm.position;
        Quaternion lowerAlignment = Quaternion.FromToRotation(arm.hand.position - lowerPosition, clampedTargetPosition - lowerPosition);
        arm.lowerArm.rotation = lowerAlignment * arm.lowerArm.rotation;

        arm.hand.rotation = handGrip.rotation * Quaternion.Euler(handRotationOffset);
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

    private void BuildArmOnlyView()
    {
        if (sourceBodyRenderer == null || sourceBodyRenderer.sharedMesh == null)
        {
            return;
        }

        Mesh sourceMesh = sourceBodyRenderer.sharedMesh;
        if (!sourceMesh.isReadable)
        {
            Debug.LogError("FirstPersonArmsIK: Enable Read/Write on the character FBX Model import settings.", this);
            return;
        }

        HashSet<Transform> armBones = CollectArmBones();
        if (armBones.Count == 0)
        {
            return;
        }

        runtimeArmMesh = BuildFilteredArmMesh(sourceMesh, armBones);
        CreateArmRenderer(runtimeArmMesh);
        sourceBodyRenderer.enabled = false;
    }

    private HashSet<Transform> CollectArmBones()
    {
        HashSet<Transform> result = new HashSet<Transform>();

        if (showRightArm)
        {
            CollectHierarchy(includeShoulder && rightArm.shoulder != null ? rightArm.shoulder : rightArm.upperArm, result);
        }

        if (showLeftArm)
        {
            CollectHierarchy(includeShoulder && leftArm.shoulder != null ? leftArm.shoulder : leftArm.upperArm, result);
        }

        return result;
    }

    private void CollectHierarchy(Transform root, HashSet<Transform> targetSet)
    {
        if (root == null)
        {
            return;
        }

        targetSet.Add(root);
        int childCount = root.childCount;
        for (int i = 0; i < childCount; i++)
        {
            CollectHierarchy(root.GetChild(i), targetSet);
        }
    }

    private Mesh BuildFilteredArmMesh(Mesh sourceMesh, HashSet<Transform> armBones)
    {
        Transform[] bones = sourceBodyRenderer.bones;
        bool[] isArmBone = new bool[bones.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            isArmBone[i] = armBones.Contains(bones[i]);
        }

        BoneWeight[] weights = sourceMesh.boneWeights;
        bool[] isArmVertex = new bool[sourceMesh.vertexCount];
        for (int i = 0; i < weights.Length; i++)
        {
            BoneWeight weight = weights[i];
            float armWeight = 0f;

            if (IsBoneMarked(weight.boneIndex0, isArmBone))
            {
                armWeight += weight.weight0;
            }
            if (IsBoneMarked(weight.boneIndex1, isArmBone))
            {
                armWeight += weight.weight1;
            }
            if (IsBoneMarked(weight.boneIndex2, isArmBone))
            {
                armWeight += weight.weight2;
            }
            if (IsBoneMarked(weight.boneIndex3, isArmBone))
            {
                armWeight += weight.weight3;
            }

            isArmVertex[i] = armWeight >= Mathf.Max(armWeightThreshold, 0.9f);
        }

        Mesh filteredMesh = Instantiate(sourceMesh);
        filteredMesh.name = sourceMesh.name + "_FirstPersonArms";

        List<int> filteredTriangles = new List<int>();
        for (int subMeshIndex = 0; subMeshIndex < sourceMesh.subMeshCount; subMeshIndex++)
        {
            int[] sourceTriangles = sourceMesh.GetTriangles(subMeshIndex);
            filteredTriangles.Clear();

            for (int i = 0; i < sourceTriangles.Length; i += 3)
            {
                int v0 = sourceTriangles[i];
                int v1 = sourceTriangles[i + 1];
                int v2 = sourceTriangles[i + 2];

                if (isArmVertex[v0] && isArmVertex[v1] && isArmVertex[v2])
                {
                    filteredTriangles.Add(v0);
                    filteredTriangles.Add(v1);
                    filteredTriangles.Add(v2);
                }
            }

            filteredMesh.SetTriangles(filteredTriangles, subMeshIndex);
        }

        return filteredMesh;
    }

    private bool IsBoneMarked(int boneIndex, bool[] mask)
    {
        return boneIndex >= 0 && boneIndex < mask.Length && mask[boneIndex];
    }

    private void CreateArmRenderer(Mesh armMesh)
    {
        Transform sourceTransform = sourceBodyRenderer.transform;
        GameObject armObject = new GameObject("FirstPersonArmMesh");
        armObject.transform.SetParent(sourceTransform.parent, false);
        armObject.transform.localPosition = sourceTransform.localPosition;
        armObject.transform.localRotation = sourceTransform.localRotation;
        armObject.transform.localScale = sourceTransform.localScale;

        int targetLayer = LayerMask.NameToLayer(weaponLayerName);
        armObject.layer = targetLayer != -1 ? targetLayer : sourceBodyRenderer.gameObject.layer;

        SkinnedMeshRenderer armRenderer = armObject.AddComponent<SkinnedMeshRenderer>();
        armRenderer.sharedMesh = armMesh;
        armRenderer.sharedMaterials = sourceBodyRenderer.sharedMaterials;
        armRenderer.bones = sourceBodyRenderer.bones;
        armRenderer.rootBone = sourceBodyRenderer.rootBone;
        armRenderer.localBounds = sourceBodyRenderer.localBounds;
        armRenderer.updateWhenOffscreen = true;
        armRenderer.shadowCastingMode = ShadowCastingMode.Off;
        armRenderer.receiveShadows = false;
    }
}
