using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(PropertyReceiver))]
public class WaterVolumeEffect : MonoBehaviour
{
    private const int SplashSlotCount = 4;
    private const int MaxBodyColliders = 16;
    private const int PlayerSampleCount = 7;
    private const float PlayerExitMargin = 0.1f;
    public bool IsWaterActive => isWaterActive;

    private struct SplashSlot
    {
        public Vector3 localPosition;
        public float startTime;
        public float amplitude;
    }

    private static readonly int SloshId = Shader.PropertyToID("_Slosh");
    private static readonly int AgitationId = Shader.PropertyToID("_Agitation");
    private static readonly int ImpactTimesId = Shader.PropertyToID("_ImpactTimes");
    private static readonly int[] ImpactIds =
    {
        Shader.PropertyToID("_Impact0"),
        Shader.PropertyToID("_Impact1"),
        Shader.PropertyToID("_Impact2"),
        Shader.PropertyToID("_Impact3")
    };

    private static readonly int DeformAxisId = Shader.PropertyToID("_DeformAxis");
    private static readonly int DeformAmountId = Shader.PropertyToID("_DeformAmount");
    private static readonly int TransitionProgressId = Shader.PropertyToID("_TransitionProgress");
    private static readonly int TransitionOriginId = Shader.PropertyToID("_TransitionOrigin");
    private static readonly int TransitionRadiusId = Shader.PropertyToID("_TransitionRadius");
    private static readonly int TransitionDirectionId = Shader.PropertyToID("_TransitionDirection");
    private static readonly int BaseBlockColorId = Shader.PropertyToID("_BaseBlockColor");

    [Header("Gecis Efekti")]
    [Tooltip("Kapaliyken dairesel gecis atlanir ve nesne dogrudan su gorunumunde baslar.")]
    [SerializeField] private bool enableWaterTransition = false;
    [Tooltip("Su ozelligi aktarilirken dairesel yayilma gecisinin tamamlanma suresi (sn).")]
    [SerializeField] private float waterTransitionDuration = 0.45f;

    private float transitionTimer;
    private float transitionRadius = 2f;
    private Vector3 transitionOrigin;

    [Header("Carpisma Sekil Degisimi")]
    [Tooltip("Carpma hizina bagli olarak nesnenin ne kadar ezilecegini belirleyen kazanc katsayisi.")]
    [SerializeField] private float collisionSquashGain = 0.055f;
    [Tooltip("Carpisma aninda ulasilabilecek maksimum ezilme ve yanlara yayilma orani.")]
    [SerializeField] private float maxCollisionSquash = 0.38f;
    [Tooltip("Ezilen su kutlesinin eski sekline donme yay sertligi.")]
    [SerializeField] private float deformSpringStiffness = 95f;
    [Tooltip("Sekil degisimi salinimini durduran yay sonumleme katsayisi.")]
    [SerializeField] private float deformSpringDamping = 7.5f;
    [Tooltip("Nesne bir yuzeye temas halinde dururken tabaninin yayilma orani.")]
    [SerializeField] private float restingSpreadSquash = 0.08f;

    private Vector3 deformLocalAxis = Vector3.up;
    private float deformAmount;
    private float deformVelocity;
    private float contactTargetSquash;

    [Header("Visuals")]
    [Tooltip("Su ozelligi aktif oldugunda uygulanacak ozel su shader'i.")]
    [SerializeField] private Shader waterShader;
    [Tooltip("Suyun sig ve aydinlik bolgelerindeki ana rengi.")]
    [SerializeField] private Color shallowColor = new Color(0.15f, 0.78f, 0.95f, 0.42f);
    [Tooltip("Suyun derin ve egik acili kenarlarindaki koyu rengi.")]
    [SerializeField] private Color deepColor = new Color(0.04f, 0.35f, 0.68f, 0.68f);
    [Tooltip("Kenar kopugu ve dalga tepelerindeki parlama rengi.")]
    [SerializeField] private Color foamColor = new Color(0.85f, 0.97f, 1f, 0.85f);
    [Tooltip("Oyuncu kamerasi suyun altindayken ekrana uygulanan renk filtresi.")]
    [SerializeField] private Color underwaterTint = new Color(0.08f, 0.52f, 0.78f, 0.28f);

    [Header("Fizik")]
    [Tooltip("Hizin karesiyle artan direnc. Suya hizli carpan nesneyi daha sert frenler.")]
    [SerializeField] private float quadraticDrag = 0.6f;
    [Tooltip("Dikey sonumleme carpani. Yuksek deger yuzeyde ziplamayi daha cabuk durdurur.")]
    [SerializeField] private float verticalDamping = 1.4f;
    [Tooltip("Aciksa agir nesneler batar (Arsimet). Kutlelerin buna gore ayarlanmasi gerekir.")]
    [SerializeField] private bool massAffectsBuoyancy = false;
    [Tooltip("Kutle / hacim bu degeri gecerse nesne batar.")]
    [SerializeField] private float waterDensity = 10f;
    [Tooltip("Bu hizin altindaki ve denge noktasina yakin nesneler ek olarak sonumlenir (m/sn).")]
    [SerializeField] private float settleSpeed = 0.15f;
    [Tooltip("Denge noktasindaki nesnelerin mikro titresimini bitiren sonumleme hizi.")]
    [SerializeField] private float settleDamping = 6f;

    [Header("Sicrama ve Dalga")]
    [Tooltip("Sicrama genliginin doygunluga ulastigi referans kinetik enerji (Joule).")]
    [SerializeField] private float splashEnergyReference = 60f;
    [Tooltip("Oyuncunun sicrama hesabinda kullanilan etkin kutlesi.")]
    [SerializeField] private float playerSplashMass = 8f;
    [Tooltip("Sicrama olusturmak icin gereken minimum giris hizi (m/sn).")]
    [SerializeField] private float minSplashSpeed = 1f;
    [Tooltip("En guclu sicramanin yuzeyde olusturdugu maksimum dalga yuksekligi (metre).")]
    [SerializeField] private float maxSplashHeight = 0.12f;
    [Tooltip("Sicramanin _Agitation degerine ekledigi katki.")]
    [SerializeField] private float splashAgitationGain = 0.9f;
    [Tooltip("Sicrama kaynakli agitasyonun saniyedeki sonumlenme hizi.")]
    [SerializeField] private float agitationDecay = 1.8f;
    [Tooltip("Oyuncu hizla sudan ciktiginda olusan sicramanin giris sicramasina orani.")]
    [SerializeField, Range(0f, 1f)] private float exitSplashScale = 0.5f;
    [Tooltip("Carpma halkalarinin su yuzeyinde disari dogru yayilma hizi (m/sn).")]
    [SerializeField] private float rippleSpeed = 2.4f;
    [Tooltip("Carpma halkalarinin dalga sikligi (frekansi).")]
    [SerializeField] private float rippleFrequency = 8f;
    [Tooltip("Carpma halkalarinin zamana bagli sonumlenme hizi.")]
    [SerializeField] private float rippleDecay = 1.2f;
    [Tooltip("Carpma halkalarinin merkezden uzaklastikca zayiflama orani.")]
    [SerializeField] private float rippleSpread = 0.9f;
    [Tooltip("Carpma dalga paketinin keskinlik ve genislik katsayisi.")]
    [SerializeField] private float rippleSharpness = 2.4f;
    [Tooltip("Bir sicrama halkasinin sahnede aktif kalma suresi (sn).")]
    [SerializeField] private float rippleLifetime = 3.5f;

