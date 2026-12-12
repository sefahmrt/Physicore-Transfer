using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class PropertyReceiver : NetworkBehaviour
{
    private struct MaterialSlot
    {
        public Material material;
        public Color defaultColor;
        public Color currentDisplayedColor;
        public Color startTransitionColor;
        public Color targetTransitionColor;
    }

    [Header("Initial State")]
    [Tooltip("Oyun basladiginda nesnenin sahip olacagi baslangic ozelligi.")]
    [SerializeField] private PropertyDefinition initialProperty;
    [Tooltip("Isaretliyse bu nesne sadece ozellik cekmek (Absorb) icin kullanilir; uzerindeki ozellik fiziksel olarak bu nesnede calismaz.")]
    [SerializeField] private bool isSourceOnly;
    [Tooltip("Is Source Only aktifken isaretliyse ozellik cekildiginde tukenmez (sinirsiz kaynak); isaretsizse tek kullanimliktir.")]
    [SerializeField] private bool infiniteSource;

    [Header("Visual Feedback")]
    [Tooltip("Ozellik renginin uygulanacagi mesh renderer listesi. Bos ise otomatik bulunur.")]
    [SerializeField] private Renderer[] targetRenderers;
    [Tooltip("Ozellik aktifken materyal renginin ozellik rengine boyanip boyanmayacagi.")]
    [SerializeField] private bool tintMaterialOnProperty = true;
    [Range(0f, 1f)]
    [Tooltip("Ozellik renginin nesnenin ana dokusuyla karisma yogunlugu.")]
    [SerializeField] private float propertyTintOpacity = 0.65f;

    [Header("Transition Wave")]
    [Tooltip("Ozellik gecis dalgasi efektinde kullanilacak shader.")]
    [SerializeField] private Shader transitionShader;
    [Tooltip("Renk gecis dalgasinin nesneyi kaplama suresi (saniye).")]
    [SerializeField] private float transitionDuration = 0.3f;
    [Tooltip("Gecis dalgasinin parlayan kenar genisligi.")]
    [SerializeField] private float waveEdgeWidth = 0.5f;

    public event Action OnPropertyChanged;
    public static event Action OnAnyShattered;

    private readonly NetworkVariable<ObjectPropertyType> networkPropertyType =
        new NetworkVariable<ObjectPropertyType>(
            ObjectPropertyType.None,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

    private PropertyDefinition currentProperty;
    private Collider[] objectColliders;
    private PhysicsMaterial[] defaultPhysicsMaterials;
    private readonly List<MaterialSlot> materialSlots = new List<MaterialSlot>();
    private bool isShattered;

    private bool isTransitioning;
    private float transitionTimer;
    private float maxObjectRadius;
    private Vector3 transitionOrigin;
    private bool isExtractingWave;

    public PropertyDefinition CurrentProperty => currentProperty;
    public ObjectPropertyType CurrentPropertyType => currentProperty != null ? currentProperty.propertyType : ObjectPropertyType.None;
    public bool HasProperty => currentProperty != null && currentProperty.propertyType != ObjectPropertyType.None;
    public bool IsSourceOnly => isSourceOnly;
    public bool IsInfiniteSource => isSourceOnly && infiniteSource;
    public bool IsEffectActive => HasProperty && !isSourceOnly;
    public bool IsShattered => isShattered;
    public Vector3 TransitionOrigin => transitionOrigin;
    public float TransitionDuration => transitionDuration;
    public bool IsTransitioning => isTransitioning;

    private void Awake()
    {
        objectColliders = GetComponentsInChildren<Collider>();
        defaultPhysicsMaterials = new PhysicsMaterial[objectColliders.Length];

        for (int i = 0; i < objectColliders.Length; i++)
        {
            defaultPhysicsMaterials[i] = objectColliders[i].sharedMaterial;
        }

        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            targetRenderers = GetComponentsInChildren<Renderer>();
        }

        if (transitionShader == null)
        {
            transitionShader = Shader.Find("Puzzy/PropertyTransition");
        }

        PropertyRegistry.Register(initialProperty);
        CacheMaterialSlots();
        ApplyPropertyLocal(initialProperty, transform.position, false, true);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        networkPropertyType.OnValueChanged += HandleNetworkPropertyChanged;

        if (IsServer)
        {
            networkPropertyType.Value = CurrentPropertyType;
        }
        else
        {
            ObjectPropertyType serverType = networkPropertyType.Value;
            if (serverType != CurrentPropertyType)
            {
                ApplyPropertyLocal(PropertyRegistry.Resolve(serverType), transform.position, false, true);
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        networkPropertyType.OnValueChanged -= HandleNetworkPropertyChanged;
        base.OnNetworkDespawn();

        if (isShattered && NetworkObject != null && NetworkObject.InScenePlaced && gameObject.activeSelf)
        {
            gameObject.SetActive(false);
        }
    }

    private void HandleNetworkPropertyChanged(ObjectPropertyType previousValue, ObjectPropertyType newValue)
    {
        if (newValue == CurrentPropertyType)
        {
            return;
        }

        ApplyPropertyLocal(PropertyRegistry.Resolve(newValue), transform.position, false, true);
    }

    private void Update()
    {
        if (!isTransitioning || materialSlots.Count == 0)
        {
            return;
        }

        transitionTimer += Time.deltaTime;
        float progress = Mathf.Clamp01(transitionTimer / Mathf.Max(0.01f, transitionDuration));
        float eased = 1f - Mathf.Pow(1f - progress, 3f);

        float currentRadius = isExtractingWave
            ? Mathf.Lerp(maxObjectRadius + waveEdgeWidth, 0f, eased)
            : Mathf.Lerp(0f, maxObjectRadius + waveEdgeWidth, eased);

        for (int i = 0; i < materialSlots.Count; i++)
        {
            MaterialSlot slot = materialSlots[i];
            slot.material.SetFloat("_TransitionRadius", currentRadius);

            if (progress >= 1f)
            {
                slot.currentDisplayedColor = slot.targetTransitionColor;
                slot.material.SetColor("_BaseColor", slot.currentDisplayedColor);
                slot.material.SetColor("_TargetColor", slot.currentDisplayedColor);
                slot.material.SetFloat("_TransitionRadius", 0f);
                slot.material.SetFloat("_InvertDirection", 0f);
                materialSlots[i] = slot;
            }
        }

        if (progress >= 1f)
        {
            isTransitioning = false;
        }
    }

    private void CacheMaterialSlots()
    {
        materialSlots.Clear();

        if (targetRenderers == null)
        {
            return;
        }

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            Renderer rend = targetRenderers[i];
            if (rend == null || rend is ParticleSystemRenderer || rend is TrailRenderer || rend is LineRenderer)
            {
                continue;
            }

            Material[] mats = rend.materials;
            for (int j = 0; j < mats.Length; j++)
            {
                Material mat = mats[j];
                if (mat == null)
                {
                    continue;
                }

                Color baseCol = Color.white;
                if (mat.HasProperty("_BaseColor"))
                {
                    baseCol = mat.GetColor("_BaseColor");
                }
                else if (mat.HasProperty("_Color"))
                {
                    baseCol = mat.color;
                }

                Texture baseTex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;

                if (transitionShader != null && tintMaterialOnProperty)
                {
                    mat.shader = transitionShader;
                    if (baseTex != null)
                    {
                        mat.SetTexture("_BaseMap", baseTex);
                    }
                    mat.SetColor("_BaseColor", baseCol);
                    mat.SetColor("_TargetColor", baseCol);
                    mat.SetFloat("_EdgeWidth", waveEdgeWidth);
                }

                materialSlots.Add(new MaterialSlot
                {
                    material = mat,
                    defaultColor = baseCol,
                    currentDisplayedColor = baseCol,
                    startTransitionColor = baseCol,
                    targetTransitionColor = baseCol
                });
            }
        }
    }

    public PropertyDefinition ExtractProperty()
    {
        return ExtractProperty(transform.position);
    }

    public PropertyDefinition ExtractProperty(Vector3 hitPoint)
    {
        if (!HasProperty)
        {
            return null;
        }

        if (IsSpawned)
        {
            return IsServer ? ExtractPropertyOnServer(hitPoint) : null;
        }

        PropertyDefinition extracted = currentProperty;

        if (isSourceOnly && infiniteSource)
        {
            StartColorTransition(hitPoint, true, false, extracted.propertyColor);
            return extracted;
        }

        ApplyPropertyLocal(null, hitPoint, true, false);
        return extracted;
    }

    public PropertyDefinition ExtractPropertyOnServer(Vector3 hitPoint)
    {
        if (!IsServer || !HasProperty)
        {
            return null;
        }

        PropertyDefinition extracted = currentProperty;

        if (isSourceOnly && infiniteSource)
        {
            BroadcastPropertyTransitionRpc(extracted.propertyType, hitPoint, true, false, false);
            return extracted;
        }

        ApplyPropertyOnServer(null, hitPoint, true, false);
        return extracted;
    }

    public void ApplyProperty(PropertyDefinition newProperty)
    {
        ApplyProperty(newProperty, transform.position, false, true);
    }

    public void ApplyProperty(PropertyDefinition newProperty, Vector3 hitPoint, bool isExtract = false, bool instant = false)
    {
        if (newProperty != null)
        {
            PropertyRegistry.Register(newProperty);
        }

        if (!IsSpawned)
        {
            ApplyPropertyLocal(newProperty, hitPoint, isExtract, instant);
            return;
        }

        if (IsServer)
        {
            ApplyPropertyOnServer(newProperty, hitPoint, isExtract, instant);
        }
    }

    public void ApplyPropertyOnServer(PropertyDefinition newProperty, Vector3 hitPoint, bool isExtract = false, bool instant = false)
    {
        if (!IsServer)
        {
            return;
        }

        if (newProperty != null)
        {
            PropertyRegistry.Register(newProperty);
        }

        ObjectPropertyType nextType = newProperty != null ? newProperty.propertyType : ObjectPropertyType.None;
        networkPropertyType.Value = nextType;
        BroadcastPropertyTransitionRpc(nextType, hitPoint, isExtract, instant, true);
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    private void BroadcastPropertyTransitionRpc(ObjectPropertyType propertyType, Vector3 hitPoint, bool isExtract, bool instant, bool applyState)
    {
        PropertyDefinition resolved = PropertyRegistry.Resolve(propertyType);

        if (applyState)
        {
            ApplyPropertyLocal(resolved, hitPoint, isExtract, instant);
            return;
        }

        Color glowColor = resolved != null ? resolved.propertyColor : Color.white;
        StartColorTransition(hitPoint, isExtract, instant, glowColor);
    }

    private void ApplyPropertyLocal(PropertyDefinition newProperty, Vector3 hitPoint, bool isExtract, bool instant)
    {
        Color previousPropertyColor = HasProperty ? currentProperty.propertyColor : Color.white;
        currentProperty = newProperty;

        PhysicsMaterial matToApply = (!isSourceOnly && currentProperty != null) ? currentProperty.physicsMaterial : null;
        for (int i = 0; i < objectColliders.Length; i++)
        {
            if (objectColliders[i] != null)
            {
                objectColliders[i].sharedMaterial = matToApply != null ? matToApply : defaultPhysicsMaterials[i];
            }
        }

        if (!isSourceOnly && currentProperty != null && currentProperty.propertyType == ObjectPropertyType.Slippery)
        {
            WakeNearbyBodiesForSlippery();
        }

        Color glowColor = HasProperty ? currentProperty.propertyColor : previousPropertyColor;
        StartColorTransition(hitPoint, isExtract, instant, glowColor);
        OnPropertyChanged?.Invoke();
    }

    private void WakeNearbyBodiesForSlippery()
    {
        if (objectColliders == null || objectColliders.Length == 0)
        {
            return;
        }

        HashSet<Rigidbody> wokenBodies = new HashSet<Rigidbody>();

        for (int i = 0; i < objectColliders.Length; i++)
        {
            Collider col = objectColliders[i];
            if (col == null)
            {
                continue;
            }

            Bounds bounds = col.bounds;
            bounds.Expand(new Vector3(0.2f, 0.5f, 0.2f));

            Collider[] overlaps = Physics.OverlapBox(
                bounds.center,
                bounds.extents,
                Quaternion.identity,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int j = 0; j < overlaps.Length; j++)
            {
                Rigidbody rb = overlaps[j].attachedRigidbody;
                if (rb == null || rb.isKinematic || !wokenBodies.Add(rb))
                {
                    continue;
                }

                rb.WakeUp();
                rb.AddForce(Physics.gravity * 0.08f, ForceMode.Acceleration);
            }
        }
    }

    private void StartColorTransition(Vector3 hitPoint, bool isExtract, bool instant, Color glowColor)
    {
        if (!tintMaterialOnProperty || materialSlots.Count == 0)
        {
            return;
        }

        if (instant)
        {
            for (int i = 0; i < materialSlots.Count; i++)
            {
                MaterialSlot slot = materialSlots[i];
                Color finalCol = GetBlendedTargetColor(slot.defaultColor);
                slot.currentDisplayedColor = finalCol;
                slot.startTransitionColor = finalCol;
                slot.targetTransitionColor = finalCol;
                slot.material.SetColor("_BaseColor", finalCol);
                slot.material.SetColor("_TargetColor", finalCol);
                slot.material.SetFloat("_TransitionRadius", 0f);
                slot.material.SetFloat("_InvertDirection", 0f);
                materialSlots[i] = slot;
            }
            isTransitioning = false;
            return;
        }

        transitionOrigin = hitPoint;
        isExtractingWave = isExtract;
        maxObjectRadius = CalculateMaxDistanceFromPoint(hitPoint);
        transitionTimer = 0f;
        isTransitioning = true;

        for (int i = 0; i < materialSlots.Count; i++)
        {
            MaterialSlot slot = materialSlots[i];
            Color newTarget = GetBlendedTargetColor(slot.defaultColor);

            slot.startTransitionColor = (isSourceOnly && infiniteSource) ? newTarget : slot.currentDisplayedColor;
            slot.targetTransitionColor = newTarget;

            slot.material.SetColor("_BaseColor", slot.startTransitionColor);
            slot.material.SetColor("_TargetColor", slot.targetTransitionColor);

            if (isExtract)
            {
                slot.material.SetFloat("_InvertDirection", 1f);
                slot.material.SetFloat("_TransitionRadius", maxObjectRadius + waveEdgeWidth);
            }
            else
            {
                slot.material.SetFloat("_InvertDirection", 0f);
                slot.material.SetFloat("_TransitionRadius", 0f);
            }

            slot.material.SetVector("_HitPoint", new Vector4(hitPoint.x, hitPoint.y, hitPoint.z, 1f));
            slot.material.SetFloat("_EdgeWidth", waveEdgeWidth);
            slot.material.SetColor("_EdgeGlowColor", glowColor);
            materialSlots[i] = slot;
        }
    }

    private Color GetBlendedTargetColor(Color defaultCol)
    {
        if (!HasProperty)
        {
            return defaultCol;
        }

        float blendAmount = propertyTintOpacity * currentProperty.propertyColor.a;
        Color blended = Color.Lerp(defaultCol, currentProperty.propertyColor, blendAmount);
        blended.a = defaultCol.a;
        return blended;
    }

    private float CalculateMaxDistanceFromPoint(Vector3 origin)
    {
        Bounds combinedBounds = new Bounds(transform.position, Vector3.one * 0.5f);
        bool hasBounds = false;

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            if (targetRenderers[i] != null)
            {
                if (!hasBounds)
                {
                    combinedBounds = targetRenderers[i].bounds;
                    hasBounds = true;
                }
                else
                {
                    combinedBounds.Encapsulate(targetRenderers[i].bounds);
                }
            }
        }

        Vector3 min = combinedBounds.min;
        Vector3 max = combinedBounds.max;
        float maxDist = 0f;

        for (int x = 0; x <= 1; x++)
        {
            for (int y = 0; y <= 1; y++)
            {
                for (int z = 0; z <= 1; z++)
                {
                    Vector3 corner = new Vector3(
                        x == 0 ? min.x : max.x,
                        y == 0 ? min.y : max.y,
                        z == 0 ? min.z : max.z
                    );
                    maxDist = Mathf.Max(maxDist, Vector3.Distance(origin, corner));
                }
            }
        }

        return Mathf.Max(0.25f, maxDist);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isSourceOnly || (IsSpawned && !IsServer))
        {
            return;
        }

        Vector3 impactPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
        ApplyImpactForce(collision.relativeVelocity.magnitude, impactPoint);
    }

    public void ApplyImpactForce(float impactSpeed)
    {
        ApplyImpactForce(impactSpeed, transform.position);
    }

    private float nextCrackSfxTime;

    public void ApplyImpactForce(float impactSpeed, Vector3 impactPoint)
    {
        if (isSourceOnly || isShattered || currentProperty == null || currentProperty.propertyType != ObjectPropertyType.Fragile)
        {
            return;
        }

        if (IsSpawned && !IsServer)
        {
            if (impactSpeed >= currentProperty.breakImpactVelocity * 0.45f)
            {
                RequestImpactForceServerRpc(impactSpeed, impactPoint);
            }
            return;
        }

        ProcessImpactForce(impactSpeed, impactPoint);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RequestImpactForceServerRpc(float impactSpeed, Vector3 impactPoint)
    {
        ProcessImpactForce(impactSpeed, impactPoint);
    }

    private void ProcessImpactForce(float impactSpeed, Vector3 impactPoint)
    {
        if (isSourceOnly || isShattered || currentProperty == null || currentProperty.propertyType != ObjectPropertyType.Fragile)
        {
            return;
        }

        if (impactSpeed >= currentProperty.breakImpactVelocity)
        {
            Shatter(impactPoint);
        }
        else if (impactSpeed >= currentProperty.breakImpactVelocity * 0.45f && Time.time >= nextCrackSfxTime)
        {
            nextCrackSfxTime = Time.time + 0.2f;
            if (IsSpawned)
            {
                BroadcastCrackSfxRpc(impactPoint);
            }
            else
            {
                AudioManager.PlayAt(SfxId.FragileCrack, impactPoint);
            }
        }
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    private void BroadcastCrackSfxRpc(Vector3 impactPoint)
    {
        AudioManager.PlayAt(SfxId.FragileCrack, impactPoint);
    }

    private void Shatter(Vector3 impactPoint)
    {
        if (isShattered)
        {
            return;
        }

        if (IsSpawned)
        {
            isShattered = true;
            BroadcastShatterRpc(impactPoint);
            StartCoroutine(DespawnAfterShatterRoutine());
            return;
        }

        ExecuteShatterVisuals(impactPoint);
        Destroy(gameObject);
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    private void BroadcastShatterRpc(Vector3 impactPoint)
    {
        ExecuteShatterVisuals(impactPoint);
    }

    private void ExecuteShatterVisuals(Vector3 impactPoint)
    {
        isShattered = true;

        if (TryGetComponent(out GrabbableObject grabbable))
        {
            grabbable.ForceReleaseLocal();
        }

        if (TryGetComponent(out ShatterEffect shatter))
        {
            shatter.Shatter(impactPoint);
        }

        if (currentProperty != null && currentProperty.breakEffectPrefab != null)
        {
            Instantiate(currentProperty.breakEffectPrefab, transform.position, Quaternion.identity);
        }

        AudioManager.PlayAt(SfxId.ObjectBreak, impactPoint);
        OnAnyShattered?.Invoke();
        DisableAfterShatter();
    }

    private void DisableAfterShatter()
    {
        if (objectColliders != null)
        {
            for (int i = 0; i < objectColliders.Length; i++)
            {
                if (objectColliders[i] != null)
                {
                    objectColliders[i].enabled = false;
                }
            }
        }

        if (targetRenderers != null)
        {
            for (int i = 0; i < targetRenderers.Length; i++)
            {
                if (targetRenderers[i] != null)
                {
                    targetRenderers[i].enabled = false;
                }
            }
        }
    }

    private IEnumerator DespawnAfterShatterRoutine()
    {
        yield return null;
        if (NetworkObject != null && NetworkObject.IsSpawned)
        {
            if (NetworkObject.InScenePlaced)
            {
                NetworkObject.Despawn(false);
                gameObject.SetActive(false);
            }
            else
            {
                NetworkObject.Despawn(true);
            }
        }
    }
}