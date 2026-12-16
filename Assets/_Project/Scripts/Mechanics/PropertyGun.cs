using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum InvalidGunActionType
{
    EmptyAbsorbTarget,
    MissingInjectTarget
}

public class PropertyGun : NetworkBehaviour
{
    [Header("References")]
    [Tooltip("Nisan isinin cikacagi oyuncu kamerasi.")]
    [SerializeField] private Camera playerCamera;
    [Tooltip("Etkilesim ve kilitli tutus durumunu takip eden bilesen.")]
    [SerializeField] private PlayerInteraction playerInteraction;
    [Tooltip("Atis sirasinda FOV darbe etkisi uygulanacak oyuncu kontrolcusu.")]
    [SerializeField] private FirstPersonController playerController;
    [Tooltip("Ozellik rengini ve gecis dalgasini gosteren silah cekirdegi renderer.")]
    [SerializeField] private Renderer weaponCoreRenderer;
    [Tooltip("Cekirdek gecis dalgasinin on baslangic noktasi.")]
    [SerializeField] private Transform coreFrontPoint;
    [Tooltip("Cekirdek gecis dalgasinin arka bitis noktasi.")]
    [SerializeField] private Transform coreBackPoint;
    [Tooltip("Absorb, Release ve Electric Tether enerji akislarinin baglandigi namlu ucu noktasi.")]
    [SerializeField] private Transform muzzlePoint;
    [SerializeField] private Transform worldMuzzlePoint;

    [Header("Gun Settings")]
    [Tooltip("Silahin ozellik cekme/birakma menzili.")]
    [SerializeField] private float range = 12f;
    [Tooltip("Silahin hedefleyebilecegi PropertyReceiver nesnelerinin katman maskesi.")]
    [SerializeField] private LayerMask targetMask;
    [Tooltip("Silahta hic ozellik tutulmadiginda cekirdegin alacagi renk.")]
    [SerializeField] private Color emptyCoreColor = new Color(0.2f, 0.2f, 0.25f, 1f);
    [SerializeField] private PropertyDefinition[] propertyDefinitions;

    [Header("Core Transition")]
    [Tooltip("Cekirdek renk gecisinde kullanilacak shader.")]
    [SerializeField] private Shader transitionShader;
    [Tooltip("Cekirdek renk gecis animasyonunun suresi (saniye).")]
    [SerializeField] private float coreTransitionDuration = 0.35f;
    [Tooltip("Cekirdek gecis dalgasinin parlak kenar genisligi.")]
    [SerializeField] private float coreEdgeWidth = 0.06f;
    [Tooltip("Cekirdekte ozellik varken uygulanacak emisyon gucu.")]
    [SerializeField] private float coreEmissionStrength = 2.2f;

    [Header("Stream Animation")]
    [Tooltip("Absorb ve Release enerji cizgilerinde kullanilacak materyal.")]
    [SerializeField] private Material streamMaterial;
    [Tooltip("Enerji akis cizgisinin ekranda kalma suresi (saniye).")]
    [SerializeField] private float streamDuration = 0.28f;
    [Tooltip("Enerji akis cizgisinin baslangic kalinligi.")]
    [SerializeField] private float streamStartWidth = 0.09f;
    [Tooltip("Enerji akis cizgisinin bitis kalinligi.")]
    [SerializeField] private float streamEndWidth = 0.015f;
    [Tooltip("Enerji akis cizgisinin yukari dogru kavis yuksekligi.")]
    [SerializeField] private float streamArcHeight = 0.18f;
    [Tooltip("Enerji akis cizgisini olusturan segment sayisi.")]
    [SerializeField] private int streamSegments = 18;

    [Header("Electric Tether Effect")]
    [Tooltip("Tutulan nesneye ozel elektrik isininin cikis noktasi. Bos birakilirsa namlu/ortak nokta kullanilir.")]
    [SerializeField] private Transform tetherOriginPoint;
    [Tooltip("Elektrik isini cizgisinde kullanilacak materyal. Bos ise otomatik olusturulur.")]
    [SerializeField] private Material tetherMaterial;
    [Tooltip("Elektrik isininin ana rengi.")]
    [SerializeField] private Color tetherColor = new Color(0.35f, 0.85f, 1f, 1f);
    [Tooltip("Elektrik isininin parlaklik/emisyon carpani.")]
    [SerializeField] private float tetherEmissionIntensity = 2.4f;
    [Tooltip("Elektrik isinini olusturan kirilim/nokta sayisi.")]
    [SerializeField] private int tetherSegments = 24;
    [Tooltip("Elektrik isininin temel kalinligi.")]
    [SerializeField] private float tetherBaseWidth = 0.022f;
    [Tooltip("Elektrik isininin saga/sola ve asagi/yukari titresim genisligi.")]
    [SerializeField] private float jitterAmplitude = 0.045f;
    [Tooltip("Elektrik isininin titresim hizi.")]
    [SerializeField] private float jitterFrequency = 48f;

    [Header("Tether Curve & Spring")]
    [Tooltip("Bagin namlu yonunde ne kadar uzayarak ciktigi (mesafeye oranla).")]
    [SerializeField] private float tetherForwardStrength = 0.45f;
    [Tooltip("S kavisinin ikinci yarisinin ters yone bukulme miktari.")]
    [SerializeField] private float tetherSCurveStrength = 0.6f;
    [Tooltip("Esnek kablo yayinin sertligi. Dusuk deger daha fazla gecikme yaratir.")]
    [SerializeField] private float tetherSpringStiffness = 140f;
    [Tooltip("Esnek kablo yayinin sonumlemesi. Dusuk deger daha fazla salinim yaratir.")]
    [SerializeField] private float tetherSpringDamping = 14f;
    [Tooltip("Bag boyunca ayni anda gorunen enerji dalgasi sayisi.")]
    [SerializeField] private float tetherPulseCount = 2f;
    [Tooltip("Enerji dalgalarinin nesneye dogru akis hizi.")]
    [SerializeField] private float tetherPulseSpeed = 1.8f;