    [Header("Calkalanma")]
    [Tooltip("Calkalanan suyun merkez konumuna geri donme yay sertligi.")]
    [SerializeField] private float sloshStiffness = 60f;
    [Tooltip("Calkalanma salinimini yavaslatan sonumleme katsayisi.")]
    [SerializeField] private float sloshDamping = 4f;
    [Tooltip("Kasanin ani ivmelenmelerine suyun verdigi calkalanma tepkisi.")]
    [SerializeField] private float sloshResponse = 0.6f;
    [Tooltip("Suyun kasa icinde maksimum kayabilecegi mesafe siniri (metre).")]
    [SerializeField] private float maxSlosh = 0.18f;
    [Tooltip("Tasinirken kasanin egilmesiyle suyun egim yonune kayma miktari.")]
    [SerializeField] private float tiltSlosh = 0.3f;
    [Tooltip("Donme hizinin calkalanmaya katkisini belirleyen kaldirac kolu (metre).")]
    [SerializeField] private float rotationSloshCoupling = 0.5f;
    [Tooltip("Tasinan kasanin dogrusal hizinin agitasyona katkisi.")]
    [SerializeField] private float carryLinearAgitation = 0.04f;
    [Tooltip("Tasinan kasanin acisal hizinin agitasyona katkisi.")]
    [SerializeField] private float carryAngularAgitation = 0.05f;
    [Tooltip("Kasa kavranirken suyun asagi dogru geride kalma miktari.")]
    [SerializeField] private float pickupSloshKick = 0.5f;
    [Tooltip("Kasa kavranirken olusan anlik agitasyon.")]
    [SerializeField] private float pickupAgitation = 0.35f;
    [Tooltip("Birakilan kasanin tekrar su haline donmeden once durgun kalmasi gereken sure (sn).")]
    [SerializeField] private float restDelay = 0.4f;
    [Tooltip("Modelin her ucgeni 4'e kac kez bolunecek. Mesh'te Read/Write acik olmali.")]
    [SerializeField, Range(0, 4)] private int meshSubdivisions = 3;

    private bool isSolid;
    private float restTimer;
    private Vector3 clientRestPosition;
    private const float SupportProbeHeight = 0.25f;
    private readonly Collider[] supportBuffer = new Collider[24];
    private Vector3 lastPosition, smoothVelocity, slosh, sloshVelocity, lastEffectiveVelocity, smoothAngularVelocity;
    private Quaternion lastRotation = Quaternion.identity;
    private float impactAgitation, carryAgitation, currentAgitation;
    private readonly List<MeshFilter> swappedFilters = new List<MeshFilter>();
    private readonly List<Mesh> originalMeshes = new List<Mesh>();

    private readonly SplashSlot[] splashSlots = new SplashSlot[SplashSlotCount];
    private readonly Vector4[] splashWorld = new Vector4[SplashSlotCount];
    private Vector4 splashTimes = new Vector4(-1000f, -1000f, -1000f, -1000f);
    private int splashCursor;

    private float waveSpeed = 1.6f;
    private float waveScale = 4.5f;
    private float waveStrength = 0.035f;

    private PropertyReceiver receiver;
    private GrabbableObject grabbable;
    private Rigidbody rb;
    private Collider[] volumeColliders;
    private Renderer[] renderers;
    private bool[] originalTriggerStates;
    private Material[][] originalSharedMaterials;
    private readonly List<Material> runtimeWaterMaterials = new List<Material>();

    private bool wasKinematic;
    private bool isWaterActive;
    private bool isPlayerInside;
    private bool ignoringPlayer;
    private float nextBodySplashSfxTime;

    private HashSet<Rigidbody> processedBodies = new HashSet<Rigidbody>();
    private HashSet<Rigidbody> previousBodies = new HashSet<Rigidbody>();
    private readonly Collider[] overlapBuffer = new Collider[64];
    private readonly List<Collider> bodyColliders = new List<Collider>(8);
    private readonly Collider[] usableColliders = new Collider[MaxBodyColliders];
    private readonly float[] colliderVolumes = new float[MaxBodyColliders];
    private FirstPersonController cachedPlayer;
    private CharacterController cachedPlayerController;
    private Camera cachedPlayerCamera;

    private static Image underwaterOverlayImage;
    private static WaterVolumeEffect activeCameraWater;

