using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : NetworkBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Oyuncunun normal yurume hizi.")]
    [SerializeField] private float walkSpeed = 5f;
    [Tooltip("Shift tusuna basiliyken kosma hizi.")]
    [SerializeField] private float sprintSpeed = 8f;
    [Tooltip("Hedef hiza ulasma ve durma ivmesi.")]
    [SerializeField] private float acceleration = 14f;
    [Tooltip("Ziplama yuksekligi (metre).")]
    [SerializeField] private float jumpHeight = 1.2f;
    [Tooltip("Oyuncuya uygulanan yercekimi ivmesi.")]
    [SerializeField] private float gravity = -20f;
    [Tooltip("Zemin kontrolunun yapilacagi katman maskesi.")]
    [SerializeField] private LayerMask groundLayer;

    [Header("Jump Feel")]
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    [Header("Look Settings")]
    [Tooltip("Dikey bakis acisinin uygulanacagi kamera tasiyici objesi.")]
    [SerializeField] private Transform cameraHolder;
    [Tooltip("Fare ile kamera dondurme hassasiyeti.")]
    [SerializeField] private float mouseSensitivity = 0.15f;
    [Tooltip("Dikey fare eksenini ters cevir.")]
    [SerializeField] private bool invertY;
    [Tooltip("Yukari ve asagi bakilabilecek maksimum aci siniri.")]
    [SerializeField] private float maxLookAngle = 85f;

    [Header("Speed & FOV Feel")]
    [Tooltip("Gorus acisi (FOV) efektlerinin uygulanacagi oyuncu kamerasi.")]
    [SerializeField] private Camera playerCamera;
    [Tooltip("Normal yurume sirasindaki kamera gorus acisi (FOV).")]
    [SerializeField] private float normalFov = 60f;
    [Tooltip("Kosma (Sprint) sirasindaki kamera gorus acisi.")]
    [SerializeField] private float sprintFov = 68f;
    [Tooltip("Speed Boost etkisindeyken ulasilan maksimum gorus acisi.")]
    [SerializeField] private float boostFov = 76f;
    [Tooltip("FOV degisimlerinin yumusak gecis hizi.")]
    [SerializeField] private float fovTransitionSpeed = 10f;
    [Tooltip("Silah atisi gibi anlik FOV darbelerinin normale donme hizi.")]
    [SerializeField] private float fovImpulseRecoverySpeed = 14f;
    [Tooltip("Havadayken kazanilan hiz artisinin azalma orani.")]
    [SerializeField] private float airBoostDecayRate = 0.45f;
    [Tooltip("Yerdeyken kazanilan hiz artisinin normale donme hizi.")]
    [SerializeField] private float groundBoostDecayRate = 3.5f;

    [Header("Speed Boost Launch & Glide")]
    [Tooltip("Speed Boost rampa firlatmasinin tetiklenmesi icin gereken minimum yerden yukseklik.")]
    [SerializeField] private float minBoostLaunchHeight = 0.65f;
    [Tooltip("Hizli suzulme sirasinda yercekiminin ne oranda azaltilacagi.")]
    [SerializeField] private float boostAirGravityMultiplier = 0.45f;
    [Tooltip("Rampadan ayrilirken uygulanacak ekstra yukari firlatma katsayisi.")]
    [SerializeField] private float rampLaunchUpwardBoost = 0.35f;

    [Header("Jump Pad Settings")]
    [Tooltip("Jump Pad uzerinde ard arda ziplamalarda sekme gucunun korunma orani.")]
    [SerializeField] private float bounceDamping = 0.65f;
    [Tooltip("Sekmenin devam etmesi icin gereken minimum dikey hiz.")]
    [SerializeField] private float minBounceVelocity = 2.5f;

    [Header("Water Feel")]
    [Tooltip("Suya daldiktan hemen sonra dikey hizin hedef hiza yaklasma hizi. Dusuk deger daha uzun dalis demektir.")]
    [SerializeField] private float plungeResponse = 2.4f;
    [Tooltip("Dalis bittikten sonra dikey hizin hedef hiza yaklasma hizi.")]
    [SerializeField] private float swimVerticalResponse = 5f;
    [Tooltip("Dalis yanitindan normal yuzme yanitina gecis suresi (sn).")]
    [SerializeField] private float plungeBlendTime = 0.6f;
    [Tooltip("Yuzme hattinin altindaki derinlik basina yukari suzulme hizi katsayisi (1/sn).")]
    [SerializeField] private float idleRiseGain = 2.2f;
    [Tooltip("Bosta dururken kaldirmayla yukari suzulme hizi siniri (m/sn).")]
    [SerializeField] private float idleRiseSpeed = 2.2f;
    [Tooltip("Yuzme hattinin ustundeyken batma hizi siniri (m/sn).")]
    [SerializeField] private float idleSinkSpeed = 1.6f;
    [Tooltip("Yuzeyde bosta beklerken hafif inip kalkma hizi genligi (m/sn).")]
    [SerializeField] private float idleBobSpeed = 0.07f;
    [Tooltip("Suda yatay hiz yuzme hizini astiginda yavaslama ivmesi (m/sn^2).")]
    [SerializeField] private float horizontalWaterBrake = 24f;
    [Tooltip("Sudan cikis atlayisi icin kafanin yuzeyin en fazla ne kadar altinda olabilecegi (metre).")]
    [SerializeField] private float vaultHeadDepth = 0.4f;
    [Tooltip("Suya girdikten sonra cikis atlayisinin acilmasi icin gereken minimum yuzme suresi (sn).")]
    [SerializeField] private float vaultMinSwimTime = 0.2f;
    [Tooltip("Cikis atlayisinda hareket yonunde saglanan minimum yatay hizin yurume hizina orani.")]
    [SerializeField] private float vaultForwardFactor = 0.9f;
    [Tooltip("Cikis atlayisindan sonra tekrar yuzme moduna girilmesini engelleyen sure (sn).")]
    [SerializeField] private float waterExitGraceDuration = 0.4f;
    [Tooltip("Kamera suyun altindayken FOV carpani.")]
    [SerializeField] private float underwaterFovScale = 0.94f;
    [Tooltip("Su alti kamera efektlerinin acilip kapanma hizi.")]
    [SerializeField] private float underwaterBlendSpeed = 4f;
    [Tooltip("Su altinda kameranin yavas salinim acisi (derece).")]
    [SerializeField] private float underwaterSwayAngle = 0.6f;
    [Tooltip("Su altinda yana hareket ederken kameranin yatma acisi (derece).")]
    [SerializeField] private float underwaterStrafeRoll = 1.4f;
    [Tooltip("Yuzeyde bosta dururken suyun karakteri kaldirip indirme salinim genligi (m/sn).")]
    [SerializeField] private float idleFloatWaveAmplitude = 0.09f;
    [Tooltip("Yuzeyde bosta dururken suyun kaldirma dalgasi hizi (rad/sn).")]
    [SerializeField] private float idleFloatWaveFrequency = 1.3f;

    [Header("Audio")]
    [SerializeField] private float walkStepInterval = 0.48f;
    [SerializeField] private float sprintStepInterval = 0.34f;
    [SerializeField] private float minFootstepSpeed = 0.8f;

    [Header("Visual & Animation")]
    [SerializeField] private Transform visualBodyRoot;
    [SerializeField] private Animator characterAnimator;
    [SerializeField] private float stationarySpeedThreshold = 0.1f;
    [SerializeField] private float animationSpeedSmooth = 14f;

    private CharacterController characterController;
    private Vector3 currentHorizontalVelocity;
    private Vector3 verticalVelocity;
    private float airTime;
    private float coyoteTimer;
    private float jumpBufferTimer;
    private float verticalRotation;
    private bool isCursorLocked = true;
    private bool isLookLocked;
    private bool isSprinting;
    private bool sprintToggleActive;
    private Vector3 defaultCameraLocalPos;
    private float headBobTimer;
    private bool dynamicFovEnabled = true;
    private bool headBobEnabled = true;
    private int sprintModeIndex;

    private float surfaceSpeedMultiplier = 1f;
    private float maxRecordedBoostMultiplier = 2.5f;
    private float surfaceAccelerationMultiplier = 1f;
    private float surfaceEffectTimer;
    private float peakFallSpeed;
    private float fovImpulseOffset;

    private bool wasOnSpeedBoost;
    private Vector3 lastBoostSurfaceNormal = Vector3.up;
    private bool isBoostGliding;
    private float lastBoostSlopeFactor;

    private PropertyReceiver activeJumpPad;
    private float jumpPadBounceMultiplier = 1f;
    private float jumpPadCooldownTimer;

    private bool waterContact;
    private bool wasSwimming;
    private bool hasWaterSurface;
    private float waterSurfaceY;
    private float waterExitGraceTimer;
    private float waterEntryTimer;
    private float waterCameraBlend;
    private float smoothedStrafeRoll;
    private bool waterSwayApplied;
    private PropertyDefinition activeWaterProperty;
    private float footstepTimer;
    private float speedBoostSfxCooldown;
    private float swimStrokeTimer;
    private bool isOnSlippery;
    private Camera[] playerCameras;
    private Renderer[] playerRenderers;
    private Renderer[] visualBodyRenderers;
    private AudioListener playerAudioListener;
    private NetworkTransform playerNetworkTransform;
    private float smoothedAnimationSpeed;
    private bool animatorInitialized;
    private bool pendingJumpAnimation;
    private bool activeJumpAirborne;
    private float ungroundedAnimationTimer;
    private bool lastAppliedAnimationGrounded = true;
    private ushort lastObservedJumpSequence;
    private bool hasMoveDirectionParameter;

    private const float VerticalRotationSyncThreshold = 0.5f;
    private const float RemoteLookSmoothSpeed = 18f;
    private const float HorizontalSpeedSyncThreshold = 0.05f;
    private const float LedgeFallGroundedGraceDuration = 0.06f;
    private const float JumpLaunchTransitionDuration = 0.06f;
    private const float AirbornePoseNormalizedTime = 0.95f;
    private static readonly int SpeedParamHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedParamHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpParamHash = Animator.StringToHash("Jump");
    private static readonly int JumpStateHash = Animator.StringToHash("Jump");
    private static readonly int MoveDirectionHash = Animator.StringToHash("MoveDirection");

    private readonly NetworkVariable<float> networkVerticalRotation =
        new NetworkVariable<float>(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);
    private readonly NetworkVariable<float> networkHorizontalSpeed =
        new NetworkVariable<float>(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);
    private readonly NetworkVariable<bool> networkIsGrounded =
        new NetworkVariable<bool>(
            true,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);
    private readonly NetworkVariable<ushort> networkJumpSequence =
        new NetworkVariable<ushort>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);
    private readonly NetworkVariable<bool> networkIsMovingBackward =
        new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);
    private float lastSyncedVerticalRotation;
    private float lastSyncedHorizontalSpeed;
    private float remoteVerticalRotation;

    public bool IsControlledLocally => IsSpawned
        ? IsOwner
        : (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening);

    public bool IsLookLocked
    {
        get => isLookLocked;
        set => isLookLocked = value;
    }

    public bool AllowEscapeCursorToggle { get; set; } = true;

    public Vector3 CurrentVelocity => currentHorizontalVelocity + verticalVelocity;

    public bool IsGrounded => characterController != null && characterController.isGrounded;
    public bool IsSwimming => IsSwimmingNow();
    public bool IsSprinting => isSprinting;

    private bool IsSwimmingNow()
    {
        return waterContact && activeWaterProperty != null && waterExitGraceTimer <= 0f;
    }

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerNetworkTransform = GetComponent<NetworkTransform>();
        if (playerCamera == null && cameraHolder != null)
        {
            playerCamera = cameraHolder.GetComponentInChildren<Camera>(true);
        }
        if (cameraHolder != null)
        {
            defaultCameraLocalPos = cameraHolder.localPosition;
        }
        playerCameras = GetComponentsInChildren<Camera>(true);
        playerRenderers = GetComponentsInChildren<Renderer>(true);
        if (visualBodyRoot == null)
        {
            visualBodyRoot = transform.Find("VisualBody");
        }
        if (characterAnimator == null && visualBodyRoot != null)
        {
            characterAnimator = visualBodyRoot.GetComponentInChildren<Animator>(true);
        }
        visualBodyRenderers = visualBodyRoot != null
            ? visualBodyRoot.GetComponentsInChildren<Renderer>(true)
            : System.Array.Empty<Renderer>();
        playerAudioListener = GetComponentInChildren<AudioListener>(true);
        SetLocalCameraAndAudioEnabled(false);
    }

    private void Start()
    {
        if (!IsSpawned && IsControlledLocally)
        {
            RefreshSceneActivationState();
            ApplyControlsSettings();
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        RefreshSceneActivationState();
        if (IsOwner)
        {
            networkVerticalRotation.Value = verticalRotation;
            lastSyncedVerticalRotation = verticalRotation;
            networkHorizontalSpeed.Value = 0f;
            lastSyncedHorizontalSpeed = 0f;
            networkIsGrounded.Value = true;
            networkIsMovingBackward.Value = false;
            lastObservedJumpSequence = networkJumpSequence.Value;
            pendingJumpAnimation = false;
            activeJumpAirborne = false;
            ungroundedAnimationTimer = 0f;
            ApplyAnimationState(0f, true, false, true, false);
            ApplyControlsSettings();
            LevelFlowController.NotifyLocalPlayerSpawned(this);
        }
        else
        {
            remoteVerticalRotation = networkVerticalRotation.Value;
            if (cameraHolder != null)
            {
                cameraHolder.localRotation = Quaternion.Euler(remoteVerticalRotation, 0f, 0f);
            }
            smoothedAnimationSpeed = networkHorizontalSpeed.Value;
            lastObservedJumpSequence = networkJumpSequence.Value;
            ApplyAnimationState(smoothedAnimationSpeed, networkIsGrounded.Value, false, true, networkIsMovingBackward.Value);
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            AudioManager.SetLoop(SfxId.SlipperySlideLoop, false);
            AudioManager.SetLoop(SfxId.WaterUnderwaterLoop, false);
        }
        base.OnNetworkDespawn();
    }

    private static bool IsInMainMenuScene()
    {
        return SceneManager.GetActiveScene().name == SceneFlowManager.MainMenuScene;
    }

    public void RefreshSceneActivationState()
    {
        bool inMenu = IsInMainMenuScene();
        bool enableLocalView = IsControlledLocally && !inMenu;
        SetLocalCameraAndAudioEnabled(enableLocalView);
        SetRenderersVisible(!inMenu);

        if (inMenu)
        {
            if (IsControlledLocally)
            {
                isCursorLocked = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            return;
        }

        if (IsControlledLocally)
        {
            LevelFlowController flowController = FindAnyObjectByType<LevelFlowController>();
            if (flowController != null)
            {
                AllowEscapeCursorToggle = false;
                SetCursorLock(!flowController.IsPaused);
            }
            else
            {
                SetCursorLock(true);
            }

            PropertyGun gun = GetComponentInChildren<PropertyGun>(true);
            PlayerInteraction interaction = GetComponent<PlayerInteraction>();
            InteractionUI.BindLocalPlayer(interaction, gun);
            LevelFlowController.BindLocalPropertyGun(gun);
            TutorialPanelController.BindLocalPlayer(this, gun);
        }
    }

    private void SetRenderersVisible(bool visible)
    {
        if (playerRenderers == null)
        {
            return;
        }

        bool showVisualBody = visible;
        for (int i = 0; i < playerRenderers.Length; i++)
        {
            Renderer currentRenderer = playerRenderers[i];
            if (currentRenderer != null && !(currentRenderer is LineRenderer))
            {
                currentRenderer.enabled = IsVisualBodyRenderer(currentRenderer) ? showVisualBody : visible;
            }
        }
    }

    private bool IsVisualBodyRenderer(Renderer targetRenderer)
    {
        if (visualBodyRenderers == null || targetRenderer == null)
        {
            return false;
        }

        for (int i = 0; i < visualBodyRenderers.Length; i++)
        {
            if (visualBodyRenderers[i] == targetRenderer)
            {
                return true;
            }
        }

        return false;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AudioManager.SetLoop(SfxId.SlipperySlideLoop, false);
        AudioManager.SetLoop(SfxId.WaterUnderwaterLoop, false);
        waterContact = false;
        wasSwimming = false;
        hasWaterSurface = false;
        activeWaterProperty = null;
        currentHorizontalVelocity = Vector3.zero;
        verticalVelocity = Vector3.zero;
        smoothedAnimationSpeed = 0f;
        pendingJumpAnimation = false;
        activeJumpAirborne = false;
        ungroundedAnimationTimer = 0f;
        if (IsSpawned && IsOwner)
        {
            networkHorizontalSpeed.Value = 0f;
            lastSyncedHorizontalSpeed = 0f;
            networkIsGrounded.Value = true;
            networkIsMovingBackward.Value = false;
        }
        ApplyAnimationState(0f, true, false, true, false);

        PlayerInteraction interaction = GetComponent<PlayerInteraction>();
        if (interaction != null)
        {
            interaction.ResetForSceneLoad();
        }

        PropertyGun gun = GetComponentInChildren<PropertyGun>(true);
        if (gun != null)
        {
            gun.ResetForSceneLoad();
        }

        RefreshSceneActivationState();
    }

    private void SetLocalCameraAndAudioEnabled(bool isLocalOwner)
    {
        if (playerCameras != null)
        {
            for (int i = 0; i < playerCameras.Length; i++)
            {
                if (playerCameras[i] != null)
                {
                    playerCameras[i].enabled = isLocalOwner;
                }
            }
        }
        if (playerCamera != null)
        {
            playerCamera.enabled = isLocalOwner;
        }
        if (playerAudioListener != null)
        {
            playerAudioListener.enabled = isLocalOwner;
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        SettingsManager.OnControlsSettingsChanged += ApplyControlsSettings;
        ApplyControlsSettings();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SettingsManager.OnControlsSettingsChanged -= ApplyControlsSettings;
    }

    private void ApplyControlsSettings()
    {
        SettingsManager.EnsureInitialized();
        mouseSensitivity = SettingsManager.MouseSensitivity;
        invertY = SettingsManager.InvertY;
        normalFov = SettingsManager.BaseFov;
        dynamicFovEnabled = SettingsManager.DynamicFovEnabled;
        sprintModeIndex = SettingsManager.SprintModeIndex;
        headBobEnabled = SettingsManager.HeadBobEnabled;
    }

    private void Update()
    {
        if (IsInMainMenuScene())
        {
            return;
        }

        if (!IsControlledLocally)
        {
            UpdateRemoteVerticalLook();
            bool remoteGrounded = !IsSpawned || networkIsGrounded.Value;
            bool remoteJumpTriggered = false;
            if (IsSpawned)
            {
                ushort syncedJumpSequence = networkJumpSequence.Value;
                if (syncedJumpSequence != lastObservedJumpSequence)
                {
                    lastObservedJumpSequence = syncedJumpSequence;
                    remoteJumpTriggered = true;
                }
            }
            bool remoteMovingBackward = IsSpawned && networkIsMovingBackward.Value;
            UpdateCharacterAnimation(IsSpawned ? networkHorizontalSpeed.Value : 0f, remoteGrounded, remoteJumpTriggered, remoteMovingBackward);
            return;
        }

        if (AllowEscapeCursorToggle)
        {
            HandleCursorToggle();
        }

        if (Time.timeScale <= 0f || !isCursorLocked)
        {
            bool pausedGrounded = ResolveLocalAnimationGrounded(false, 0f);
            SyncAnimationState(0f, pausedGrounded, false, false);
            return;
        }

        if (!isLookLocked)
        {
            HandleLook();
        }

        HandleMovement();
        bool jumpTriggeredThisFrame = pendingJumpAnimation;
        pendingJumpAnimation = false;
        bool animationGrounded = ResolveLocalAnimationGrounded(jumpTriggeredThisFrame, Time.deltaTime);
        float horizontalSpeed = Mathf.Sqrt(
            currentHorizontalVelocity.x * currentHorizontalVelocity.x +
            currentHorizontalVelocity.z * currentHorizontalVelocity.z);
        bool isMovingBackward = false;
        if (horizontalSpeed > 0.15f)
        {
            Vector3 horizontalVel = new Vector3(currentHorizontalVelocity.x, 0f, currentHorizontalVelocity.z);
            float forwardDot = Vector3.Dot(horizontalVel.normalized, transform.forward);
            isMovingBackward = forwardDot < -0.15f;
        }
        SyncAnimationState(horizontalSpeed, animationGrounded, jumpTriggeredThisFrame, isMovingBackward);
        UpdateWaterCameraBlend();
        HandleFovFeedback();
        HandleWaterCameraSway();
    }

    public void TeleportTo(Vector3 worldPosition, Quaternion worldRotation)
    {
        bool wasEnabled = characterController != null && characterController.enabled;
        if (characterController != null)
        {
            characterController.enabled = false;
        }

        transform.SetPositionAndRotation(worldPosition, worldRotation);
        currentHorizontalVelocity = Vector3.zero;
        verticalVelocity = Vector3.zero;
        peakFallSpeed = 0f;
        surfaceSpeedMultiplier = 1f;
        surfaceAccelerationMultiplier = 1f;
        surfaceEffectTimer = 0f;
        wasOnSpeedBoost = false;
        isBoostGliding = false;
        activeJumpPad = null;
        jumpPadBounceMultiplier = 1f;
        jumpPadCooldownTimer = 0f;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        verticalRotation = 0f;
        waterExitGraceTimer = 0f;
        waterCameraBlend = 0f;
        smoothedStrafeRoll = 0f;
        waterSwayApplied = false;

        if (cameraHolder != null)
        {
            cameraHolder.localRotation = Quaternion.identity;
        }

        if (IsSpawned && IsOwner)
        {
            networkVerticalRotation.Value = 0f;
            lastSyncedVerticalRotation = 0f;
            networkHorizontalSpeed.Value = 0f;
            lastSyncedHorizontalSpeed = 0f;
            networkIsGrounded.Value = true;
            networkIsMovingBackward.Value = false;
        }
        smoothedAnimationSpeed = 0f;
        pendingJumpAnimation = false;
        activeJumpAirborne = false;
        ungroundedAnimationTimer = 0f;
        ApplyAnimationState(0f, true, false, true, false);

        if (characterController != null)
        {
            characterController.enabled = wasEnabled;
        }

        if (IsSpawned && IsOwner && playerNetworkTransform != null && playerNetworkTransform.CanCommitToTransform)
        {
            playerNetworkTransform.Teleport(worldPosition, worldRotation, transform.localScale);
        }
    }

    public void NotifyReachedGoalZone()
    {
        if (!IsSpawned)
        {
            LevelFlowController flow = FindAnyObjectByType<LevelFlowController>();
            if (flow != null)
            {
                flow.CompleteLevel();
            }
            return;
        }

        if (IsOwner)
        {
            NotifyReachedGoalServerRpc();
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void NotifyReachedGoalServerRpc()
    {
        BroadcastGoalReachedRpc();
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    private void BroadcastGoalReachedRpc()
    {
        LevelFlowController flow = FindAnyObjectByType<LevelFlowController>();
        if (flow != null)
        {
            flow.CompleteLevel();
        }
    }

    public void NotifyReachedCheckpoint(int checkpointIndex, Vector3 position, Quaternion rotation)
    {
        if (!IsSpawned)
        {
            LevelFlowController flow = FindAnyObjectByType<LevelFlowController>();
            if (flow != null)
            {
                flow.ApplySharedCheckpoint(checkpointIndex, position, rotation, true);
            }
            return;
        }

        if (IsOwner)
        {
            NotifyReachedCheckpointServerRpc(checkpointIndex, position, rotation);
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void NotifyReachedCheckpointServerRpc(int checkpointIndex, Vector3 position, Quaternion rotation)
    {
        BroadcastCheckpointActivatedRpc(checkpointIndex, position, rotation);
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    private void BroadcastCheckpointActivatedRpc(int checkpointIndex, Vector3 position, Quaternion rotation)
    {
        LevelFlowController flow = FindAnyObjectByType<LevelFlowController>();
        if (flow != null)
        {
            flow.ApplySharedCheckpoint(checkpointIndex, position, rotation, true);
        }
    }

    public void AddFovImpulse(float amount)
    {
        fovImpulseOffset = amount;
    }

    private void HandleLook()
    {
        if (Mouse.current == null)
        {
            return;
        }

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        float horizontalLook = mouseDelta.x * mouseSensitivity;
        transform.Rotate(Vector3.up * horizontalLook);

        float verticalInput = invertY ? -mouseDelta.y : mouseDelta.y;
        verticalRotation -= verticalInput * mouseSensitivity;
        verticalRotation = Mathf.Clamp(verticalRotation, -maxLookAngle, maxLookAngle);
        cameraHolder.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);

        if (IsSpawned && IsOwner && Mathf.Abs(verticalRotation - lastSyncedVerticalRotation) >= VerticalRotationSyncThreshold)
        {
            networkVerticalRotation.Value = verticalRotation;
            lastSyncedVerticalRotation = verticalRotation;
        }
    }

    private void UpdateRemoteVerticalLook()
    {
        if (!IsSpawned || cameraHolder == null)
        {
            return;
        }

        float targetPitch = networkVerticalRotation.Value;
        remoteVerticalRotation = Mathf.Lerp(remoteVerticalRotation, targetPitch, 1f - Mathf.Exp(-RemoteLookSmoothSpeed * Time.deltaTime));
        cameraHolder.localRotation = Quaternion.Euler(remoteVerticalRotation, 0f, 0f);
    }

    private bool ResolveLocalAnimationGrounded(bool jumpTriggeredThisFrame, float deltaTime)
    {
        if (jumpTriggeredThisFrame)
        {
            activeJumpAirborne = true;
            ungroundedAnimationTimer = LedgeFallGroundedGraceDuration;
            return false;
        }

        if (IsSwimmingNow())
        {
            activeJumpAirborne = false;
            ungroundedAnimationTimer = 0f;
            return true;
        }

        bool controllerGrounded = characterController != null && characterController.isGrounded && verticalVelocity.y <= 0.1f;
        if (controllerGrounded)
        {
            activeJumpAirborne = false;
            ungroundedAnimationTimer = 0f;
            return true;
        }

        ungroundedAnimationTimer += deltaTime;
        if (activeJumpAirborne)
        {
            return false;
        }

        return ungroundedAnimationTimer < LedgeFallGroundedGraceDuration;
    }

    private void SyncAnimationState(float horizontalSpeed, bool isGrounded, bool jumpTriggered, bool isMovingBackward)
    {
        if (horizontalSpeed < stationarySpeedThreshold)
        {
            horizontalSpeed = 0f;
        }

        if (IsSpawned && IsOwner)
        {
            bool becameZero = horizontalSpeed == 0f && lastSyncedHorizontalSpeed > 0f;
            if (becameZero || Mathf.Abs(horizontalSpeed - lastSyncedHorizontalSpeed) >= HorizontalSpeedSyncThreshold)
            {
                networkHorizontalSpeed.Value = horizontalSpeed;
                lastSyncedHorizontalSpeed = horizontalSpeed;
            }

            if (networkIsGrounded.Value != isGrounded)
            {
                networkIsGrounded.Value = isGrounded;
            }

            if (networkIsMovingBackward.Value != isMovingBackward)
            {
                networkIsMovingBackward.Value = isMovingBackward;
            }

            if (jumpTriggered)
            {
                unchecked
                {
                    networkJumpSequence.Value++;
                }
                lastObservedJumpSequence = networkJumpSequence.Value;
            }
        }

        UpdateCharacterAnimation(horizontalSpeed, isGrounded, jumpTriggered, isMovingBackward);
    }

    private void UpdateCharacterAnimation(float targetSpeed, bool isGrounded, bool jumpTriggered, bool isMovingBackward)
    {
        if (characterAnimator == null || !characterAnimator.isActiveAndEnabled)
        {
            return;
        }

        float blendFactor = 1f - Mathf.Exp(-animationSpeedSmooth * Time.deltaTime);
        smoothedAnimationSpeed = Mathf.Lerp(smoothedAnimationSpeed, targetSpeed, blendFactor);
        if (targetSpeed <= 0f && smoothedAnimationSpeed < stationarySpeedThreshold)
        {
            smoothedAnimationSpeed = 0f;
        }

        ApplyAnimationState(smoothedAnimationSpeed, isGrounded, jumpTriggered, !animatorInitialized, isMovingBackward);
    }

    private void ApplyAnimationState(float speed, bool isGrounded, bool jumpTriggered, bool forceRefresh, bool isMovingBackward)
    {
        if (characterAnimator == null || !characterAnimator.isActiveAndEnabled)
        {
            return;
        }

        if (!animatorInitialized)
        {
            hasMoveDirectionParameter = false;
            AnimatorControllerParameter[] parameters = characterAnimator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].nameHash == MoveDirectionHash)
                {
                    hasMoveDirectionParameter = true;
                    break;
                }
            }
        }

        animatorInitialized = true;
        if (characterAnimator.speed != 1f)
        {
            characterAnimator.speed = 1f;
        }

        float appliedSpeed = speed < stationarySpeedThreshold ? 0f : speed;
        characterAnimator.SetFloat(SpeedParamHash, appliedSpeed);
        characterAnimator.SetBool(IsGroundedParamHash, isGrounded);
        if (hasMoveDirectionParameter)
        {
            characterAnimator.SetFloat(MoveDirectionHash, isMovingBackward ? -1f : 1f);
        }

        if (jumpTriggered)
        {
            AnimatorStateInfo currentState = characterAnimator.GetCurrentAnimatorStateInfo(0);
            bool inOrEnteringJump = currentState.shortNameHash == JumpStateHash ||
                (characterAnimator.IsInTransition(0) && characterAnimator.GetNextAnimatorStateInfo(0).shortNameHash == JumpStateHash);

            characterAnimator.ResetTrigger(JumpParamHash);
            if (inOrEnteringJump)
            {
                characterAnimator.CrossFadeInFixedTime(JumpStateHash, JumpLaunchTransitionDuration, 0, 0f);
            }
            else
            {
                characterAnimator.SetTrigger(JumpParamHash);
            }
        }
        else if (forceRefresh && !isGrounded)
        {
            characterAnimator.ResetTrigger(JumpParamHash);
            characterAnimator.Play(JumpStateHash, 0, AirbornePoseNormalizedTime);
        }
        else if (isGrounded && (!lastAppliedAnimationGrounded || forceRefresh))
        {
            characterAnimator.ResetTrigger(JumpParamHash);
        }

        lastAppliedAnimationGrounded = isGrounded;
    }

    private void HandleMovement()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        float dt = Time.deltaTime;

        if (jumpPadCooldownTimer > 0f)
        {
            jumpPadCooldownTimer -= dt;
        }

        if (speedBoostSfxCooldown > 0f)
        {
            speedBoostSfxCooldown -= dt;
        }

        if (waterExitGraceTimer > 0f)
        {
            waterExitGraceTimer -= dt;
        }

        if (!characterController.isGrounded && verticalVelocity.y < 0f)
        {
            peakFallSpeed = Mathf.Max(peakFallSpeed, -verticalVelocity.y);
        }

        if (surfaceEffectTimer > 0f)
        {
            surfaceEffectTimer -= dt;
        }
        else
        {
            wasOnSpeedBoost = false;
            isOnSlippery = false;
            surfaceAccelerationMultiplier = Mathf.Lerp(surfaceAccelerationMultiplier, 1f, 8f * dt);

            if (surfaceSpeedMultiplier > 1f)
            {
                float decayRate = characterController.isGrounded ? groundBoostDecayRate : airBoostDecayRate;
                surfaceSpeedMultiplier = Mathf.MoveTowards(surfaceSpeedMultiplier, 1f, decayRate * dt);
            }
        }

        Vector2 inputVector = Vector2.zero;
        if (Keyboard.current.wKey.isPressed)
            inputVector.y += 1f;
        if (Keyboard.current.sKey.isPressed)
            inputVector.y -= 1f;
        if (Keyboard.current.dKey.isPressed)
            inputVector.x += 1f;
        if (Keyboard.current.aKey.isPressed)
            inputVector.x -= 1f;

        if (inputVector.sqrMagnitude > 1f)
        {
            inputVector.Normalize();
        }

        bool swimming = IsSwimmingNow();

        if (swimming && !wasSwimming)
        {
            BeginSwim();
        }
        wasSwimming = swimming;

        bool vaulted = false;
        if (swimming && Keyboard.current.spaceKey.isPressed && CanVaultOut())
        {
            PerformWaterVault(inputVector);
            swimming = false;
            wasSwimming = false;
            vaulted = true;
        }

        bool canSprintForward = inputVector.y > 0.1f;
        if (sprintModeIndex == 1)
        {
            if (Keyboard.current.leftShiftKey.wasPressedThisFrame && canSprintForward)
            {
                sprintToggleActive = !sprintToggleActive;
            }
            if (!canSprintForward)
            {
                sprintToggleActive = false;
            }
            isSprinting = sprintToggleActive && canSprintForward;
        }
        else
        {
            isSprinting = Keyboard.current.leftShiftKey.isPressed && canSprintForward;
        }
        float baseSpeed = isSprinting ? sprintSpeed : walkSpeed;

        if (swimming)
        {
            surfaceSpeedMultiplier = 1f;
            surfaceAccelerationMultiplier = 1f;
            surfaceEffectTimer = 0f;
            wasOnSpeedBoost = false;
            isOnSlippery = false;
            activeJumpPad = null;
            jumpPadBounceMultiplier = 1f;
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
        }

        float waterSpeedFactor = swimming ? activeWaterProperty.swimSpeedMultiplier : 1f;
        float targetSpeed = baseSpeed * surfaceSpeedMultiplier * waterSpeedFactor;

        Vector3 targetDirection = (transform.right * inputVector.x + transform.forward * inputVector.y) * targetSpeed;
        float activeAcceleration = acceleration * surfaceAccelerationMultiplier;
        currentHorizontalVelocity = Vector3.Lerp(currentHorizontalVelocity, targetDirection, activeAcceleration * dt);

        if (swimming)
        {
            isBoostGliding = false;
            peakFallSpeed = 0f;
            waterEntryTimer += dt;

            float horizontalLimit = walkSpeed * waterSpeedFactor;
            float horizontalSpeed = currentHorizontalVelocity.magnitude;
            if (horizontalSpeed > horizontalLimit && horizontalSpeed > 0.0001f)
            {
                float braked = Mathf.MoveTowards(horizontalSpeed, horizontalLimit, horizontalWaterBrake * dt);
                currentHorizontalVelocity *= braked / horizontalSpeed;
            }

            Bounds bodyBounds = characterController.bounds;
            float bodyHeight = Mathf.Max(bodyBounds.size.y, 0.1f);
            float immersion = hasWaterSurface
                ? Mathf.Clamp01((waterSurfaceY - bodyBounds.min.y) / bodyHeight)
                : 1f;

            float targetVertical;
            if (Keyboard.current.spaceKey.isPressed)
            {
                targetVertical = activeWaterProperty.swimUpSpeed;
            }
            else if (Keyboard.current.leftCtrlKey.isPressed)
            {
                targetVertical = -activeWaterProperty.swimUpSpeed * 0.8f;
            }
            else if (hasWaterSurface)
            {
                float depthBelowFloatLine = (immersion - activeWaterProperty.swimFloatImmersion) * bodyHeight;
                float floatLiftWave = Mathf.Sin(Time.time * idleFloatWaveFrequency) * idleFloatWaveAmplitude
                    + Mathf.Sin(Time.time * (idleFloatWaveFrequency * 0.52f) + 1.1f) * (idleFloatWaveAmplitude * 0.35f);
                targetVertical = Mathf.Clamp(depthBelowFloatLine * idleRiseGain, -idleSinkSpeed, idleRiseSpeed)
                    + floatLiftWave
                    + Mathf.Sin(Time.time * 1.7f) * idleBobSpeed;
            }
            else
            {
                targetVertical = -0.8f;
            }

            float response = Mathf.Lerp(plungeResponse, swimVerticalResponse,
                Mathf.Clamp01(waterEntryTimer / Mathf.Max(0.01f, plungeBlendTime)));
            verticalVelocity.y = Mathf.Lerp(verticalVelocity.y, targetVertical, 1f - Mathf.Exp(-response * dt));

            if (verticalVelocity.y > 0f && hasWaterSurface)
            {
                float targetImmersion = activeWaterProperty.swimFloatImmersion;
                float breach = Mathf.InverseLerp(targetImmersion + 0.15f, targetImmersion - 0.25f, immersion);
                verticalVelocity.y *= Mathf.Exp(-activeWaterProperty.swimBreachResistance * breach * 0.45f * dt);
            }

            AudioManager.SetLoop(SfxId.SlipperySlideLoop, false);

            bool swimmingInputActive = inputVector.sqrMagnitude > 0.01f
                || Keyboard.current.spaceKey.isPressed
                || Keyboard.current.leftCtrlKey.isPressed;
            if (swimmingInputActive)
            {
                swimStrokeTimer -= dt;
                if (swimStrokeTimer <= 0f)
                {
                    AudioManager.Play(SfxId.WaterSwimStroke);
                    swimStrokeTimer = 0.65f;
                }
            }
            else
            {
                swimStrokeTimer = Mathf.Min(swimStrokeTimer, 0.2f);
            }

            Vector3 waterMove = currentHorizontalVelocity + verticalVelocity;
            CollisionFlags flags = characterController.Move(waterMove * dt);

            if ((flags & CollisionFlags.Below) != 0 && verticalVelocity.y < 0f)
            {
                verticalVelocity.y = 0f;
            }
            else if ((flags & CollisionFlags.Above) != 0 && verticalVelocity.y > 0f)
            {
                verticalVelocity.y = 0f;
            }

            return;
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            jumpBufferTimer = jumpBufferTime;
        }
        else
        {
            jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - dt);
        }

        bool isGroundStable = characterController.isGrounded && verticalVelocity.y <= 0.1f && jumpPadCooldownTimer <= 0f;
        if (isGroundStable)
        {
            coyoteTimer = coyoteTime;
        }
        else
        {
            coyoteTimer = Mathf.Max(0f, coyoteTimer - dt);
        }

        if (characterController.isGrounded)
        {
            if (airTime >= 0.15f)
            {
                AudioManager.Play(SfxId.PlayerLand);
                footstepTimer = walkStepInterval * 0.7f;
            }
            airTime = 0f;
            isBoostGliding = false;

            if (verticalVelocity.y < 0f)
            {
                verticalVelocity.y = -2f;
                peakFallSpeed = 0f;
            }

            float horizSpeed = new Vector3(currentHorizontalVelocity.x, 0f, currentHorizontalVelocity.z).magnitude;
            if (isOnSlippery)
            {
                float slideFactor = Mathf.InverseLerp(0.6f, walkSpeed * 1.4f, horizSpeed);
                AudioManager.SetLoop(SfxId.SlipperySlideLoop, slideFactor > 0.02f, slideFactor, Mathf.Lerp(0.92f, 1.12f, slideFactor));
            }
            else
            {
                AudioManager.SetLoop(SfxId.SlipperySlideLoop, false);
            }

            if (!isOnSlippery && horizSpeed >= minFootstepSpeed && inputVector.sqrMagnitude > 0.01f)
            {
                float speedRatio = Mathf.Clamp(horizSpeed / Mathf.Max(0.1f, walkSpeed), 0.7f, 2.2f);
                float stepInterval = (isSprinting ? sprintStepInterval : walkStepInterval) / Mathf.Lerp(1f, speedRatio, 0.5f);
                footstepTimer -= dt;
                if (footstepTimer <= 0f)
                {
                    AudioManager.Play(SfxId.PlayerFootstep);
                    footstepTimer = stepInterval;
                }
            }
            else
            {
                footstepTimer = Mathf.Min(footstepTimer, 0.12f);
            }
        }
        else
        {
            AudioManager.SetLoop(SfxId.SlipperySlideLoop, false);
            airTime += dt;
            if (wasOnSpeedBoost && !isBoostGliding)
            {
                TryTriggerBoostRampLaunch();
            }
        }

        if (!vaulted && jumpBufferTimer > 0f && (coyoteTimer > 0f || isGroundStable))
        {
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            if (activeJumpPad != null &&
                activeJumpPad.IsEffectActive &&
                activeJumpPad.CurrentProperty.propertyType == ObjectPropertyType.JumpPad)
            {
                AudioManager.Play(SfxId.JumpPadBounce);
                verticalVelocity.y = activeJumpPad.CurrentProperty.effectStrength;
                jumpPadBounceMultiplier = bounceDamping;
                jumpPadCooldownTimer = 0.15f;
            }
            else
            {
                AudioManager.Play(SfxId.PlayerJump);
                verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            if (wasOnSpeedBoost && currentHorizontalVelocity.sqrMagnitude > 1f)
            {
                isBoostGliding = true;
                if (speedBoostSfxCooldown <= 0f)
                {
                    AudioManager.Play(SfxId.SpeedBoostTrigger);
                    speedBoostSfxCooldown = 0.45f;
                }
            }

            wasOnSpeedBoost = false;
            peakFallSpeed = 0f;
            pendingJumpAnimation = true;
        }

        float activeGravity = gravity;
        if (!characterController.isGrounded && (isBoostGliding || surfaceSpeedMultiplier > 1.05f))
        {
            float effectiveGravityMult = Mathf.Lerp(1f, boostAirGravityMultiplier, lastBoostSlopeFactor);
            activeGravity *= effectiveGravityMult;
        }

        verticalVelocity.y += activeGravity * dt;

        Vector3 finalVelocity = currentHorizontalVelocity + verticalVelocity;
        characterController.Move(finalVelocity * dt);
    }

    private void BeginSwim()
    {
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        waterEntryTimer = 0f;
        float retention = activeWaterProperty.swimPlungeRetention;

        if (verticalVelocity.y < 0f)
        {
            verticalVelocity.y = Mathf.Max(verticalVelocity.y * retention, -activeWaterProperty.swimMaxPlungeSpeed);
        }
        else
        {
            verticalVelocity.y *= 0.5f;
        }
    }

    private bool CanVaultOut()
    {
        if (!hasWaterSurface || waterEntryTimer < vaultMinSwimTime)
        {
            return false;
        }

        return characterController.bounds.max.y >= waterSurfaceY - vaultHeadDepth;
    }

    private void PerformWaterVault(Vector2 inputVector)
    {
        float vaultSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity) * activeWaterProperty.swimVaultMultiplier;
        verticalVelocity.y = vaultSpeed;

        if (inputVector.sqrMagnitude > 0.01f)
        {
            Vector3 direction = (transform.right * inputVector.x + transform.forward * inputVector.y).normalized;
            float current = Vector3.Dot(currentHorizontalVelocity, direction);
            float desired = walkSpeed * vaultForwardFactor;
            if (current < desired)
            {
                currentHorizontalVelocity += direction * (desired - current);
            }
        }

        waterExitGraceTimer = waterExitGraceDuration;
        peakFallSpeed = 0f;
        isBoostGliding = false;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        pendingJumpAnimation = true;
    }

    private void TryTriggerBoostRampLaunch()
    {
        wasOnSpeedBoost = false;

        float horizontalSpeed = currentHorizontalVelocity.magnitude;
        if (horizontalSpeed < walkSpeed * 0.8f)
        {
            return;
        }

        Vector3 feetOrigin = transform.position + characterController.center + Vector3.down * (characterController.height * 0.5f);
        bool isHighAboveGround = !Physics.Raycast(feetOrigin, Vector3.down, minBoostLaunchHeight, groundLayer, QueryTriggerInteraction.Ignore);

        if (!isHighAboveGround)
        {
            return;
        }

        isBoostGliding = true;
        coyoteTimer = 0f;
        if (speedBoostSfxCooldown <= 0f)
        {
            AudioManager.Play(SfxId.SpeedBoostTrigger);
            speedBoostSfxCooldown = 0.45f;
        }

        Vector3 slopeDirection = Vector3.ProjectOnPlane(currentHorizontalVelocity.normalized, lastBoostSurfaceNormal).normalized;
        float slopeAngleFactor = Mathf.Clamp01(Vector3.Angle(lastBoostSurfaceNormal, Vector3.up) / 45f);
        float directionalUp = Mathf.Clamp01(slopeDirection.y / 0.7f);
        lastBoostSlopeFactor = Mathf.Max(slopeAngleFactor * 0.5f, directionalUp);

        float upwardLaunch = Mathf.Max(0f, slopeDirection.y) * horizontalSpeed;
        float extraRampLift = horizontalSpeed * rampLaunchUpwardBoost * lastBoostSlopeFactor;

        verticalVelocity.y = Mathf.Max(verticalVelocity.y, upwardLaunch + extraRampLift);
    }

    private float GetCameraHeight()
    {
        if (playerCamera != null)
        {
            return playerCamera.transform.position.y;
        }

        return cameraHolder != null ? cameraHolder.position.y : transform.position.y;
    }

    private void UpdateWaterCameraBlend()
    {
        bool submerged = IsSwimmingNow() && hasWaterSurface && GetCameraHeight() < waterSurfaceY;
        waterCameraBlend = Mathf.MoveTowards(waterCameraBlend, submerged ? 1f : 0f, underwaterBlendSpeed * Time.deltaTime);
        AudioManager.SetLoop(SfxId.WaterUnderwaterLoop, waterCameraBlend > 0.02f, waterCameraBlend);
    }

    private void HandleFovFeedback()
    {
        if (playerCamera == null)
        {
            return;
        }

        if (!dynamicFovEnabled)
        {
            playerCamera.fieldOfView = normalFov;
            return;
        }

        fovImpulseOffset = Mathf.Lerp(fovImpulseOffset, 0f, fovImpulseRecoverySpeed * Time.deltaTime);

        float currentHorizontalSpeed = new Vector3(currentHorizontalVelocity.x, 0f, currentHorizontalVelocity.z).magnitude;
        float movementFactor = Mathf.Clamp01(currentHorizontalSpeed / Mathf.Max(0.1f, walkSpeed));

        float proportionalSprintFov = normalFov * (sprintFov / 60f);
        float proportionalBoostFov = normalFov * (boostFov / 60f);

        float sprintRatio = isSprinting ? Mathf.InverseLerp(walkSpeed, sprintSpeed, currentHorizontalSpeed) : 0f;
        float baseMoveFov = Mathf.Lerp(normalFov, proportionalSprintFov, sprintRatio);

        float boostRatio = Mathf.InverseLerp(1f, maxRecordedBoostMultiplier, surfaceSpeedMultiplier);
        float activeBoostVisual = boostRatio * movementFactor;
        float targetFov = Mathf.Lerp(baseMoveFov, proportionalBoostFov, activeBoostVisual) + fovImpulseOffset;

        float underwater = Mathf.SmoothStep(0f, 1f, waterCameraBlend);
        float underwaterFov = normalFov * underwaterFovScale + fovImpulseOffset * 0.5f;
        targetFov = Mathf.Lerp(targetFov, underwaterFov, underwater);

        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, fovTransitionSpeed * Time.deltaTime);
        HandleHeadBob(currentHorizontalSpeed);
    }

    private void HandleHeadBob(float horizontalSpeed)
    {
        if (cameraHolder == null)
        {
            return;
        }

        if (!headBobEnabled || !characterController.isGrounded || horizontalSpeed < 0.2f || IsSwimming)
        {
            headBobTimer = 0f;
            cameraHolder.localPosition = Vector3.Lerp(cameraHolder.localPosition, defaultCameraLocalPos, Time.deltaTime * 10f);
            return;
        }

        float freq = isSprinting ? 14f : 10f;
        float ampY = isSprinting ? 0.055f : 0.03f;
        float ampX = isSprinting ? 0.028f : 0.014f;

        headBobTimer += Time.deltaTime * freq;
        Vector3 targetPos = defaultCameraLocalPos + new Vector3(
            Mathf.Cos(headBobTimer * 0.5f) * ampX,
            Mathf.Sin(headBobTimer) * ampY,
            0f);
        cameraHolder.localPosition = Vector3.Lerp(cameraHolder.localPosition, targetPos, Time.deltaTime * 12f);
    }

    private void HandleWaterCameraSway()
    {
        if (cameraHolder == null)
        {
            return;
        }

        float blend = Mathf.SmoothStep(0f, 1f, waterCameraBlend);
        if (blend <= 0.001f)
        {
            if (waterSwayApplied)
            {
                cameraHolder.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
                waterSwayApplied = false;
                smoothedStrafeRoll = 0f;
            }
            return;
        }

        float strafe = 0f;
        if (Keyboard.current != null)
        {
            strafe = (Keyboard.current.dKey.isPressed ? 1f : 0f) - (Keyboard.current.aKey.isPressed ? 1f : 0f);
        }
        smoothedStrafeRoll = Mathf.Lerp(smoothedStrafeRoll, -strafe * underwaterStrafeRoll, 1f - Mathf.Exp(-6f * Time.deltaTime));

        float t = Time.time;
        float pitch = Mathf.Sin(t * 0.85f) * underwaterSwayAngle * 0.6f;
        float roll = Mathf.Sin(t * 1.15f + 1.3f) * underwaterSwayAngle + smoothedStrafeRoll;

        cameraHolder.localRotation = Quaternion.Euler(verticalRotation + pitch * blend, 0f, roll * blend);
        waterSwayApplied = true;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!IsControlledLocally)
        {
            return;
        }

        if (hit.normal.y < 0.35f)
        {
            return;
        }

        PropertyReceiver receiver = hit.collider.GetComponentInParent<PropertyReceiver>();
        if (receiver != null && receiver.IsEffectActive)
        {
            PropertyDefinition prop = receiver.CurrentProperty;

            if (prop.propertyType != ObjectPropertyType.JumpPad)
            {
                activeJumpPad = null;
                jumpPadBounceMultiplier = 1f;
            }

            switch (prop.propertyType)
            {
                case ObjectPropertyType.SpeedBoost:
                    if (!wasOnSpeedBoost && speedBoostSfxCooldown <= 0f)
                    {
                        AudioManager.Play(SfxId.SpeedBoostTrigger);
                        speedBoostSfxCooldown = 0.45f;
                    }
                    float boostStrength = Mathf.Max(1.5f, prop.effectStrength);
                    maxRecordedBoostMultiplier = boostStrength;
                    surfaceSpeedMultiplier = boostStrength;
                    surfaceAccelerationMultiplier = 2.2f;
                    surfaceEffectTimer = 0.25f;
                    wasOnSpeedBoost = true;
                    lastBoostSurfaceNormal = hit.normal;
                    lastBoostSlopeFactor = Mathf.Clamp01(Vector3.Angle(hit.normal, Vector3.up) / 45f);
                    isBoostGliding = false;
                    break;

                case ObjectPropertyType.JumpPad:
                    HandleJumpPadContact(receiver, prop.effectStrength);
                    break;

                case ObjectPropertyType.Slippery:
                    isOnSlippery = true;
                    surfaceSpeedMultiplier = 1.15f;
                    surfaceAccelerationMultiplier = 0.08f;
                    surfaceEffectTimer = 0.15f;
                    break;

                case ObjectPropertyType.Fragile:
                    if (peakFallSpeed > 0f)
                    {
                        receiver.ApplyImpactForce(peakFallSpeed);
                    }
                    break;
            }
        }
        else
        {
            activeJumpPad = null;
            jumpPadBounceMultiplier = 1f;
        }
    }

    private void HandleJumpPadContact(PropertyReceiver pad, float baseStrength)
    {
        if (jumpPadCooldownTimer > 0f)
        {
            return;
        }

        if (activeJumpPad != pad)
        {
            activeJumpPad = pad;
            jumpPadBounceMultiplier = 1f;
        }

        float bounceVelocity = baseStrength * jumpPadBounceMultiplier;

        if (jumpBufferTimer > 0f)
        {
            AudioManager.Play(SfxId.JumpPadBounce);
            verticalVelocity.y = baseStrength;
            peakFallSpeed = 0f;
            jumpPadBounceMultiplier = bounceDamping;
            jumpPadCooldownTimer = 0.15f;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            pendingJumpAnimation = true;
            return;
        }

        if (bounceVelocity >= minBounceVelocity)
        {
            AudioManager.Play(SfxId.JumpPadBounce);
            verticalVelocity.y = bounceVelocity;
            peakFallSpeed = 0f;
            jumpPadBounceMultiplier *= bounceDamping;
            jumpPadCooldownTimer = 0.15f;
            coyoteTimer = 0f;
            pendingJumpAnimation = true;
        }
    }

    private void HandleCursorToggle()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            SetCursorLock(!isCursorLocked);
        }
    }

    public void SetCursorLock(bool locked)
    {
        if (!IsControlledLocally)
        {
            return;
        }

        isCursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public void SetWaterState(bool inWater, PropertyDefinition waterProp)
    {
        SetWaterState(inWater, waterProp, float.NaN);
    }

    public void SetWaterState(bool inWater, PropertyDefinition waterProp, float surfaceY)
    {
        if (inWater && !waterContact)
        {
            waterEntryTimer = 0f;
            wasSwimming = false;
        }

        waterContact = inWater;
        activeWaterProperty = inWater ? waterProp : null;
        hasWaterSurface = inWater && !float.IsNaN(surfaceY);
        if (hasWaterSurface)
        {
            waterSurfaceY = surfaceY;
        }

        if (inWater)
        {
            isBoostGliding = false;
            peakFallSpeed = 0f;
        }
    }

    public void SetWaterSurfaceHeight(float surfaceY)
    {
        if (!waterContact || float.IsNaN(surfaceY))
        {
            return;
        }

        hasWaterSurface = true;
        waterSurfaceY = surfaceY;
    }
}