    [Header("Recoil & FOV Juice")]
    [Tooltip("Atis sirasinda namlunun yukari kalkma acisi.")]
    [SerializeField] private float recoilUpAngle = 7f;
    [Tooltip("Atis sirasinda namlunun geri tepme mesafesi.")]
    [SerializeField] private float recoilKickBack = 0.04f;
    [Tooltip("Geri tepmenin normal pozisyona donme hizi.")]
    [SerializeField] private float recoilRecoverySpeed = 14f;
    [Tooltip("Absorb yapildiginda kameraya uygulanan FOV darbesi.")]
    [SerializeField] private float absorbFovImpulse = -4f;
    [Tooltip("Release yapildiginda kameraya uygulanan FOV darbesi.")]
    [SerializeField] private float injectFovImpulse = 6f;

    [Header("Invalid Action Feedback")]
    [Tooltip("Gecersiz aksiyon geri bildiriminin tekrar tetiklenebilmesi icin gereken bekleme suresi (saniye).")]
    [SerializeField] private float invalidFeedbackCooldown = 0.2f;
    [Tooltip("Gecersiz aksiyonda namlu ucunun sag/sola sallanma acisi (derece). Silahin ortasi sabit kalir.")]
    [SerializeField] private float invalidFeedbackPitch = 6f;
    [Tooltip("Gecersiz aksiyonda namlu ucunun sallanma hizi (Hz).")]
    [SerializeField] private float invalidFeedbackFrequency = 9f;
    [Tooltip("Gecersiz aksiyon sallanmasinin sonumlenip bitme suresi (saniye).")]
    [SerializeField] private float invalidFeedbackDuration = 0.28f;
    [Tooltip("Sallanmanin eksen noktasi (silahin ortasi). Bos birakilirsa muzzlePoint ile arka nokta (coreBackPoint, yoksa silah pivotu) arasindaki orta nokta kullanilir.")]
    [SerializeField] private Transform invalidFeedbackPivot;

    public event Action<PropertyDefinition> OnStoredPropertyChanged;
    public event Action<string> OnGunPromptChanged;
    public event Action<InvalidGunActionType> OnInvalidGunAction;

    private enum GunActionKind
    {
        Absorb,
        Swap,
        Release
    }