    private void Awake()
    {
        receiver = GetComponent<PropertyReceiver>();
        grabbable = GetComponent<GrabbableObject>();
        rb = GetComponent<Rigidbody>();
        volumeColliders = GetComponentsInChildren<Collider>();
        renderers = GetComponentsInChildren<Renderer>();

        if (waterShader == null)
        {
            waterShader = Shader.Find("Puzzy/StylizedWater");
        }

        originalTriggerStates = new bool[volumeColliders.Length];
        for (int i = 0; i < volumeColliders.Length; i++)
        {
            originalTriggerStates[i] = volumeColliders[i].isTrigger;
        }

        originalSharedMaterials = new Material[renderers.Length][];
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                originalSharedMaterials[i] = renderers[i].sharedMaterials;
            }
        }
    }

    private void OnEnable()
    {
        if (receiver != null)
        {
            receiver.OnPropertyChanged += SyncWaterState;
        }
        SyncWaterState();
    }

    private void OnDisable()
    {
        if (receiver != null)
        {
            receiver.OnPropertyChanged -= SyncWaterState;
        }
        SetPlayerCollisionIgnored(false);
        DisableWaterState();
    }

    private void OnDestroy()
    {
        CleanupRuntimeMaterials();
    }

    private void SyncWaterState()
    {
        bool shouldBeActive = receiver != null
            && receiver.IsEffectActive
            && receiver.CurrentProperty.propertyType == ObjectPropertyType.Water;

        if (shouldBeActive && !isWaterActive)
        {
            EnableWaterState();
        }
        else if (!shouldBeActive && isWaterActive)
        {
            DisableWaterState();
        }
    }

    private void EnableWaterState()
    {
        isWaterActive = true;
        isSolid = false;
        lastPosition = transform.position;
        lastRotation = transform.rotation;
        smoothVelocity = slosh = sloshVelocity = lastEffectiveVelocity = smoothAngularVelocity = Vector3.zero;
        impactAgitation = carryAgitation = currentAgitation = 0f;
        System.Array.Clear(splashSlots, 0, splashSlots.Length);
        System.Array.Clear(splashWorld, 0, splashWorld.Length);
        splashTimes = new Vector4(-1000f, -1000f, -1000f, -1000f);
        splashCursor = 0;
        deformLocalAxis = Vector3.up;
        deformAmount = 0f;
        deformVelocity = 0f;
        contactTargetSquash = 0f;
        SubdivideMeshes();

        InteractableOutline outline = GetComponentInParent<InteractableOutline>();
        if (outline == null)
        {
            outline = GetComponentInChildren<InteractableOutline>();
        }
        if (outline != null)
        {
            outline.SetOutline(false);
        }

        bool startSolid = false;
        if (HasPhysicsAuthority() && rb != null)
        {
            wasKinematic = rb.isKinematic;
            if (!rb.isKinematic)
            {
                bool airborne = rb.linearVelocity.sqrMagnitude > 0.04f || (!HasSupportBelow() && !IsInsideOtherWater());
                if (airborne)
                {
                    startSolid = true;
                }
                else
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    rb.isKinematic = true;
                }
            }
        }

        clientRestPosition = transform.position;

        for (int i = 0; i < volumeColliders.Length; i++)
        {
            if (volumeColliders[i] != null)
            {
                volumeColliders[i].isTrigger = true;
            }
        }

        if (startSolid)
        {
            SetSolid(true);
        }

        Color baseBlockColor = new Color(0.75f, 0.75f, 0.78f, 1f);
        if (originalSharedMaterials.Length > 0 && originalSharedMaterials[0] != null && originalSharedMaterials[0].Length > 0 && originalSharedMaterials[0][0] != null)
        {
            Material origMat = originalSharedMaterials[0][0];
            if (origMat.HasProperty("_BaseColor"))
            {
                baseBlockColor = origMat.GetColor("_BaseColor");
            }
            else if (origMat.HasProperty("_Color"))
            {
                baseBlockColor = origMat.color;
            }
        }

        ApplyWaterMaterials();

        float duration = receiver != null ? receiver.TransitionDuration : waterTransitionDuration;
        waterTransitionDuration = Mathf.Max(0.05f, duration);
        transitionTimer = enableWaterTransition ? 0f : waterTransitionDuration;
        transitionOrigin = receiver != null && receiver.IsTransitioning
            ? receiver.TransitionOrigin
            : transform.position;
        transitionRadius = CalculateMaxRadiusFromOrigin(transitionOrigin);

        for (int i = 0; i < runtimeWaterMaterials.Count; i++)
        {
            Material mat = runtimeWaterMaterials[i];
            if (mat == null)
            {
                continue;
            }

            mat.SetColor(BaseBlockColorId, baseBlockColor);
            mat.SetFloat(TransitionProgressId, enableWaterTransition ? 0f : 1f);
            mat.SetVector(TransitionOriginId, transitionOrigin);
            mat.SetFloat(TransitionRadiusId, transitionRadius);
            mat.SetFloat(TransitionDirectionId, 1f);
        }
    }

    private void DisableWaterState()
    {
        if (!isWaterActive)
        {
            return;
        }

        isWaterActive = false;

        for (int i = 0; i < volumeColliders.Length; i++)
        {
            if (volumeColliders[i] != null)
            {
                volumeColliders[i].isTrigger = originalTriggerStates[i];
            }
        }

        RestoreOriginalMaterials();
        RestoreMeshes();

        if (HasPhysicsAuthority() && rb != null && !isSolid && (grabbable == null || !grabbable.IsHeld))
        {
            rb.isKinematic = wasKinematic;
        }

        processedBodies.Clear();
        previousBodies.Clear();
        isSolid = false;
        LeaveWater();
    }

    private void LeaveWater()
    {
        if (isPlayerInside && cachedPlayer != null)
        {
            cachedPlayer.SetWaterState(false, null);
        }
        isPlayerInside = false;

        if (activeCameraWater == this)
        {
            activeCameraWater = null;
            SetUnderwaterOverlay(false, Color.clear);
        }
    }

    public void PrepareForPickup()
    {
        if (!isWaterActive)
        {
            return;
        }

        if (!isSolid)
        {
            AudioManager.PlayAt(SfxId.WaterSolidify, transform.position);
        }

        SetSolid(true);
        sloshVelocity += Vector3.down * pickupSloshKick;
        impactAgitation = Mathf.Max(impactAgitation, pickupAgitation);
    }

    private void SetSolid(bool solid)
    {
        isSolid = solid;
        restTimer = 0f;

        for (int i = 0; i < volumeColliders.Length; i++)
        {
            if (volumeColliders[i] != null)
            {
                volumeColliders[i].isTrigger = solid ? originalTriggerStates[i] : true;
            }
        }

        if (HasPhysicsAuthority() && rb != null)
        {
            if (!solid && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.isKinematic = !solid;
            if (solid)
            {
                rb.WakeUp();
            }
        }

        if (solid)
        {
            LeaveWater();
        }
        else
        {
            SetPlayerCollisionIgnored(false);
            previousBodies.Clear();
        }
    }

    private void ApplyWaterMaterials()
    {
        if (waterShader == null)
        {
            return;
        }

        CleanupRuntimeMaterials();

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer rend = renderers[i];
            if (rend == null || rend is ParticleSystemRenderer || rend is TrailRenderer || rend is LineRenderer)
            {
                continue;
            }

            int count = rend.sharedMaterials.Length;
            MeshFilter filter = rend.GetComponent<MeshFilter>();
            Bounds local = filter != null && filter.sharedMesh != null
                ? filter.sharedMesh.bounds
                : new Bounds(Vector3.zero, Vector3.one);
            Material[] waterMats = new Material[count];
            for (int j = 0; j < count; j++)
            {
                Material mat = new Material(waterShader);
                mat.SetColor("_ShallowColor", shallowColor);
                mat.SetColor("_DeepColor", deepColor);
                mat.SetColor("_FoamColor", foamColor);
                mat.SetVector("_BoundsCenter", local.center);
                mat.SetVector("_BoundsExtents", local.extents);
                mat.SetFloat("_ImpactSpeed", rippleSpeed);
                mat.SetFloat("_ImpactFrequency", rippleFrequency);
                mat.SetFloat("_ImpactDecay", rippleDecay);
                mat.SetFloat("_ImpactSpread", rippleSpread);
                mat.SetFloat("_ImpactSharpness", rippleSharpness);
                mat.SetVector(ImpactTimesId, splashTimes);
                waterMats[j] = mat;
                runtimeWaterMaterials.Add(mat);
            }

            rend.sharedMaterials = waterMats;
        }

        if (runtimeWaterMaterials.Count > 0)
        {
            Material first = runtimeWaterMaterials[0];
            waveSpeed = first.GetFloat("_WaveSpeed");
            waveScale = first.GetFloat("_WaveScale");
            waveStrength = first.GetFloat("_WaveStrength");
        }
    }

    private void RestoreOriginalMaterials()
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && originalSharedMaterials[i] != null)
            {
                renderers[i].sharedMaterials = originalSharedMaterials[i];
            }
        }

        CleanupRuntimeMaterials();
    }

    private void CleanupRuntimeMaterials()
    {
        for (int i = 0; i < runtimeWaterMaterials.Count; i++)
        {
            if (runtimeWaterMaterials[i] != null)
            {
                Destroy(runtimeWaterMaterials[i]);
            }
        }
        runtimeWaterMaterials.Clear();
    }

    private void Update()
    {
        if (!isWaterActive)
        {
            return;
        }

        bool held = grabbable != null && grabbable.IsHeld;

        if (held && !isSolid)
        {
            SetSolid(true);
        }
        else if (!held && isSolid)
        {
            if (HasPhysicsAuthority() && rb != null && rb.isKinematic)
            {
                rb.isKinematic = false;
            }

            bool resting;
            if (rb == null)
            {
                resting = true;
            }
            else if (HasPhysicsAuthority())
            {
                resting = rb.linearVelocity.sqrMagnitude < 0.01f && rb.angularVelocity.sqrMagnitude < 0.04f;
            }
            else
            {
                resting = (transform.position - clientRestPosition).sqrMagnitude < 0.00005f;
                clientRestPosition = transform.position;
            }
            restTimer = resting ? restTimer + Time.deltaTime : 0f;
            if (restTimer > restDelay)
            {
                SetSolid(false);
            }
        }

        if (!isSolid)
        {
            CheckPlayerSubmersion();
        }
    }

    private void LateUpdate()
    {
        if (!isWaterActive)
        {
            return;
        }

        float frameDelta = Time.deltaTime;
        if (frameDelta <= 0.0001f)
        {
            return;
        }

        float dt = Mathf.Min(frameDelta, 0.033f);

        Vector3 rawVelocity = Vector3.ClampMagnitude((transform.position - lastPosition) / frameDelta, 40f);
        lastPosition = transform.position;

        Vector3 rawAngular = Vector3.ClampMagnitude(
            ExtractAngularVelocity(transform.rotation * Quaternion.Inverse(lastRotation), frameDelta), 30f);
        lastRotation = transform.rotation;

        float follow = 1f - Mathf.Exp(-20f * dt);
        smoothVelocity = Vector3.Lerp(smoothVelocity, rawVelocity, follow);
        smoothAngularVelocity = Vector3.Lerp(smoothAngularVelocity, rawAngular, follow);

        Vector3 effectiveVelocity = smoothVelocity
            + Vector3.Cross(smoothAngularVelocity, transform.up) * rotationSloshCoupling;
        Vector3 velocityChange = Vector3.ClampMagnitude(effectiveVelocity - lastEffectiveVelocity, 3f);
        lastEffectiveVelocity = effectiveVelocity;

        Vector3 restOffset = isSolid
            ? Vector3.ClampMagnitude(Vector3.ProjectOnPlane(transform.up, Vector3.up) * tiltSlosh, maxSlosh)
            : Vector3.zero;

        sloshVelocity -= velocityChange * sloshResponse;
        sloshVelocity += (-(slosh - restOffset) * sloshStiffness - sloshVelocity * sloshDamping) * dt;
        slosh += sloshVelocity * dt;

        if (slosh.sqrMagnitude > maxSlosh * maxSlosh)
        {
            slosh = Vector3.ClampMagnitude(slosh, maxSlosh);
            Vector3 outward = slosh.normalized;
            float outwardSpeed = Vector3.Dot(sloshVelocity, outward);
            if (outwardSpeed > 0f)
            {
                sloshVelocity -= outward * outwardSpeed;
            }
        }

        float carryTarget = isSolid
            ? Mathf.Clamp01(smoothVelocity.magnitude * carryLinearAgitation
                + smoothAngularVelocity.magnitude * carryAngularAgitation)
            : 0f;
        carryAgitation = Mathf.Lerp(carryAgitation, carryTarget, 1f - Mathf.Exp(-(carryTarget > carryAgitation ? 10f : 3f) * dt));
        impactAgitation *= Mathf.Exp(-agitationDecay * dt);

        float sloshAgitation = Mathf.Clamp01(sloshVelocity.magnitude + slosh.magnitude * 4f);
        float targetAgitation = Mathf.Clamp01(sloshAgitation + carryAgitation + impactAgitation);
        currentAgitation = Mathf.Lerp(currentAgitation, targetAgitation,
            1f - Mathf.Exp(-(targetAgitation > currentAgitation ? 14f : 4f) * dt));

        float now = Time.timeSinceLevelLoad;
        for (int i = 0; i < SplashSlotCount; i++)
        {
            SplashSlot slot = splashSlots[i];
            bool live = slot.amplitude > 0f && now - slot.startTime < rippleLifetime;
            if (live)
            {
                Vector3 world = transform.TransformPoint(slot.localPosition);
                splashWorld[i] = new Vector4(world.x, world.y, world.z, slot.amplitude);
            }
            else
            {
                splashWorld[i] = Vector4.zero;
            }
            splashTimes[i] = slot.startTime;
        }

        float deformForce = (contactTargetSquash - deformAmount) * deformSpringStiffness - deformVelocity * deformSpringDamping;
        deformVelocity += deformForce * dt;
        deformAmount = Mathf.Clamp(deformAmount + deformVelocity * dt, -maxCollisionSquash, maxCollisionSquash);
        contactTargetSquash = 0f;

        if (transitionTimer < waterTransitionDuration)
        {
            transitionTimer += dt;
        }
        float transitionProgress = enableWaterTransition && waterTransitionDuration > 0.001f
            ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(transitionTimer / waterTransitionDuration))
            : 1f;

        for (int i = 0; i < runtimeWaterMaterials.Count; i++)
        {
            Material mat = runtimeWaterMaterials[i];
            if (mat == null)
            {
                continue;
            }

            mat.SetVector(SloshId, slosh);
            mat.SetFloat(AgitationId, currentAgitation);
            mat.SetVector(ImpactTimesId, splashTimes);
            mat.SetVector(DeformAxisId, deformLocalAxis);
            mat.SetFloat(DeformAmountId, deformAmount);
            mat.SetFloat(TransitionProgressId, transitionProgress);
            for (int s = 0; s < SplashSlotCount; s++)
            {
                mat.SetVector(ImpactIds[s], splashWorld[s]);
            }
        }
    }
    private static Vector3 ExtractAngularVelocity(Quaternion delta, float dt)
    {
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f)
        {
            angle -= 360f;
        }

        if (Mathf.Abs(angle) < 0.01f || float.IsNaN(axis.x) || float.IsInfinity(axis.x))
        {
            return Vector3.zero;
        }

        return axis.normalized * (angle * Mathf.Deg2Rad / dt);
    }

    private void SubdivideMeshes()
    {
        foreach (Renderer rend in renderers)
        {
            MeshFilter filter = rend != null ? rend.GetComponent<MeshFilter>() : null;
            if (filter == null || filter.sharedMesh == null)
            {
                continue;
            }

            Mesh source = filter.sharedMesh;
            if (!source.isReadable)
            {
                Debug.LogWarning(source.name + ": Import Settings'te Read/Write ac, yoksa dalga gorunmez.", this);
                continue;
            }

            swappedFilters.Add(filter);
            originalMeshes.Add(source);
            filter.sharedMesh = Subdivide(source, meshSubdivisions);
        }
    }

    private void RestoreMeshes()
    {
        for (int i = 0; i < swappedFilters.Count; i++)
        {
            if (swappedFilters[i] != null)
            {
                Destroy(swappedFilters[i].sharedMesh);
                swappedFilters[i].sharedMesh = originalMeshes[i];
            }
        }
        swappedFilters.Clear();
        originalMeshes.Clear();
    }

    private static Mesh Subdivide(Mesh source, int levels)
    {
        var vertices = new List<Vector3>(source.vertices);
        var normals = new List<Vector3>(source.normals);
        var submeshes = new List<int>[source.subMeshCount];
        for (int s = 0; s < submeshes.Length; s++)
        {
            submeshes[s] = new List<int>(source.GetTriangles(s));
        }

        int Mid(int a, int b)
        {
            vertices.Add((vertices[a] + vertices[b]) * 0.5f);
            normals.Add((normals[a] + normals[b]).normalized);
            return vertices.Count - 1;
        }

        for (int level = 0; level < levels; level++)
        {
            for (int s = 0; s < submeshes.Length; s++)
            {
                List<int> old = submeshes[s];
                var next = new List<int>(old.Count * 4);
                for (int i = 0; i < old.Count; i += 3)
                {
                    int a = old[i], b = old[i + 1], c = old[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
                }
                submeshes[s] = next;
            }
        }

        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.subMeshCount = submeshes.Length;
        for (int s = 0; s < submeshes.Length; s++)
        {
            mesh.SetTriangles(submeshes[s], s);
        }
        mesh.RecalculateBounds();
        return mesh;
    }

    private Bounds GetVolumeBounds()
    {
        bool hasBounds = false;
        Bounds combined = new Bounds(transform.position, Vector3.zero);
        for (int i = 0; i < volumeColliders.Length; i++)
        {
            Collider col = volumeColliders[i];
            if (col == null || !col.enabled)
            {
                continue;
            }

            if (!hasBounds)
            {
                combined = col.bounds;
                hasBounds = true;
            }
            else
            {
                combined.Encapsulate(col.bounds);
            }
        }
        return combined;
    }

    private bool IsOwnVolumeCollider(Collider col)
    {
        for (int i = 0; i < volumeColliders.Length; i++)
        {
            if (volumeColliders[i] == col)
            {
                return true;
            }
        }
        return false;
    }

    private bool HasSupportBelow()
    {
        Bounds bounds = GetVolumeBounds();
        float halfHeight = SupportProbeHeight * 0.5f;
        Vector3 center = new Vector3(bounds.center.x, bounds.min.y - halfHeight + 0.02f, bounds.center.z);
        Vector3 halfExtents = new Vector3(
            Mathf.Max(0.05f, bounds.extents.x * 0.9f),
            halfHeight,
            Mathf.Max(0.05f, bounds.extents.z * 0.9f));

        int count = Physics.OverlapBoxNonAlloc(center, halfExtents, supportBuffer, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider other = supportBuffer[i];
            if (other == null || other.isTrigger || IsOwnVolumeCollider(other))
            {
                continue;
            }

            if (other.GetComponentInParent<FirstPersonController>() != null)
            {
                continue;
            }

            if (other.bounds.max.y > bounds.min.y + 0.1f)
            {
                continue;
            }

            GrabbableObject otherGrabbable = other.GetComponentInParent<GrabbableObject>();
            if (otherGrabbable != null && otherGrabbable.IsHeld)
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private bool IsInsideOtherWater()
    {
        Bounds bounds = GetVolumeBounds();
        int count = Physics.OverlapBoxNonAlloc(bounds.center, bounds.extents * 0.5f, supportBuffer, Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            Collider other = supportBuffer[i];
            if (other == null || !other.isTrigger || IsOwnVolumeCollider(other))
            {
                continue;
            }

            WaterVolumeEffect otherWater = other.GetComponentInParent<WaterVolumeEffect>();
            if (otherWater != null && otherWater != this && otherWater.isWaterActive)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasPhysicsAuthority()
    {
        return NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening || NetworkManager.Singleton.IsServer;
    }

    private bool EnsurePlayer()
    {
        if (cachedPlayer == null || (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && !cachedPlayer.IsOwner))
        {
            cachedPlayer = null;
            cachedPlayerController = null;
            cachedPlayerCamera = null;

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                FirstPersonController[] players = FindObjectsByType<FirstPersonController>();
                for (int i = 0; i < players.Length; i++)
                {
                    if (players[i] != null && players[i].IsOwner)
                    {
                        cachedPlayer = players[i];
                        break;
                    }
                }
            }
            else
            {
                cachedPlayer = FindAnyObjectByType<FirstPersonController>();
            }

            if (cachedPlayer != null)
            {
                cachedPlayerController = cachedPlayer.GetComponent<CharacterController>();
                cachedPlayerCamera = cachedPlayer.GetComponentInChildren<Camera>();
            }
        }

        return cachedPlayer != null && cachedPlayerController != null;
    }

    private static Vector3 GetPlayerSample(Bounds bounds, int index, float radius)
    {
        Vector3 c = bounds.center;
        float feet = bounds.min.y + 0.05f;
        switch (index)
        {
            case 0:
                return c;
            case 1:
                return new Vector3(c.x, feet, c.z);
            case 2:
                return new Vector3(c.x, bounds.max.y - 0.05f, c.z);
            case 3:
                return new Vector3(c.x + radius, feet, c.z);
            case 4:
                return new Vector3(c.x - radius, feet, c.z);
            case 5:
                return new Vector3(c.x, feet, c.z + radius);
            default:
                return new Vector3(c.x, feet, c.z - radius);
        }
    }

    private void CheckPlayerSubmersion()
    {
        if (!EnsurePlayer())
        {
            return;
        }

        Bounds playerBounds = cachedPlayerController.bounds;
        float sampleRadius = Mathf.Min(playerBounds.extents.x, playerBounds.extents.z) * 0.7f;
        float margin = isPlayerInside ? PlayerExitMargin : 0f;

        bool overlaps = false;
        bool hasSurface = false;
        float playerBaseY = 0f;
        float playerSurfaceY = 0f;
        Vector3 playerNormal = Vector3.up;

        for (int i = 0; i < PlayerSampleCount; i++)
        {
            Vector3 sample = GetPlayerSample(playerBounds, i, sampleRadius);
            if (!TryGetSurface(sample, out float baseY, out Vector3 normal))
            {
                continue;
            }

            float surfaceY = GetSurfaceHeight(sample, baseY, normal);
            if (!hasSurface)
            {
                hasSurface = true;
                playerBaseY = baseY;
                playerSurfaceY = surfaceY;
                playerNormal = normal;
            }

            if (sample.y <= surfaceY + margin)
            {
                overlaps = true;
            }
        }

        if (overlaps != isPlayerInside)
        {
            Vector3 velocity = cachedPlayer.CurrentVelocity;
            if (hasSurface)
            {
                Vector3 splashPoint = new Vector3(playerBounds.center.x, playerBaseY, playerBounds.center.z);
                if (overlaps)
                {
                    RegisterSplash(splashPoint, playerSplashMass, velocity, playerNormal);
                }
                else if (velocity.y > 2.5f)
                {
                    RegisterSplash(splashPoint, playerSplashMass * exitSplashScale,
                        new Vector3(velocity.x, -velocity.y, velocity.z), playerNormal);
                }
            }

            if (overlaps)
            {
                AudioManager.Play(SfxId.WaterSplashIn);
            }
            else if (velocity.y > 1.8f)
            {
                AudioManager.Play(SfxId.WaterSplashOut);
            }

            isPlayerInside = overlaps;
            cachedPlayer.SetWaterState(isPlayerInside, isPlayerInside ? receiver.CurrentProperty : null,
                hasSurface ? playerSurfaceY : float.NaN);
        }

        if (isPlayerInside && hasSurface)
        {
            cachedPlayer.SetWaterSurfaceHeight(playerSurfaceY);
        }

        Vector3 camPos = cachedPlayerCamera != null ? cachedPlayerCamera.transform.position : playerBounds.center;
        bool cameraSubmerged = TryGetSurface(camPos, out float camBaseY, out Vector3 camNormal)
            && camPos.y <= GetSurfaceHeight(camPos, camBaseY, camNormal);

        if (cameraSubmerged)
        {
            activeCameraWater = this;
            SetUnderwaterOverlay(true, underwaterTint);
        }
        else if (activeCameraWater == this)
        {
            activeCameraWater = null;
            SetUnderwaterOverlay(false, Color.clear);
        }
    }

    private bool IsInsideAnyVolume(Vector3 point)
    {
        for (int i = 0; i < volumeColliders.Length; i++)
        {
            Collider col = volumeColliders[i];
            if (col != null && col.enabled && ContainsPoint(col, point))
            {
                return true;
            }
        }
        return false;
    }

    private void ResolvePlayerOverlap()
    {
        if (grabbable != null && grabbable.IsHeld)
        {
            return;
        }

        if (!EnsurePlayer())
        {
            return;
        }

        Bounds playerBounds = cachedPlayerController.bounds;
        float radius = Mathf.Min(playerBounds.extents.x, playerBounds.extents.z) * 0.7f;
        bool deep = false;
        bool any = false;

        for (int i = 0; i < PlayerSampleCount; i++)
        {
            if (!IsInsideAnyVolume(GetPlayerSample(playerBounds, i, radius)))
            {
                continue;
            }

            any = true;
            if (i <= 2)
            {
                deep = true;
            }
        }

        if (!ignoringPlayer && deep)
        {
            SetPlayerCollisionIgnored(true);
        }
        else if (ignoringPlayer && !any)
        {
            SetPlayerCollisionIgnored(false);
        }
    }

    private void SetPlayerCollisionIgnored(bool ignored)
    {
        if (ignoringPlayer == ignored)
        {
            return;
        }

        if (cachedPlayerController == null)
        {
            ignoringPlayer = false;
            return;
        }

        ignoringPlayer = ignored;
        for (int i = 0; i < volumeColliders.Length; i++)
        {
            Collider col = volumeColliders[i];
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
            {
                continue;
            }

            Physics.IgnoreCollision(col, cachedPlayerController, ignored);
        }
    }

    private static void SetUnderwaterOverlay(bool active, Color tint)
    {
        if (underwaterOverlayImage == null)
        {
            if (!active)
            {
                return;
            }

            Canvas canvas = RuntimeUIBuilder.CreateOverlayCanvas("UnderwaterOverlayCanvas", 5);
            underwaterOverlayImage = RuntimeUIBuilder.CreatePanel("UnderwaterTint", canvas.transform, tint);
            underwaterOverlayImage.raycastTarget = false;
            RuntimeUIBuilder.StretchFull(underwaterOverlayImage.rectTransform);
        }

        underwaterOverlayImage.color = tint;
        underwaterOverlayImage.gameObject.SetActive(active);
    }

    private void FixedUpdate()
    {
        if (!isWaterActive)
        {
            return;
        }

        if (isSolid)
        {
            ResolvePlayerOverlap();
            return;
        }

        if (!HasPhysicsAuthority())
        {
            return;
        }

        if (rb != null && !wasKinematic && (grabbable == null || !grabbable.IsHeld) && !HasSupportBelow() && !IsInsideOtherWater())
        {
            SetSolid(true);
            return;
        }

        HashSet<Rigidbody> swap = previousBodies;
        previousBodies = processedBodies;
        processedBodies = swap;
        processedBodies.Clear();

        for (int i = 0; i < volumeColliders.Length; i++)
        {
            Collider water = volumeColliders[i];
            if (water == null || !water.enabled)
            {
                continue;
            }

            int count = OverlapVolume(water);

            for (int j = 0; j < count; j++)
            {
                Collider other = overlapBuffer[j];
                Rigidbody body = other.attachedRigidbody;
                if (body == null || body == rb || body.isKinematic
                    || Physics.GetIgnoreLayerCollision(water.gameObject.layer, other.gameObject.layer)
                    || !processedBodies.Add(body))
                {
                    continue;
                }

                GrabbableObject heldObject = body.GetComponent<GrabbableObject>();
                if (heldObject != null && heldObject.IsHeld)
                {
                    processedBodies.Remove(body);
                    continue;
                }

                if (!previousBodies.Contains(body))
                {
                    HandleBodyEntry(body);
                }

                ApplyWaterForces(body);
            }
        }
    }

    private int OverlapVolume(Collider water)
    {
        if (water is BoxCollider box)
        {
            Transform t = box.transform;
            Vector3 scale = t.lossyScale;
            Vector3 half = Vector3.Scale(box.size * 0.5f,
                new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            return Physics.OverlapBoxNonAlloc(t.TransformPoint(box.center), half, overlapBuffer, t.rotation, ~0,
                QueryTriggerInteraction.Ignore);
        }

        Bounds area = water.bounds;
        return Physics.OverlapBoxNonAlloc(area.center, area.extents, overlapBuffer, Quaternion.identity, ~0,
            QueryTriggerInteraction.Ignore);
    }

    private void HandleBodyEntry(Rigidbody body)
    {
        Vector3 com = body.worldCenterOfMass;
        if (!TryGetSurface(com, out float baseY, out Vector3 normal))
        {
            return;
        }

        Vector3 splashPoint = new Vector3(com.x, baseY, com.z);
        float strength = RegisterSplash(splashPoint, body.mass, body.linearVelocity, normal);
        if (strength > 0f && Time.time >= nextBodySplashSfxTime)
        {
            AudioManager.PlayAt(SfxId.WaterSplashIn, splashPoint, Mathf.Clamp(strength, 0.35f, 1f));
            nextBodySplashSfxTime = Time.time + 0.12f;
        }
    }

    private float RegisterSplash(Vector3 surfacePoint, float mass, Vector3 velocity, Vector3 normal)
    {
        float inward = Mathf.Max(0f, Vector3.Dot(velocity, -normal));
        Vector3 tangential = Vector3.ProjectOnPlane(velocity, normal);
        float speed = Mathf.Sqrt(inward * inward + tangential.sqrMagnitude * 0.09f);
        if (speed < minSplashSpeed)
        {
            return 0f;
        }

        float energy = 0.5f * mass * speed * speed;
        float strength = 1f - Mathf.Exp(-energy / Mathf.Max(splashEnergyReference, 0.01f));
        if (strength < 0.03f)
        {
            return 0f;
        }

        AddSplash(surfacePoint, Mathf.Lerp(0.015f, maxSplashHeight, strength));
        impactAgitation = Mathf.Min(1f, impactAgitation + strength * splashAgitationGain);
        return strength;
    }

    private void AddSplash(Vector3 worldPoint, float amplitude)
    {
        splashSlots[splashCursor] = new SplashSlot
        {
            localPosition = transform.InverseTransformPoint(worldPoint),
            startTime = Time.timeSinceLevelLoad,
            amplitude = amplitude
        };
        splashCursor = (splashCursor + 1) % SplashSlotCount;
    }

    private void ApplyWaterForces(Rigidbody body)
    {
        PropertyDefinition prop = receiver.CurrentProperty;

        bodyColliders.Clear();
        body.GetComponentsInChildren(false, bodyColliders);

        int usable = 0;
        float totalVolume = 0f;
        Bounds combined = default;

        for (int i = 0; i < bodyColliders.Count && usable < MaxBodyColliders; i++)
        {
            Collider c = bodyColliders[i];
            if (c == null || c.isTrigger || !c.enabled || c.attachedRigidbody != body)
            {
                continue;
            }

            float volume = EstimateVolume(c);
            usableColliders[usable] = c;
            colliderVolumes[usable] = volume;
            totalVolume += volume;
            if (usable == 0)
            {
                combined = c.bounds;
            }
            else
            {
                combined.Encapsulate(c.bounds);
            }
            usable++;
        }

        if (usable == 0 || totalVolume <= 0.0001f)
        {
            return;
        }

        float mass = Mathf.Max(body.mass, 0.0001f);
        float buoyancy = prop.waterBuoyancyForce;
        if (massAffectsBuoyancy)
        {
            buoyancy = waterDensity * totalVolume * Physics.gravity.magnitude / mass;
        }

        float dt = Time.fixedDeltaTime;
        float maxDamping = 0.5f / dt;
        float totalSubmersion = 0f;

        for (int ci = 0; ci < usable; ci++)
        {
            Collider shape = usableColliders[ci];
            float share = colliderVolumes[ci] / totalVolume;
            Bounds bounds = shape.bounds;
            BoxCollider box = shape as BoxCollider;

            float cellHeight;
            if (box != null)
            {
                Transform bt = box.transform;
                Vector3 sc = bt.lossyScale;
                cellHeight = 0.5f * (Mathf.Abs(bt.right.y) * Mathf.Abs(box.size.x * sc.x)
                    + Mathf.Abs(bt.up.y) * Mathf.Abs(box.size.y * sc.y)
                    + Mathf.Abs(bt.forward.y) * Mathf.Abs(box.size.z * sc.z));
            }
            else
            {
                cellHeight = bounds.size.y * 0.5f;
            }
            cellHeight = Mathf.Max(cellHeight, 0.05f);

            for (int i = 0; i < 8; i++)
            {
                Vector3 offset = new Vector3(
                    (i & 1) == 0 ? -0.25f : 0.25f,
                    (i & 2) == 0 ? -0.25f : 0.25f,
                    (i & 4) == 0 ? -0.25f : 0.25f);

                Vector3 point = box != null
                    ? box.transform.TransformPoint(box.center + Vector3.Scale(box.size, offset))
                    : bounds.center + Vector3.Scale(bounds.size, offset);

                if (!TryGetSurface(point, out float baseY, out Vector3 normal))
                {
                    continue;
                }

                float surfaceY = GetSurfaceHeight(point, baseY, normal);
                float submersion = Mathf.Clamp01((surfaceY - (point.y - cellHeight * 0.5f)) / cellHeight);
                if (submersion <= 0f)
                {
                    continue;
                }

                float weight = share * submersion * 0.125f;
                totalSubmersion += weight;

                Vector3 velocity = body.GetPointVelocity(point);
                float damping = Mathf.Min(prop.waterLinearDrag + quadraticDrag * velocity.magnitude, maxDamping);
                Vector3 drag = -velocity * damping;
                drag.y = -velocity.y * Mathf.Min(damping * verticalDamping, maxDamping);

                Vector3 acceleration = (Vector3.up * buoyancy + drag) * weight;
                body.AddForceAtPosition(acceleration * mass, point, ForceMode.Force);
            }
        }

        float fraction = Mathf.Clamp01(totalSubmersion);
        float partial = 4f * fraction * (1f - fraction);

        float bodyHeight = Mathf.Max(combined.size.y, 0.1f);
        float critical = 2f * Mathf.Sqrt(Mathf.Max(buoyancy, 0f) / bodyHeight);
        float waterlineDamping = Mathf.Min(critical * prop.waterSurfaceTension * partial, 0.6f / dt);
        if (waterlineDamping > 0f)
        {
            body.AddForce(Vector3.down * (body.linearVelocity.y * waterlineDamping), ForceMode.Acceleration);
        }

        Vector3 angular = body.angularVelocity;
        float angularDamping = prop.waterAngularDrag
            * (1f + 0.25f * angular.magnitude)
            * (1f + prop.waterSurfaceTension * partial);
        body.angularVelocity = angular * Mathf.Clamp01(1f - angularDamping * fraction * dt);

        if (fraction > 0.05f
            && body.linearVelocity.magnitude < settleSpeed
            && body.angularVelocity.magnitude < settleSpeed)
        {
            float k = Mathf.Clamp01(settleDamping * dt);
            body.linearVelocity *= 1f - k;
            body.angularVelocity *= 1f - k;
        }
    }

    private static float EstimateVolume(Collider c)
    {
        Vector3 s = c.transform.lossyScale;
        float ax = Mathf.Abs(s.x);
        float ay = Mathf.Abs(s.y);
        float az = Mathf.Abs(s.z);

        if (c is BoxCollider box)
        {
            return Mathf.Abs(box.size.x * ax * box.size.y * ay * box.size.z * az);
        }

        if (c is SphereCollider sphere)
        {
            float r = sphere.radius * Mathf.Max(ax, Mathf.Max(ay, az));
            return 4f / 3f * Mathf.PI * r * r * r;
        }

        if (c is CapsuleCollider capsule)
        {
            float axisScale;
            float radiusScale;
            switch (capsule.direction)
            {
                case 0:
                    axisScale = ax;
                    radiusScale = Mathf.Max(ay, az);
                    break;
                case 2:
                    axisScale = az;
                    radiusScale = Mathf.Max(ax, ay);
                    break;
                default:
                    axisScale = ay;
                    radiusScale = Mathf.Max(ax, az);
                    break;
            }

            float r = capsule.radius * radiusScale;
            float cylinder = Mathf.Max(capsule.height * axisScale - 2f * r, 0f);
            return Mathf.PI * r * r * cylinder + 4f / 3f * Mathf.PI * r * r * r;
        }

        Vector3 size = c.bounds.size;
        return Mathf.Max(size.x * size.y * size.z * 0.6f, 0.0001f);
    }

    private static bool ContainsPoint(Collider col, Vector3 point)
    {
        if (col is BoxCollider box)
        {
            Vector3 local = box.transform.InverseTransformPoint(point) - box.center;
            Vector3 half = box.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        if (col is MeshCollider mesh && !mesh.convex)
        {
            return col.bounds.Contains(point);
        }

        return (col.ClosestPoint(point) - point).sqrMagnitude < 0.000001f;
    }

    private bool TryGetSurface(Vector3 point, out float baseY, out Vector3 normal)
    {
        for (int i = 0; i < volumeColliders.Length; i++)
        {
            Collider water = volumeColliders[i];
            if (water == null || !water.enabled)
            {
                continue;
            }

            Bounds area = water.bounds;
            Ray ray = new Ray(new Vector3(point.x, area.max.y + 0.25f, point.z), Vector3.down);
            if (!water.Raycast(ray, out RaycastHit hit, area.size.y + 0.5f))
            {
                continue;
            }

            Vector3 probe = new Vector3(point.x, Mathf.Min(point.y, hit.point.y - 0.005f), point.z);
            if (!ContainsPoint(water, probe))
            {
                continue;
            }

            baseY = hit.point.y;
            normal = hit.normal;
            return true;
        }

        baseY = 0f;
        normal = Vector3.up;
        return false;
    }

    private float GetSurfaceHeight(Vector3 point, float baseY, Vector3 normal)
    {
        return baseY + GetSurfaceOffset(new Vector3(point.x, baseY, point.z), normal);
    }

    private float GetSurfaceOffset(Vector3 surfacePoint, Vector3 normal)
    {
        if (runtimeWaterMaterials.Count == 0)
        {
            return 0f;
        }

        float t = Time.timeSinceLevelLoad;
        Vector3 n = normal.normalized;

        Vector3 w = new Vector3(
            Mathf.Pow(Mathf.Abs(n.x), 4f),
            Mathf.Pow(Mathf.Abs(n.y), 4f),
            Mathf.Pow(Mathf.Abs(n.z), 4f));
        w /= Mathf.Max(w.x + w.y + w.z, 0.0001f);

        float pattern = w.y * WavePattern(surfacePoint.x, surfacePoint.z, t)
            + w.x * WavePattern(surfacePoint.z, surfacePoint.y, t)
            + w.z * WavePattern(surfacePoint.x, surfacePoint.y, t);

        float topWeight = 0.6f + 0.4f * Mathf.Clamp01(n.y);
        float displacement = pattern * waveStrength * (1f + currentAgitation * 1.5f)
            + EvaluateSplashes(surfacePoint, t) * topWeight;

        Vector3 sloshDir = slosh / Mathf.Max(slosh.magnitude, 0.0001f);
        float side = Vector3.Dot(n, sloshDir);
        Vector3 sloshShift = slosh * (0.4f + 0.6f * Mathf.Clamp01(side));
        displacement += Vector3.Dot(sloshShift, n);

        return displacement / Mathf.Max(n.y, 0.35f);
    }

    private float WavePattern(float x, float z, float t)
    {
        float w1 = Mathf.Sin(x * waveScale + t * waveSpeed) * Mathf.Cos(z * waveScale - t * waveSpeed * 0.8f);
        float w2 = Mathf.Sin((x + z) * (waveScale * 1.7f) - t * (waveSpeed * 1.3f)) * 0.5f;
        float w3 = Mathf.Cos((x - z) * (waveScale * 2.3f) + t * (waveSpeed * 0.9f)) * 0.25f;
        return (w1 + w2 + w3) / 1.75f;
    }

    private float EvaluateSplashes(Vector3 p, float now)
    {
        float sum = 0f;
        for (int i = 0; i < SplashSlotCount; i++)
        {
            Vector4 s = splashWorld[i];
            if (s.w <= 0.00001f)
            {
                continue;
            }

            float age = now - splashTimes[i];
            if (age < 0f)
            {
                continue;
            }

            float d = Vector3.Distance(p, new Vector3(s.x, s.y, s.z));
            float x = d - age * rippleSpeed;
            float packet = Mathf.Exp(-x * x * rippleSharpness);
            float wave = -Mathf.Cos(x * rippleFrequency);
            float amplitude = s.w * Mathf.Exp(-age * rippleDecay) / (1f + d * rippleSpread);
            sum += wave * packet * amplitude;
        }
        return sum;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isWaterActive || collision == null || collision.contactCount == 0)
        {
            return;
        }

        ContactPoint contact = collision.GetContact(0);
        float impactSpeed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal));
        if (impactSpeed < 0.4f)
        {
            return;
        }

        Vector3 localNormal = transform.InverseTransformDirection(contact.normal).normalized;
        if (localNormal.sqrMagnitude > 0.001f)
        {
            deformLocalAxis = Vector3.Slerp(deformLocalAxis, localNormal, 0.85f).normalized;
        }

        float impulseSquash = Mathf.Clamp(impactSpeed * collisionSquashGain, 0f, maxCollisionSquash);
        deformVelocity += impulseSquash * 18f;
        sloshVelocity -= contact.normal * Mathf.Clamp(impactSpeed * 0.35f, 0f, 3f);
        impactAgitation = Mathf.Min(1f, impactAgitation + Mathf.Clamp01(impactSpeed / 10f) * 0.7f);

        AddSplash(contact.point, Mathf.Clamp(impactSpeed * 0.012f, 0.02f, maxSplashHeight));
    }

    private void OnCollisionStay(Collision collision)
    {
        if (!isWaterActive || collision == null || collision.contactCount == 0)
        {
            return;
        }

        ContactPoint contact = collision.GetContact(0);
        Vector3 localNormal = transform.InverseTransformDirection(contact.normal).normalized;
        if (localNormal.sqrMagnitude > 0.001f)
        {
            deformLocalAxis = Vector3.Slerp(deformLocalAxis, localNormal, 6f * Time.fixedDeltaTime).normalized;
        }

        contactTargetSquash = Mathf.Max(contactTargetSquash, restingSpreadSquash);
    }

    private float CalculateMaxRadiusFromOrigin(Vector3 origin)
    {
        float maxDist = 0.5f;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
            {
                continue;
            }

            Bounds b = renderers[i].bounds;
            Vector3 min = b.min;
            Vector3 max = b.max;
            for (int c = 0; c < 8; c++)
            {
                Vector3 corner = new Vector3(
                    (c & 1) == 0 ? min.x : max.x,
                    (c & 2) == 0 ? min.y : max.y,
                    (c & 4) == 0 ? min.z : max.z);
                maxDist = Mathf.Max(maxDist, Vector3.Distance(origin, corner));
            }
        }
        return maxDist;
    }
}