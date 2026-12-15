using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

public class FirstPersonArmOnlyView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator characterAnimator;
    [SerializeField] private SkinnedMeshRenderer bodyRenderer;

    [Header("Visible Arms")]
    [SerializeField] private bool showRightArm = true;
    [SerializeField] private bool showLeftArm = false;
    [SerializeField] private bool includeShoulder = false;
    [SerializeField][Range(0.1f, 0.9f)] private float armWeightThreshold = 0.5f;

    [Header("Rendering")]
    [SerializeField] private bool renderOnWeaponLayer = true;
    [SerializeField] private string weaponLayerName = "WeaponViewmodel";
    [SerializeField] private bool keepBodyShadow = true;

    private Mesh runtimeArmMesh;

    private void Start()
    {
        if (!IsLocalPlayer())
        {
            return;
        }

        ApplyArmOnlyView();
    }

    private void OnDestroy()
    {
        if (runtimeArmMesh != null)
        {
            Destroy(runtimeArmMesh);
        }
    }

    private bool IsLocalPlayer()
    {
        NetworkObject parentNetworkObject = GetComponentInParent<NetworkObject>();
        return parentNetworkObject == null || !parentNetworkObject.IsSpawned || parentNetworkObject.IsOwner;
    }

    private void ApplyArmOnlyView()
    {
        if (characterAnimator == null || bodyRenderer == null)
        {
            return;
        }

        Mesh sourceMesh = bodyRenderer.sharedMesh;
        if (sourceMesh == null)
        {
            return;
        }

        if (!sourceMesh.isReadable)
        {
            Debug.LogError("FirstPersonArmOnlyView: Enable Read/Write on the character FBX Model import settings.", this);
            return;
        }

        HashSet<Transform> armBones = CollectArmBones();
        if (armBones.Count == 0)
        {
            return;
        }

        runtimeArmMesh = BuildFilteredArmMesh(sourceMesh, armBones);
        CreateArmRenderer(runtimeArmMesh);
        HideOriginalBodyForLocalView();
    }

    private HashSet<Transform> CollectArmBones()
    {
        HashSet<Transform> result = new HashSet<Transform>();

        if (showRightArm)
        {
            HumanBodyBones rightRoot = includeShoulder ? HumanBodyBones.RightShoulder : HumanBodyBones.RightUpperArm;
            CollectHierarchy(characterAnimator.GetBoneTransform(rightRoot), result);
        }

        if (showLeftArm)
        {
            HumanBodyBones leftRoot = includeShoulder ? HumanBodyBones.LeftShoulder : HumanBodyBones.LeftUpperArm;
            CollectHierarchy(characterAnimator.GetBoneTransform(leftRoot), result);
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
        Transform[] bones = bodyRenderer.bones;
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

            isArmVertex[i] = armWeight >= armWeightThreshold;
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
        GameObject armObject = new GameObject("FirstPersonArmMesh");
        armObject.transform.SetParent(bodyRenderer.transform.parent, false);
        armObject.transform.localPosition = bodyRenderer.transform.localPosition;
        armObject.transform.localRotation = bodyRenderer.transform.localRotation;
        armObject.transform.localScale = bodyRenderer.transform.localScale;

        if (renderOnWeaponLayer)
        {
            int targetLayer = LayerMask.NameToLayer(weaponLayerName);
            if (targetLayer != -1)
            {
                armObject.layer = targetLayer;
            }
        }

        SkinnedMeshRenderer armRenderer = armObject.AddComponent<SkinnedMeshRenderer>();
        armRenderer.sharedMesh = armMesh;
        armRenderer.sharedMaterials = bodyRenderer.sharedMaterials;
        armRenderer.bones = bodyRenderer.bones;
        armRenderer.rootBone = bodyRenderer.rootBone;
        armRenderer.localBounds = bodyRenderer.localBounds;
        armRenderer.updateWhenOffscreen = true;
        armRenderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private void HideOriginalBodyForLocalView()
    {
        if (keepBodyShadow)
        {
            bodyRenderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
        else
        {
            bodyRenderer.enabled = false;
        }
    }
}