    private readonly NetworkVariable<ObjectPropertyType> networkStoredProperty =
        new NetworkVariable<ObjectPropertyType>(
            ObjectPropertyType.None,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

    private PropertyDefinition storedProperty;
    private string currentGunPrompt = string.Empty;
    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;
    private Vector3 currentRecoilOffset;
    private float currentRecoilPitch;
    private float nextInvalidFeedbackTime;
    private float invalidWobbleStartTime;
    private bool isInvalidWobbleActive;
    private Vector3 wobblePivotLocal;

    private const int MaxRayHits = 32;
    private readonly RaycastHit[] hitBuffer = new RaycastHit[MaxRayHits];

    private Material coreMaterial;
    private Color currentCoreColor;
    private Color startCoreColor;
    private Color targetCoreColor;
    private float currentCoreEmission;
    private float startCoreEmission;
    private float targetCoreEmission;
    private float coreTransitionTimer;
    private bool isCoreTransitioning;
    private bool isCoreTransitionFromBack;

    private GameObject tetherObject;
    private LineRenderer tetherLine;
    private Material runtimeTetherMaterial;
    private LineRenderer tetherCoreLine;
    private Material runtimeTetherCoreMaterial;
    private Vector3 tetherControlA;
    private Vector3 tetherControlB;
    private Vector3 tetherVelocityA;
    private Vector3 tetherVelocityB;
    private bool isTetherSimulated;

    private const int WidthKeyCount = 32;
    private const int GradientKeyCount = 8;
    private readonly Keyframe[] tetherWidthKeys = new Keyframe[WidthKeyCount];
    private readonly GradientColorKey[] tetherColorKeys = new GradientColorKey[GradientKeyCount];
    private readonly GradientAlphaKey[] tetherAlphaKeys = new GradientAlphaKey[GradientKeyCount];
    private readonly AnimationCurve tetherWidthCurve = new AnimationCurve();
    private Gradient tetherGradient;

    private readonly List<GameObject> activeStreamObjects = new List<GameObject>();
    private readonly List<Material> activeStreamMaterials = new List<Material>();

    public PropertyDefinition StoredProperty => storedProperty;
    public bool IsControlledLocally => IsSpawned
        ? IsOwner
        : (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening);

    private void Awake()
    {
        initialLocalPosition = transform.localPosition;
        initialLocalRotation = transform.localRotation;

        Vector3 pivotWorld = ResolveWobblePivotWorld();
        wobblePivotLocal = Vector3.Scale(transform.InverseTransformPoint(pivotWorld), transform.localScale);

        if (playerController == null && playerInteraction != null)
        {
            playerController = playerInteraction.GetComponent<FirstPersonController>();
        }

        if (transitionShader == null)
        {
            transitionShader = Shader.Find("Puzzy/PropertyTransition");
        }

        PropertyRegistry.RegisterRange(propertyDefinitions);
        InitializeCoreMaterial();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        int weaponLayer = LayerMask.NameToLayer("WeaponViewmodel");
        if (weaponLayer < 0)
        {
            weaponLayer = 8;
        }
        SetLayerRecursively(gameObject, IsOwner ? weaponLayer : 0);

        networkStoredProperty.OnValueChanged += HandleNetworkStoredPropertyChanged;

        if (IsServer)
        {
            ObjectPropertyType initialType = storedProperty != null ? storedProperty.propertyType : ObjectPropertyType.None;
            networkStoredProperty.Value = initialType;
        }

        ApplySyncedCoreVisual(networkStoredProperty.Value);

        if (IsOwner)
        {
            InteractionUI.BindLocalPlayer(playerInteraction, this);
            LevelFlowController.BindLocalPropertyGun(this);
            TutorialPanelController.BindLocalPlayer(playerController, this);
            UpdateGunActionPrompt();
        }
    }

    public override void OnNetworkDespawn()
    {
        networkStoredProperty.OnValueChanged -= HandleNetworkStoredPropertyChanged;
        SetTetherActive(false);
        base.OnNetworkDespawn();
    }

    private static void SetLayerRecursively(GameObject root, int layer)
    {
        if (root == null)
        {
            return;
        }

        root.layer = layer;
        Transform rootTransform = root.transform;
        for (int i = 0; i < rootTransform.childCount; i++)
        {
            SetLayerRecursively(rootTransform.GetChild(i).gameObject, layer);
        }
    }

    private void ApplySyncedCoreVisual(ObjectPropertyType propertyType)
    {
        PropertyDefinition resolved = PropertyRegistry.Resolve(propertyType);
        storedProperty = resolved;

        if (resolved != null)
        {
            StartCoreTransition(resolved.propertyColor, coreEmissionStrength, resolved.propertyColor, false, true);
        }
        else
        {
            StartCoreTransition(emptyCoreColor, 0f, emptyCoreColor, false, true);
        }
    }

    private void HandleNetworkStoredPropertyChanged(ObjectPropertyType previousValue, ObjectPropertyType newValue)
    {
        storedProperty = PropertyRegistry.Resolve(newValue);

        if (IsOwner)
        {
            OnStoredPropertyChanged?.Invoke(storedProperty);
            UpdateGunActionPrompt();
            playerInteraction?.RefreshCurrentTargetPrompt();
        }
    }

    private void Start()
    {
        if (IsSpawned)
        {
            ApplySyncedCoreVisual(networkStoredProperty.Value);
        }
        else
        {
            StartCoreTransition(emptyCoreColor, 0f, emptyCoreColor, false, true);
        }

        if (IsControlledLocally)
        {
            UpdateGunActionPrompt();
        }
    }

    public void ResetForSceneLoad()
    {
        StopAllCoroutines();
        CleanupAllStreams();
        SetTetherActive(false);
        storedProperty = null;
        currentRecoilOffset = Vector3.zero;
        currentRecoilPitch = 0f;
        isInvalidWobbleActive = false;

        if (IsSpawned && IsServer)
        {
            networkStoredProperty.Value = ObjectPropertyType.None;
        }

        StartCoreTransition(emptyCoreColor, 0f, emptyCoreColor, false, true);

        if (IsControlledLocally)
        {
            OnStoredPropertyChanged?.Invoke(null);
            UpdateGunActionPrompt();
        }
    }

    private void Update()
    {
        UpdateCoreTransition();

        if (!IsControlledLocally || SceneManager.GetActiveScene().name == SceneFlowManager.MainMenuScene)
        {
            return;
        }

        UpdateWeaponRecoil();
        UpdateGunActionPrompt();

        if (Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked || Mouse.current == null)
        {
            return;
        }

        if (playerInteraction != null && playerInteraction.HasLockedTarget)
        {
            return;
        }

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            TryAbsorbOrSwap();
        }
        else if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryInject();
        }
    }

    private void LateUpdate()
    {
        if (SceneManager.GetActiveScene().name == SceneFlowManager.MainMenuScene)
        {
            SetTetherActive(false);
            return;
        }

        if (!IsControlledLocally && !IsSpawned)
        {
            SetTetherActive(false);
            return;
        }

        UpdateElectricTether();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        CleanupAllStreams();
        SetTetherActive(false);
    }

    public override void OnDestroy()
    {
        CleanupAllStreams();

        if (runtimeTetherMaterial != null)
        {
            Destroy(runtimeTetherMaterial);
        }

        if (runtimeTetherCoreMaterial != null)
        {
            Destroy(runtimeTetherCoreMaterial);
        }

        if (tetherObject != null)
        {
            Destroy(tetherObject);
        }

        if (coreMaterial != null)
        {
            Destroy(coreMaterial);
        }

        base.OnDestroy();
    }

    private void EnsureTetherInitialized()
    {
        if (tetherObject != null && tetherLine != null && tetherCoreLine != null)
        {
            return;
        }

        tetherGradient = new Gradient();
        tetherObject = new GameObject($"{gameObject.name}_ElectricTether");
        tetherLine = tetherObject.AddComponent<LineRenderer>();
        ConfigureEnergyLine(tetherLine);

        GameObject coreObject = new GameObject("Core");
        coreObject.transform.SetParent(tetherObject.transform, false);
        tetherCoreLine = coreObject.AddComponent<LineRenderer>();
        ConfigureEnergyLine(tetherCoreLine);

        runtimeTetherMaterial = CreateEnergyMaterial(tetherMaterial, tetherColor * tetherEmissionIntensity);
        runtimeTetherCoreMaterial = CreateEnergyMaterial(tetherMaterial, Color.Lerp(tetherColor, Color.white, 0.65f) * tetherEmissionIntensity);

        tetherLine.sharedMaterial = runtimeTetherMaterial;
        tetherCoreLine.sharedMaterial = runtimeTetherCoreMaterial;
        tetherObject.SetActive(false);
    }

    private void ConfigureEnergyLine(LineRenderer line)
    {
        line.useWorldSpace = true;
        line.numCapVertices = 6;
        line.numCornerVertices = 4;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
    }

    private Material CreateEnergyMaterial(Material template, Color color)
    {
        Material material;
        if (template != null)
        {
            material = new Material(template);
        }
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            material = new Material(shader);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }
        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }

        return material;
    }

    private void SetTetherActive(bool active)
    {
        if (!active)
        {
            isTetherSimulated = false;
        }

        if (tetherObject != null && tetherObject.activeSelf != active)
        {
            tetherObject.SetActive(active);
        }
    }

    private static Vector3 EvaluateCubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float u = 1f - t;
        return u * u * u * p0
            + 3f * u * u * t * p1
            + 3f * u * t * t * p2
            + t * t * t * p3;
    }

    private Vector3 ResolveTetherForward()
    {
        if (!gameObject.activeInHierarchy && worldMuzzlePoint != null)
        {
            return worldMuzzlePoint.forward;
        }

        if (tetherOriginPoint != null)
        {
            return tetherOriginPoint.forward;
        }

        if (muzzlePoint != null)
        {
            return muzzlePoint.forward;
        }

        return playerCamera != null ? playerCamera.transform.forward : transform.forward;
    }

    private void SimulateSpring(ref Vector3 position, ref Vector3 velocity, Vector3 target, float stiffness, float deltaTime)
    {
        float remaining = Mathf.Min(deltaTime, 0.05f);
        while (remaining > 0f)
        {
            float step = Mathf.Min(remaining, 1f / 120f);
            velocity += (target - position) * (stiffness * step);
            velocity *= Mathf.Exp(-tetherSpringDamping * step);
            position += velocity * step;
            remaining -= step;
        }
    }

    private Vector3 ResolveTetherStartPoint()
    {
        if (tetherOriginPoint != null)
        {
            return tetherOriginPoint.position;
        }

        if (muzzlePoint != null)
        {
            return muzzlePoint.position;
        }

        if (playerInteraction != null && playerInteraction.TetherOriginPoint != null)
        {
            return playerInteraction.TetherOriginPoint.position;
        }

        Transform refCam = playerCamera != null ? playerCamera.transform : transform;
        return refCam.position
            + refCam.right * 0.22f
            + refCam.up * -0.18f
            + refCam.forward * 0.45f;
    }

    private void UpdateElectricTether()
    {
        if (playerInteraction == null || !playerInteraction.TryGetHeldGrabWorldPoint(out Vector3 endPoint))
        {
            SetTetherActive(false);
            return;
        }

        EnsureTetherInitialized();
        SetTetherActive(true);

        Transform refCam = playerCamera != null ? playerCamera.transform : transform;
        Vector3 startPoint = ResolveTetherStartPoint();
        float distance = Vector3.Distance(startPoint, endPoint);
        Vector3 forward = ResolveTetherForward();

        Vector3 targetA = startPoint + forward * (distance * tetherForwardStrength);
        Vector3 bend = targetA - Vector3.Lerp(startPoint, endPoint, 1f / 3f);
        bend = Vector3.ProjectOnPlane(bend, (endPoint - startPoint).normalized);
        Vector3 targetB = Vector3.Lerp(startPoint, endPoint, 2f / 3f) - bend * tetherSCurveStrength;

        if (!isTetherSimulated)
        {
            tetherControlA = targetA;
            tetherControlB = targetB;
            tetherVelocityA = Vector3.zero;
            tetherVelocityB = Vector3.zero;
            isTetherSimulated = true;
        }

        SimulateSpring(ref tetherControlA, ref tetherVelocityA, targetA, tetherSpringStiffness * 1.8f, Time.deltaTime);
        SimulateSpring(ref tetherControlB, ref tetherVelocityB, targetB, tetherSpringStiffness, Time.deltaTime);

        float maxLag = Mathf.Max(0.25f, distance * 0.5f);
        tetherControlA = targetA + Vector3.ClampMagnitude(tetherControlA - targetA, maxLag);
        tetherControlB = targetB + Vector3.ClampMagnitude(tetherControlB - targetB, maxLag);

        int count = Mathf.Max(32, tetherSegments * 2);
        tetherLine.positionCount = count;
        tetherCoreLine.positionCount = count;

        float noiseTime = Time.time * jitterFrequency * 0.05f;

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / (count - 1);
            float envelope = Mathf.Sin(t * Mathf.PI);

            Vector3 point = EvaluateCubicBezier(startPoint, tetherControlA, tetherControlB, endPoint, t);

            float noiseSide = Mathf.PerlinNoise(t * 3f - noiseTime, 0.37f) * 2f - 1f;
            float noiseUp = Mathf.PerlinNoise(0.71f, t * 3f - noiseTime) * 2f - 1f;
            Vector3 offset = (refCam.right * noiseSide + refCam.up * noiseUp) * (jitterAmplitude * envelope);

            tetherLine.SetPosition(i, point + offset);
            tetherCoreLine.SetPosition(i, point + offset * 0.6f);
        }

        UpdateTetherAppearance();
    }

    private float EvaluateTetherNode(float t)
    {
        float startNode = t / 0.09f;
        float endNode = (1f - t) / 0.09f;
        return Mathf.Clamp01(Mathf.Exp(-startNode * startNode) + Mathf.Exp(-endNode * endNode));
    }

    private float EvaluateTetherPulse(float t)
    {
        float wave = 0.5f + 0.5f * Mathf.Sin((t * tetherPulseCount - Time.time * tetherPulseSpeed) * Mathf.PI * 2f);
        return wave * wave * wave;
    }

    private void UpdateTetherAppearance()
    {
        float breathing = 1f + 0.08f * Mathf.Sin(Time.time * 6f);

        for (int i = 0; i < WidthKeyCount; i++)
        {
            float t = (float)i / (WidthKeyCount - 1);
            float node = EvaluateTetherNode(t);
            float width = 0.7f + node * 1.6f + EvaluateTetherPulse(t) * 0.9f * (1f - node);
            tetherWidthKeys[i] = new Keyframe(t, width);
        }

        for (int i = 0; i < WidthKeyCount; i++)
        {
            int previous = Mathf.Max(0, i - 1);
            int next = Mathf.Min(WidthKeyCount - 1, i + 1);
            float slope = (tetherWidthKeys[next].value - tetherWidthKeys[previous].value)
                / (tetherWidthKeys[next].time - tetherWidthKeys[previous].time);
            tetherWidthKeys[i].inTangent = slope;
            tetherWidthKeys[i].outTangent = slope;
        }

        for (int i = 0; i < GradientKeyCount; i++)
        {
            float t = (float)i / (GradientKeyCount - 1);
            float energy = Mathf.Max(EvaluateTetherNode(t), EvaluateTetherPulse(t));
            float brightness = Mathf.Lerp(0.55f, 1f, energy);
            tetherColorKeys[i] = new GradientColorKey(new Color(brightness, brightness, brightness), t);
            tetherAlphaKeys[i] = new GradientAlphaKey(Mathf.Lerp(0.4f, 1f, energy), t);
        }

        tetherWidthCurve.keys = tetherWidthKeys;
        tetherGradient.SetKeys(tetherColorKeys, tetherAlphaKeys);

        tetherLine.widthCurve = tetherWidthCurve;
        tetherLine.widthMultiplier = tetherBaseWidth * 1.6f * breathing;
        tetherLine.colorGradient = tetherGradient;

        tetherCoreLine.widthCurve = tetherWidthCurve;
        tetherCoreLine.widthMultiplier = tetherBaseWidth * 0.45f * breathing;
        tetherCoreLine.colorGradient = tetherGradient;
    }

    private void UpdateGunActionPrompt()
    {
        string nextPrompt = EvaluateGunActionPrompt();
        if (nextPrompt == currentGunPrompt)
        {
            return;
        }

        currentGunPrompt = nextPrompt;
        OnGunPromptChanged?.Invoke(currentGunPrompt);
    }

    private string EvaluateGunActionPrompt()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            return string.Empty;
        }

        if (playerInteraction != null && playerInteraction.HasLockedTarget)
        {
            return string.Empty;
        }

        if (!TryGetTargetReceiver(out PropertyReceiver receiver, out _))
        {
            return string.Empty;
        }

        bool gunHasProperty = storedProperty != null && storedProperty.propertyType != ObjectPropertyType.None;
        bool targetHasProperty = receiver.HasProperty;

        if (gunHasProperty && targetHasProperty)
        {
            return LocalizationManager.Get("gun_swap");
        }

        if (!gunHasProperty && targetHasProperty)
        {
            return LocalizationManager.Get("gun_absorb");
        }

        if (gunHasProperty && !targetHasProperty)
        {
            return LocalizationManager.Get("gun_release");
        }

        return string.Empty;
    }

    private void InitializeCoreMaterial()
    {
        if (weaponCoreRenderer == null)
        {
            return;
        }

        coreMaterial = weaponCoreRenderer.material;
        currentCoreColor = emptyCoreColor;
        currentCoreEmission = 0f;

        if (transitionShader != null)
        {
            coreMaterial.shader = transitionShader;
            coreMaterial.SetColor("_BaseColor", emptyCoreColor);
            coreMaterial.SetColor("_TargetColor", emptyCoreColor);
            coreMaterial.SetFloat("_EdgeWidth", coreEdgeWidth);
            coreMaterial.SetFloat("_BaseEmission", 0f);
            coreMaterial.SetFloat("_TargetEmission", 0f);
        }
    }

    private void StartCoreTransition(Color newTargetColor, float newTargetEmission, Color glowColor, bool fromBack = false, bool instant = false)
    {
        if (coreMaterial == null)
        {
            return;
        }

        if (instant || transitionShader == null)
        {
            currentCoreColor = newTargetColor;
            startCoreColor = newTargetColor;
            targetCoreColor = newTargetColor;
            currentCoreEmission = newTargetEmission;
            startCoreEmission = newTargetEmission;
            targetCoreEmission = newTargetEmission;

            coreMaterial.SetColor("_BaseColor", newTargetColor);
            coreMaterial.SetColor("_TargetColor", newTargetColor);
            coreMaterial.SetFloat("_BaseEmission", newTargetEmission);
            coreMaterial.SetFloat("_TargetEmission", newTargetEmission);
            coreMaterial.SetFloat("_TransitionRadius", 0f);
            coreMaterial.SetFloat("_InvertDirection", 0f);
            isCoreTransitioning = false;
            return;
        }

        startCoreColor = currentCoreColor;
        targetCoreColor = newTargetColor;
        startCoreEmission = currentCoreEmission;
        targetCoreEmission = newTargetEmission;
        isCoreTransitionFromBack = fromBack;
        coreTransitionTimer = 0f;
        isCoreTransitioning = true;

        coreMaterial.SetColor("_BaseColor", startCoreColor);
        coreMaterial.SetColor("_TargetColor", targetCoreColor);
        coreMaterial.SetFloat("_BaseEmission", startCoreEmission);
        coreMaterial.SetFloat("_TargetEmission", targetCoreEmission);
        coreMaterial.SetFloat("_InvertDirection", 0f);
        coreMaterial.SetFloat("_TransitionRadius", 0f);
        coreMaterial.SetFloat("_EdgeWidth", coreEdgeWidth);
        coreMaterial.SetColor("_EdgeGlowColor", glowColor);
    }

    private void UpdateCoreTransition()
    {
        if (!isCoreTransitioning || coreMaterial == null || weaponCoreRenderer == null)
        {
            return;
        }

        coreTransitionTimer += Time.deltaTime;
        float progress = Mathf.Clamp01(coreTransitionTimer / Mathf.Max(0.01f, coreTransitionDuration));

        GetCoreEndpoints(out Vector3 frontPos, out Vector3 backPos);
        Vector3 waveOrigin = isCoreTransitionFromBack ? backPos : frontPos;
        Vector3 waveDestination = isCoreTransitionFromBack ? frontPos : backPos;

        float totalDistance = Vector3.Distance(waveOrigin, waveDestination);
        float currentRadius = Mathf.Lerp(0f, totalDistance + coreEdgeWidth, progress);

        coreMaterial.SetVector("_HitPoint", new Vector4(waveOrigin.x, waveOrigin.y, waveOrigin.z, 1f));
        coreMaterial.SetFloat("_TransitionRadius", currentRadius);

        if (progress >= 1f)
        {
            currentCoreColor = targetCoreColor;
            currentCoreEmission = targetCoreEmission;
            coreMaterial.SetColor("_BaseColor", currentCoreColor);
            coreMaterial.SetColor("_TargetColor", currentCoreColor);
            coreMaterial.SetFloat("_BaseEmission", currentCoreEmission);
            coreMaterial.SetFloat("_TargetEmission", currentCoreEmission);
            coreMaterial.SetFloat("_TransitionRadius", 0f);
            isCoreTransitioning = false;
        }
    }

    private void GetCoreEndpoints(out Vector3 frontPos, out Vector3 backPos)
    {
        if (coreFrontPoint != null && coreBackPoint != null)
        {
            frontPos = coreFrontPoint.position;
            backPos = coreBackPoint.position;
            return;
        }

        Transform coreTransform = weaponCoreRenderer.transform;
        Bounds localBounds = weaponCoreRenderer.localBounds;
        Vector3 localAimDir = playerCamera != null
            ? coreTransform.InverseTransformDirection(playerCamera.transform.forward).normalized
            : Vector3.forward;

        Vector3 absDir = new Vector3(Mathf.Abs(localAimDir.x), Mathf.Abs(localAimDir.y), Mathf.Abs(localAimDir.z));
        float halfSpan = Vector3.Dot(localBounds.extents, absDir);

        Vector3 localCenter = localBounds.center;
        frontPos = coreFrontPoint != null
            ? coreFrontPoint.position
            : coreTransform.TransformPoint(localCenter + localAimDir * halfSpan);

        backPos = coreBackPoint != null
            ? coreBackPoint.position
            : coreTransform.TransformPoint(localCenter - localAimDir * halfSpan);
    }

    private Vector3 GetMuzzleWorldPosition()
    {
        if (!gameObject.activeInHierarchy && worldMuzzlePoint != null)
        {
            return worldMuzzlePoint.position;
        }

        if (muzzlePoint != null)
        {
            return muzzlePoint.position;
        }

        if (coreFrontPoint != null)
        {
            return coreFrontPoint.position;
        }

        return transform.position + transform.forward * 0.5f;
    }

    private MonoBehaviour ResolveStreamCoroutineHost()
    {
        if (isActiveAndEnabled)
        {
            return this;
        }

        if (playerController == null)
        {
            playerController = GetComponentInParent<FirstPersonController>();
        }

        if (playerController != null && playerController.isActiveAndEnabled)
        {
            return playerController;
        }

        return null;
    }

    private void SpawnAbsorbStream(Vector3 sourcePoint, Color color)
    {
        MonoBehaviour host = ResolveStreamCoroutineHost();
        if (host != null)
        {
            host.StartCoroutine(AnimatePropertyStreamRoutine(sourcePoint, null, color, true));
        }
    }

    private void SpawnReleaseStream(Vector3 targetPoint, Color color)
    {
        MonoBehaviour host = ResolveStreamCoroutineHost();
        if (host != null)
        {
            host.StartCoroutine(AnimatePropertyStreamRoutine(GetMuzzleWorldPosition(), targetPoint, color, false));
        }
    }

    private IEnumerator AnimatePropertyStreamRoutine(Vector3 fixedStartPoint, Vector3? fixedEndPoint, Color color, bool pullToMuzzle)
    {
        GameObject streamObject = new GameObject(pullToMuzzle ? "AbsorbStreamEffect" : "ReleaseStreamEffect");
        LineRenderer line = streamObject.AddComponent<LineRenderer>();
        ConfigureEnergyLine(line);

        GameObject coreObject = new GameObject("Core");
        coreObject.transform.SetParent(streamObject.transform, false);
        LineRenderer coreLine = coreObject.AddComponent<LineRenderer>();
        ConfigureEnergyLine(coreLine);

        Material runtimeMaterial = CreateEnergyMaterial(streamMaterial, color * coreEmissionStrength);
        Material runtimeCoreMaterial = CreateEnergyMaterial(streamMaterial, Color.Lerp(color, Color.white, 0.65f) * coreEmissionStrength);
        line.sharedMaterial = runtimeMaterial;
        coreLine.sharedMaterial = runtimeCoreMaterial;

        int count = Mathf.Max(24, streamSegments * 2);
        line.positionCount = count;
        coreLine.positionCount = count;

        AnimationCurve widthCurve = new AnimationCurve(
            new Keyframe(0f, 0.05f),
            new Keyframe(0.55f, 0.5f),
            new Keyframe(0.88f, 1.35f),
            new Keyframe(1f, 0.6f));
        line.widthCurve = widthCurve;
        coreLine.widthCurve = widthCurve;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.6f, 0.6f, 0.6f), 0f),
                new GradientColorKey(Color.white, 0.85f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.5f, 0.5f),
                new GradientAlphaKey(1f, 0.85f),
                new GradientAlphaKey(0.8f, 1f)
            });
        line.colorGradient = gradient;
        coreLine.colorGradient = gradient;

        activeStreamObjects.Add(streamObject);
        activeStreamMaterials.Add(runtimeMaterial);
        activeStreamMaterials.Add(runtimeCoreMaterial);

        try
        {
            const float tailLength = 0.6f;
            float elapsed = 0f;
            float duration = Mathf.Max(0.05f, streamDuration);
            Vector3 remotePoint = pullToMuzzle ? fixedStartPoint : (fixedEndPoint ?? GetMuzzleWorldPosition());
            Transform refCam = playerCamera != null ? playerCamera.transform : transform;
            Vector3 sideOffset = refCam.right * (UnityEngine.Random.Range(-1f, 1f) * streamArcHeight);

            while (elapsed < duration)
            {
                if (streamObject == null || line == null || coreLine == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float travel = Mathf.Lerp(t, Mathf.SmoothStep(0f, 1f, t), 0.7f) * (1f + tailLength);
                float head = Mathf.Clamp01(travel);
                float tail = Mathf.Clamp01(travel - tailLength);

                Vector3 muzzle = GetMuzzleWorldPosition();
                float distance = Vector3.Distance(muzzle, remotePoint);
                Vector3 controlA = muzzle + ResolveTetherForward() * (distance * tetherForwardStrength);
                Vector3 controlB = Vector3.Lerp(muzzle, remotePoint, 2f / 3f) + Vector3.up * (streamArcHeight * 2f) + sideOffset;

                float widthScale = Mathf.Lerp(streamStartWidth, streamEndWidth, t * t);
                line.widthMultiplier = widthScale;
                coreLine.widthMultiplier = widthScale * 0.35f;

                for (int i = 0; i < count; i++)
                {
                    float flow = Mathf.Lerp(tail, head, (float)i / (count - 1));
                    float curveT = pullToMuzzle ? 1f - flow : flow;
                    Vector3 point = EvaluateCubicBezier(muzzle, controlA, controlB, remotePoint, curveT);
                    line.SetPosition(i, point);
                    coreLine.SetPosition(i, point);
                }

                yield return null;
            }
        }
        finally
        {
            activeStreamObjects.Remove(streamObject);
            activeStreamMaterials.Remove(runtimeMaterial);
            activeStreamMaterials.Remove(runtimeCoreMaterial);

            if (runtimeMaterial != null)
            {
                Destroy(runtimeMaterial);
            }

            if (runtimeCoreMaterial != null)
            {
                Destroy(runtimeCoreMaterial);
            }

            if (streamObject != null)
            {
                Destroy(streamObject);
            }
        }
    }

    private void CleanupAllStreams()
    {
        for (int i = activeStreamObjects.Count - 1; i >= 0; i--)
        {
            if (activeStreamObjects[i] != null)
            {
                Destroy(activeStreamObjects[i]);
            }
        }
        activeStreamObjects.Clear();

        for (int i = activeStreamMaterials.Count - 1; i >= 0; i--)
        {
            if (activeStreamMaterials[i] != null)
            {
                Destroy(activeStreamMaterials[i]);
            }
        }
        activeStreamMaterials.Clear();
    }

    private void UpdateWeaponRecoil()
    {
        if (!IsControlledLocally)
        {
            return;
        }

        currentRecoilOffset = Vector3.Lerp(currentRecoilOffset, Vector3.zero, recoilRecoverySpeed * Time.deltaTime);
        currentRecoilPitch = Mathf.Lerp(currentRecoilPitch, 0f, recoilRecoverySpeed * Time.deltaTime);

        Quaternion wobble = EvaluateInvalidWobble();
        Vector3 basePosition = initialLocalPosition + currentRecoilOffset;
        Vector3 pivotInParent = initialLocalPosition + initialLocalRotation * wobblePivotLocal;

        transform.localPosition = pivotInParent + wobble * (basePosition - pivotInParent);
        transform.localRotation = wobble * initialLocalRotation * Quaternion.Euler(-currentRecoilPitch, 0f, 0f);
    }

    private void TriggerFireFeedback(float fovPunch)
    {
        if (!IsControlledLocally)
        {
            return;
        }

        currentRecoilPitch = recoilUpAngle;
        currentRecoilOffset = new Vector3(0f, 0.015f, -recoilKickBack);

        if (playerController != null)
        {
            playerController.AddFovImpulse(fovPunch);
        }
    }

    private void TryAbsorbOrSwap()
    {
        if (!IsControlledLocally)
        {
            return;
        }

        bool gunHasProperty = storedProperty != null && storedProperty.propertyType != ObjectPropertyType.None;

        if (!TryGetTargetReceiver(out PropertyReceiver receiver, out Vector3 hitPoint))
        {
            if (!gunHasProperty)
            {
                TriggerInvalidActionFeedback(InvalidGunActionType.EmptyAbsorbTarget);
            }
            return;
        }

        if (!receiver.HasProperty)
        {
            if (!gunHasProperty)
            {
                TriggerInvalidActionFeedback(InvalidGunActionType.EmptyAbsorbTarget);
            }
            return;
        }

        if (!IsSpawned)
        {
            PropertyDefinition extracted = receiver.ExtractProperty(hitPoint);

            if (storedProperty != null)
            {
                receiver.ApplyProperty(storedProperty, hitPoint);
                AudioManager.Play(SfxId.PropertySwap);
            }
            else
            {
                AudioManager.Play(SfxId.GunAbsorb);
            }

            storedProperty = extracted;
            SpawnAbsorbStream(hitPoint, storedProperty.propertyColor);
            StartCoreTransition(storedProperty.propertyColor, coreEmissionStrength, storedProperty.propertyColor, false);
            TriggerFireFeedback(absorbFovImpulse);
            OnStoredPropertyChanged?.Invoke(storedProperty);
            UpdateGunActionPrompt();
            playerInteraction?.RefreshCurrentTargetPrompt();
            return;
        }

        if (receiver.NetworkObject != null && receiver.NetworkObject.IsSpawned)
        {
            RequestAbsorbOrSwapServerRpc(receiver.NetworkObject, hitPoint);
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void RequestAbsorbOrSwapServerRpc(NetworkObjectReference receiverRef, Vector3 hitPoint)
    {
        if (!receiverRef.TryGet(out NetworkObject receiverObject))
        {
            return;
        }

        PropertyReceiver receiver = receiverObject.GetComponent<PropertyReceiver>();
        if (receiver == null || receiver.IsShattered || !receiver.HasProperty)
        {
            return;
        }

        PropertyDefinition previousGunProp = PropertyRegistry.Resolve(networkStoredProperty.Value);
        PropertyDefinition extracted = receiver.ExtractPropertyOnServer(hitPoint);
        if (extracted == null)
        {
            return;
        }

        GunActionKind actionKind = previousGunProp != null ? GunActionKind.Swap : GunActionKind.Absorb;
        if (previousGunProp != null)
        {
            receiver.ApplyPropertyOnServer(previousGunProp, hitPoint, false, false);
        }

        networkStoredProperty.Value = extracted.propertyType;
        PlayGunActionEffectsRpc(actionKind, extracted.propertyType, hitPoint);
    }

    private void TryInject()
    {
        if (!IsControlledLocally)
        {
            return;
        }

        if (storedProperty == null || storedProperty.propertyType == ObjectPropertyType.None)
        {
            return;
        }

        if (!TryGetTargetReceiver(out PropertyReceiver receiver, out Vector3 hitPoint))
        {
            TriggerInvalidActionFeedback(InvalidGunActionType.MissingInjectTarget);
            return;
        }

        if (receiver.HasProperty)
        {
            return;
        }

        if (!IsSpawned)
        {
            Color injectedColor = storedProperty.propertyColor;
            receiver.ApplyProperty(storedProperty, hitPoint);
            storedProperty = null;
            AudioManager.Play(SfxId.GunRelease);
            SpawnReleaseStream(hitPoint, injectedColor);
            StartCoreTransition(emptyCoreColor, 0f, injectedColor, true);
            TriggerFireFeedback(injectFovImpulse);
            OnStoredPropertyChanged?.Invoke(null);
            UpdateGunActionPrompt();
            playerInteraction?.RefreshCurrentTargetPrompt();
            return;
        }

        if (receiver.NetworkObject != null && receiver.NetworkObject.IsSpawned)
        {
            RequestInjectServerRpc(receiver.NetworkObject, hitPoint);
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void RequestInjectServerRpc(NetworkObjectReference receiverRef, Vector3 hitPoint)
    {
        if (!receiverRef.TryGet(out NetworkObject receiverObject))
        {
            return;
        }

        PropertyReceiver receiver = receiverObject.GetComponent<PropertyReceiver>();
        if (receiver == null || receiver.IsShattered || receiver.HasProperty)
        {
            return;
        }

        ObjectPropertyType gunType = networkStoredProperty.Value;
        PropertyDefinition gunProp = PropertyRegistry.Resolve(gunType);
        if (gunProp == null)
        {
            return;
        }

        receiver.ApplyPropertyOnServer(gunProp, hitPoint, false, false);
        networkStoredProperty.Value = ObjectPropertyType.None;
        PlayGunActionEffectsRpc(GunActionKind.Release, gunType, hitPoint);
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    private void PlayGunActionEffectsRpc(GunActionKind actionKind, ObjectPropertyType actionPropertyType, Vector3 hitPoint)
    {
        PropertyDefinition resolved = PropertyRegistry.Resolve(actionPropertyType);
        Color effectColor = resolved != null ? resolved.propertyColor : emptyCoreColor;

        if (actionKind == GunActionKind.Release)
        {
            SpawnReleaseStream(hitPoint, effectColor);
            StartCoreTransition(emptyCoreColor, 0f, effectColor, true);

            if (IsOwner)
            {
                AudioManager.Play(SfxId.GunRelease);
                TriggerFireFeedback(injectFovImpulse);
            }
            else
            {
                AudioManager.PlayAt(SfxId.GunRelease, GetMuzzleWorldPosition());
            }
            return;
        }

        SfxId sfx = actionKind == GunActionKind.Swap ? SfxId.PropertySwap : SfxId.GunAbsorb;
        SpawnAbsorbStream(hitPoint, effectColor);
        StartCoreTransition(effectColor, coreEmissionStrength, effectColor, false);

        if (IsOwner)
        {
            AudioManager.Play(sfx);
            TriggerFireFeedback(absorbFovImpulse);
        }
        else
        {
            AudioManager.PlayAt(sfx, GetMuzzleWorldPosition());
        }
    }

    private Vector3 ResolveWobblePivotWorld()
    {
        if (invalidFeedbackPivot != null)
        {
            return invalidFeedbackPivot.position;
        }

        if (muzzlePoint != null)
        {
            Vector3 backPoint = coreBackPoint != null ? coreBackPoint.position : transform.position;
            return Vector3.Lerp(backPoint, muzzlePoint.position, 0.5f);
        }

        return weaponCoreRenderer != null ? weaponCoreRenderer.bounds.center : transform.position;
    }

    private Quaternion EvaluateInvalidWobble()
    {
        if (!isInvalidWobbleActive)
        {
            return Quaternion.identity;
        }

        float duration = Mathf.Max(0.05f, invalidFeedbackDuration);
        float t = Time.unscaledTime - invalidWobbleStartTime;
        if (t >= duration)
        {
            isInvalidWobbleActive = false;
            return Quaternion.identity;
        }

        float envelope = 1f - t / duration;
        envelope *= envelope;
        float phase = t * invalidFeedbackFrequency * Mathf.PI * 2f;
        float yaw = Mathf.Sin(phase) * invalidFeedbackPitch * envelope;

        Vector3 worldUp = playerCamera != null ? playerCamera.transform.up : Vector3.up;
        Vector3 axis = transform.parent != null ? transform.parent.InverseTransformDirection(worldUp) : worldUp;
        return Quaternion.AngleAxis(yaw, axis.normalized);
    }

    private void TriggerInvalidActionFeedback(InvalidGunActionType actionType)
    {
        if (Time.unscaledTime < nextInvalidFeedbackTime)
        {
            return;
        }

        nextInvalidFeedbackTime = Time.unscaledTime + Mathf.Max(0.05f, invalidFeedbackCooldown);
        invalidWobbleStartTime = Time.unscaledTime;
        isInvalidWobbleActive = true;
        AudioManager.Play(SfxId.GunInvalid);
        OnInvalidGunAction?.Invoke(actionType);
    }

    private bool TryGetTargetReceiver(out PropertyReceiver receiver, out Vector3 hitPoint)
    {
        receiver = null;
        hitPoint = Vector3.zero;

        if (playerCamera == null)
        {
            return false;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        int hitCount = Physics.RaycastNonAlloc(ray, hitBuffer, range, targetMask, QueryTriggerInteraction.Collide);
        if (hitCount <= 0)
        {
            return false;
        }

        for (int i = 1; i < hitCount; i++)
        {
            RaycastHit key = hitBuffer[i];
            int j = i - 1;
            while (j >= 0 && hitBuffer[j].distance > key.distance)
            {
                hitBuffer[j + 1] = hitBuffer[j];
                j--;
            }
            hitBuffer[j + 1] = key;
        }

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = hitBuffer[i];
            PropertyReceiver candidate = hit.collider.GetComponentInParent<PropertyReceiver>();

            if (hit.collider.isTrigger && candidate == null)
            {
                continue;
            }

            if (candidate != null)
            {
                receiver = candidate;
                hitPoint = hit.point;
                return true;
            }

            return false;
        }

        return false;
    }
}