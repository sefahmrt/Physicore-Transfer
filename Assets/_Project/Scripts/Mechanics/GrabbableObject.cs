using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class GrabbableObject : NetworkBehaviour, IInteractable
{
    [Header("Interaction Info")]
    [Tooltip("Etkilesim arayuzunde gorunecek nesne adi.")]
    [SerializeField] private string objectName = "Object";

    [Header("Hold Distance Settings")]
    [Tooltip("Tutulan noktanin kameradan hedef mesafesi.")]
    [SerializeField] private float holdDistance = 2.2f;
    [Tooltip("Tutulan noktanin kameraya yaklasabilecegi minimum mesafe.")]
    [SerializeField] private float minHoldDistance = 1.1f;
    [Tooltip("Engellere yaklasirken kullanilan kure taramasinin yaricapi.")]
    [SerializeField] private float wallCastRadius = 0.25f;
    [Tooltip("Duvar veya engele carptiginda aradaki guvenlik payi.")]
    [SerializeField] private float wallClearanceOffset = 0.25f;
    [Tooltip("Nesnenin alt kisminin zemine girmesini engelleyen yukseklik payi.")]
    [SerializeField] private float groundClearanceOffset = 0.06f;
    [Tooltip("Duvar ve zemin carpismalarinin kontrol edilecegi katmanlar.")]
    [SerializeField] private LayerMask wallCollisionMask = ~0;

    [Header("Physics Carry Settings")]
    [Tooltip("Tutulan nesnenin hedef noktayi takip etme hizi ve kuvveti.")]
    [SerializeField] private float followForce = 24f;
    [Tooltip("Tutma aninda nesnenin hedef mesafeye yaklasma hizi (m/sn).")]
    [SerializeField] private float holdDistanceAdjustSpeed = 12f;
    [Tooltip("Tasima sirasinda nesneye uygulanabilecek maksimum dogrusal hiz (m/sn).")]
    [SerializeField] private float maxFollowSpeed = 20f;
    [Tooltip("Sol tik ile firlatma sirasinda uygulanan itme kuvveti.")]
    [SerializeField] private float throwForce = 12f;
    [Tooltip("Kameraya gore bagil rotasyonun yumusak takip hizi.")]
    [SerializeField] private float rotationFollowSpeed = 20f;
    [Tooltip("Sag tik ile dondurme sirasindaki maksimum acisal hiz (rad/sn).")]
    [SerializeField] private float maxAngularSpeed = 16f;
    [Tooltip("Tutma noktasindan uzak uclarin dondurme sirasindaki maksimum tegetsel hizi (m/sn).")]
    [SerializeField] private float maxPivotTangentialSpeed = 18f;
    [Tooltip("Sag tik basiliyken fare hareketiyle manuel dondurme hassasiyeti.")]
    [SerializeField] private float manualRotateSpeed = 0.35f;
    [Tooltip("Tutulan nokta ile hedef nokta arasindaki mesafe bu siniri asarsa tutus birakilir.")]
    [SerializeField] private float maxBreakDistance = 5.5f;
    [Tooltip("Mesafe siniri asildiktan sonra tutusun birakilmasi icin gereken sure (sn).")]
    [SerializeField] private float breakGraceDuration = 0.15f;

    private readonly NetworkVariable<bool> networkIsHeld =
        new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<ulong> networkHolderClientId =
        new NetworkVariable<ulong>(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<Vector3> networkLocalGrabOffset =
        new NetworkVariable<Vector3>(Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private Rigidbody objectRigidbody;
    private PropertyReceiver propertyReceiver;
    private Transform cameraTransform;
    private Collider[] ownColliders;
    private readonly List<IgnoredCollisionPair> ignoredPlayerCollisionPairs = new List<IgnoredCollisionPair>();
    private RaycastHit[] wallHitBuffer = new RaycastHit[16];
    private RaycastHit[] groundHitBuffer = new RaycastHit[16];
    private Quaternion relativeRotationToCamera;
    private Vector3 localGrabOffset;
    private Vector3 targetGrabWorldPoint;
    private float grabFollowDistance;
    private float breakTimer;
    private bool isHeld;
    private bool wasKinematic;
    private bool wasUsingGravity;
    private float previousLinearDamping;
    private float previousAngularDamping;
    private float previousMaxAngularVelocity;
    private CollisionDetectionMode previousCollisionMode;
    private RigidbodyInterpolation previousInterpolation;
    private Vector3 serverAimPosition;
    private Vector3 serverAimForward;
    private Quaternion serverTargetWorldRotation;
    private bool hasServerTargetState;

    private struct IgnoredCollisionPair
    {
        public Collider objectCollider;
        public Collider playerCollider;
    }

    private static readonly List<GrabbableObject> ActiveGrabbables = new List<GrabbableObject>();

    public static event Action OnAnyGrabbed;
    public static event Action OnAnyThrown;

    public bool IsHeld => IsSpawned ? networkIsHeld.Value : isHeld;
    public ulong HolderClientId => IsSpawned ? networkHolderClientId.Value : ulong.MaxValue;
    public bool IsHeldByLocalPlayer => IsSpawned
        ? (networkIsHeld.Value && NetworkManager.Singleton != null && networkHolderClientId.Value == NetworkManager.Singleton.LocalClientId)
        : isHeld;
    public bool IsLockedInteraction => IsHeld;

    public static bool TryGetHeldByClient(ulong clientId, out GrabbableObject heldObject)
    {
        for (int i = ActiveGrabbables.Count - 1; i >= 0; i--)
        {
            GrabbableObject candidate = ActiveGrabbables[i];
            if (candidate == null)
            {
                ActiveGrabbables.RemoveAt(i);
                continue;
            }

            if (candidate.IsSpawned && candidate.IsHeld && candidate.HolderClientId == clientId)
            {
                heldObject = candidate;
                return true;
            }
        }

        heldObject = null;
        return false;
    }

    private string cachedPrompt;
    private bool cachedIsHeld;
    private PropertyDefinition cachedProperty;

    public string InteractionPrompt
    {
        get
        {
            PropertyDefinition currentProp = propertyReceiver != null ? propertyReceiver.CurrentProperty : null;
            bool held = IsHeld;
            if (cachedPrompt != null && cachedIsHeld == held && cachedProperty == currentProp)
            {
                return cachedPrompt;
            }

            string propertyLine = GetColoredPropertyLine();
            cachedIsHeld = held;
            cachedProperty = currentProp;
            cachedPrompt = held
                ? LocalizationManager.Format("prompt_held_fmt", propertyLine, objectName)
                : LocalizationManager.Format("prompt_grab_fmt", propertyLine, objectName);
            return cachedPrompt;
        }
    }

    private void Awake()
    {
        objectRigidbody = GetComponent<Rigidbody>();
        propertyReceiver = GetComponentInParent<PropertyReceiver>();
        ownColliders = GetComponentsInChildren<Collider>();
        ignoredPlayerCollisionPairs.Capacity = ownColliders.Length;
        LocalizationManager.OnLanguageChanged += InvalidatePromptCache;
    }

    private void OnEnable()
    {
        if (!ActiveGrabbables.Contains(this))
        {
            ActiveGrabbables.Add(this);
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        networkIsHeld.OnValueChanged += HandleNetworkIsHeldChanged;
        networkLocalGrabOffset.OnValueChanged += HandleNetworkLocalGrabOffsetChanged;

        if (!IsServer && networkIsHeld.Value)
        {
            isHeld = true;
            localGrabOffset = networkLocalGrabOffset.Value;
        }
    }

    public override void OnNetworkDespawn()
    {
        networkIsHeld.OnValueChanged -= HandleNetworkIsHeldChanged;
        networkLocalGrabOffset.OnValueChanged -= HandleNetworkLocalGrabOffsetChanged;
        AudioManager.SetLoop(SfxId.ObjectCarryLoop, false);
        RestorePlayerCollisions();
        base.OnNetworkDespawn();
    }

    private void HandleNetworkLocalGrabOffsetChanged(Vector3 previousValue, Vector3 newValue)
    {
        localGrabOffset = newValue;
    }

    private void HandleNetworkIsHeldChanged(bool previousValue, bool newValue)
    {
        if (IsServer)
        {
            return;
        }

        isHeld = newValue;
        cachedPrompt = null;

        if (newValue)
        {
            localGrabOffset = networkLocalGrabOffset.Value;
            if (IsHeldByLocalPlayer)
            {
                AudioManager.SetLoop(SfxId.ObjectCarryLoop, true);
                OnAnyGrabbed?.Invoke();
            }
        }
        else
        {
            cameraTransform = null;
            localGrabOffset = Vector3.zero;
            rotateTickAccumulator = 0f;
            AudioManager.SetLoop(SfxId.ObjectCarryLoop, false);
            RestorePlayerCollisions();
        }
    }

    public override void OnDestroy()
    {
        ActiveGrabbables.Remove(this);
        LocalizationManager.OnLanguageChanged -= InvalidatePromptCache;
        base.OnDestroy();
    }

    private void InvalidatePromptCache(Language _)
    {
        cachedPrompt = null;
    }

    private string GetColoredPropertyLine()
    {
        if (propertyReceiver == null)
        {
            return string.Empty;
        }

        if (propertyReceiver.HasProperty && propertyReceiver.CurrentProperty != null)
        {
            PropertyDefinition prop = propertyReceiver.CurrentProperty;
            string hexColor = ColorUtility.ToHtmlStringRGB(prop.propertyColor);
            string propName = LocalizationManager.GetPropertyName(prop.propertyType, prop.displayName);
            return $"<color=#{hexColor}>{propName}</color>";
        }

        return $"<color=#888888>{LocalizationManager.Get("prompt_empty")}</color>";
    }

    public void Interact(PlayerInteraction interactor)
    {
        if (IsHeld)
        {
            RequestDrop();
        }
        else if (interactor != null)
        {
            RequestGrab(interactor, objectRigidbody.worldCenterOfMass);
        }
    }

    public void SecondaryInteract(PlayerInteraction interactor)
    {
        if (!IsHeldByLocalPlayer)
        {
            return;
        }

        Vector3 throwDirection = cameraTransform != null
            ? cameraTransform.forward
            : (Camera.main != null ? Camera.main.transform.forward : transform.forward);

        RequestThrow(throwDirection);
    }

    public void RequestGrab(PlayerInteraction interactor, Vector3 worldGrabPoint)
    {
        if (interactor == null || IsHeld)
        {
            return;
        }

        Transform targetCam = interactor.PlayerCameraTransform;
        if (targetCam == null)
        {
            return;
        }

        if (!IsSpawned)
        {
            if (TryGetComponent(out WaterVolumeEffect offlineWater))
            {
                offlineWater.PrepareForPickup();
            }
            PickUpAtPoint(targetCam, worldGrabPoint, interactor.PlayerCollider);
            return;
        }

        cameraTransform = targetCam;
        localGrabOffset = Quaternion.Inverse(transform.rotation) * (worldGrabPoint - transform.position);
        relativeRotationToCamera = Quaternion.Inverse(targetCam.rotation) * transform.rotation;
        grabFollowDistance = Mathf.Max(0.1f, Vector3.Distance(targetCam.position, worldGrabPoint));

        if (interactor.NetworkObject != null && interactor.NetworkObject.IsSpawned)
        {
            RequestGrabServerRpc(interactor.NetworkObject, targetCam.position, targetCam.rotation, worldGrabPoint);
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RequestGrabServerRpc(NetworkObjectReference playerRef, Vector3 camPos, Quaternion camRot, Vector3 worldGrabPoint, RpcParams rpcParams = default)
    {
        if (isHeld)
        {
            return;
        }

        if (TryGetComponent(out WaterVolumeEffect water))
        {
            water.PrepareForPickup();
        }

        Collider playerCollider = null;
        if (playerRef.TryGet(out NetworkObject playerObj))
        {
            playerCollider = playerObj.GetComponent<CharacterController>();
        }

        ExecuteServerGrab(rpcParams.Receive.SenderClientId, camPos, camRot, worldGrabPoint, playerCollider);
    }

    private void ExecuteServerGrab(ulong holderClientId, Vector3 camPos, Quaternion camRot, Vector3 worldGrabPoint, Collider playerCollider)
    {
        wasKinematic = objectRigidbody.isKinematic;
        wasUsingGravity = objectRigidbody.useGravity;
        previousLinearDamping = objectRigidbody.linearDamping;
        previousAngularDamping = objectRigidbody.angularDamping;
        previousMaxAngularVelocity = objectRigidbody.maxAngularVelocity;
        previousCollisionMode = objectRigidbody.collisionDetectionMode;
        previousInterpolation = objectRigidbody.interpolation;

        localGrabOffset = Quaternion.Inverse(objectRigidbody.rotation) * (worldGrabPoint - objectRigidbody.position);
        relativeRotationToCamera = Quaternion.Inverse(camRot) * objectRigidbody.rotation;

        grabFollowDistance = Mathf.Max(0.1f, Vector3.Distance(camPos, worldGrabPoint));
        targetGrabWorldPoint = worldGrabPoint;
        serverAimPosition = camPos;
        serverAimForward = camRot * Vector3.forward;
        serverTargetWorldRotation = objectRigidbody.rotation;
        hasServerTargetState = true;
        breakTimer = 0f;

        IgnorePlayerCollision(playerCollider);
        isHeld = true;
        objectRigidbody.isKinematic = false;
        objectRigidbody.useGravity = false;
        objectRigidbody.linearVelocity = Vector3.zero;
        objectRigidbody.angularVelocity = Vector3.zero;
        objectRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        objectRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        objectRigidbody.linearDamping = 0f;
        objectRigidbody.angularDamping = 0f;
        objectRigidbody.maxAngularVelocity = Mathf.Max(previousMaxAngularVelocity, maxAngularSpeed);

        networkLocalGrabOffset.Value = localGrabOffset;
        networkHolderClientId.Value = holderClientId;
        networkIsHeld.Value = true;

        BroadcastGrabSfxRpc();
        if (IsHeldByLocalPlayer)
        {
            AudioManager.SetLoop(SfxId.ObjectCarryLoop, true);
            OnAnyGrabbed?.Invoke();
        }
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    private void BroadcastGrabSfxRpc()
    {
        AudioManager.PlayAt(SfxId.ObjectGrab, transform.position);
    }

    public void RequestDrop(bool playSound = true)
    {
        if (!IsSpawned)
        {
            Drop(playSound);
            return;
        }

        if (!IsHeldByLocalPlayer)
        {
            return;
        }

        cameraTransform = null;
        AudioManager.SetLoop(SfxId.ObjectCarryLoop, false);
        RequestDropServerRpc(playSound);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RequestDropServerRpc(bool playSound, RpcParams rpcParams = default)
    {
        if (!isHeld || rpcParams.Receive.SenderClientId != networkHolderClientId.Value)
        {
            return;
        }

        ReleaseHold(clampResidualVelocity: true, resetVelocity: false);
        if (playSound)
        {
            BroadcastDropSfxRpc();
        }
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    private void BroadcastDropSfxRpc()
    {
        AudioManager.PlayAt(SfxId.ObjectDrop, transform.position);
    }

    public void RequestThrow(Vector3 direction)
    {
        if (!IsSpawned)
        {
            Throw(direction);
            return;
        }

        if (!IsHeldByLocalPlayer)
        {
            return;
        }

        cameraTransform = null;
        AudioManager.SetLoop(SfxId.ObjectCarryLoop, false);
        OnAnyThrown?.Invoke();
        RequestThrowServerRpc(direction);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RequestThrowServerRpc(Vector3 direction, RpcParams rpcParams = default)
    {
        if (!isHeld || rpcParams.Receive.SenderClientId != networkHolderClientId.Value)
        {
            return;
        }

        ReleaseHold(clampResidualVelocity: false, resetVelocity: true);
        objectRigidbody.AddForce(direction * throwForce, ForceMode.Impulse);
        BroadcastThrowSfxRpc();
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    private void BroadcastThrowSfxRpc()
    {
        AudioManager.PlayAt(SfxId.ObjectThrow, transform.position);
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    private void BroadcastTetherBreakSfxRpc()
    {
        AudioManager.PlayAt(SfxId.ObjectTetherBreak, transform.position);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone, Delivery = RpcDelivery.Unreliable)]
    private void UpdateHoldTargetServerRpc(Vector3 aimPos, Vector3 aimForward, Quaternion targetWorldRot, Vector3 targetHoldPos, Vector3 targetVelocity, RpcParams rpcParams = default)
    {
        if (!isHeld || rpcParams.Receive.SenderClientId != networkHolderClientId.Value)
        {
            return;
        }

        serverAimPosition = aimPos;
        serverAimForward = aimForward.sqrMagnitude > 0.0001f ? aimForward.normalized : Vector3.forward;
        serverTargetWorldRotation = targetWorldRot;
        targetGrabWorldPoint = targetHoldPos;
        hasServerTargetState = true;
    }

    public void ForceReleaseLocal()
    {
        if (!isHeld)
        {
            return;
        }

        cameraTransform = null;
        localGrabOffset = Vector3.zero;
        rotateTickAccumulator = 0f;
        AudioManager.SetLoop(SfxId.ObjectCarryLoop, false);
        RestorePlayerCollisions();

        if (!IsSpawned || IsServer)
        {
            ReleaseHold(clampResidualVelocity: false, resetVelocity: true);
        }
        else
        {
            isHeld = false;
        }
    }

    public void PickUpAtPoint(Transform targetCameraTransform, Vector3 worldGrabPoint)
    {
        PickUpAtPoint(targetCameraTransform, worldGrabPoint, null);
    }

    public void PickUpAtPoint(Transform targetCameraTransform, Vector3 worldGrabPoint, Collider playerCollider)
    {
        if (isHeld || targetCameraTransform == null)
        {
            return;
        }

        cameraTransform = targetCameraTransform;
        wasKinematic = objectRigidbody.isKinematic;
        wasUsingGravity = objectRigidbody.useGravity;
        previousLinearDamping = objectRigidbody.linearDamping;
        previousAngularDamping = objectRigidbody.angularDamping;
        previousMaxAngularVelocity = objectRigidbody.maxAngularVelocity;
        previousCollisionMode = objectRigidbody.collisionDetectionMode;
        previousInterpolation = objectRigidbody.interpolation;

        localGrabOffset = Quaternion.Inverse(objectRigidbody.rotation) * (worldGrabPoint - objectRigidbody.position);
        relativeRotationToCamera = Quaternion.Inverse(cameraTransform.rotation) * objectRigidbody.rotation;

        grabFollowDistance = Mathf.Max(0.1f, Vector3.Distance(cameraTransform.position, worldGrabPoint));
        targetGrabWorldPoint = worldGrabPoint;
        breakTimer = 0f;

        IgnorePlayerCollision(playerCollider);
        isHeld = true;
        objectRigidbody.isKinematic = false;
        objectRigidbody.useGravity = false;
        objectRigidbody.linearVelocity = Vector3.zero;
        objectRigidbody.angularVelocity = Vector3.zero;
        objectRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        objectRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        objectRigidbody.linearDamping = 0f;
        objectRigidbody.angularDamping = 0f;
        objectRigidbody.maxAngularVelocity = Mathf.Max(previousMaxAngularVelocity, maxAngularSpeed);

        AudioManager.Play(SfxId.ObjectGrab);
        AudioManager.SetLoop(SfxId.ObjectCarryLoop, true);
        OnAnyGrabbed?.Invoke();
    }

    private float rotateTickAccumulator;
    private float nextRotateTickTime;

    public void AddManualRotation(Vector2 mouseDelta)
    {
        if (!IsHeldByLocalPlayer || cameraTransform == null)
        {
            return;
        }

        Quaternion yaw = Quaternion.AngleAxis(-mouseDelta.x * manualRotateSpeed, Vector3.up);
        Quaternion pitch = Quaternion.AngleAxis(mouseDelta.y * manualRotateSpeed, Vector3.right);
        relativeRotationToCamera = (yaw * pitch * relativeRotationToCamera).normalized;

        rotateTickAccumulator += mouseDelta.magnitude;
        if (rotateTickAccumulator >= 18f && Time.unscaledTime >= nextRotateTickTime)
        {
            rotateTickAccumulator = 0f;
            nextRotateTickTime = Time.unscaledTime + 0.06f;
            AudioManager.Play(SfxId.ObjectRotateTick);
        }
    }

    public void Drop(bool playSound = true)
    {
        if (IsSpawned)
        {
            if (IsServer && isHeld)
            {
                ReleaseHold(clampResidualVelocity: true, resetVelocity: false);
                if (playSound)
                {
                    BroadcastDropSfxRpc();
                }
            }
            else if (IsHeldByLocalPlayer)
            {
                RequestDrop(playSound);
            }
            return;
        }

        if (!isHeld)
        {
            return;
        }

        ReleaseHold(clampResidualVelocity: true, resetVelocity: false);
        if (playSound)
        {
            AudioManager.Play(SfxId.ObjectDrop);
        }
    }

    public void Throw(Vector3 direction)
    {
        if (IsSpawned)
        {
            if (IsServer && isHeld)
            {
                ReleaseHold(clampResidualVelocity: false, resetVelocity: true);
                objectRigidbody.AddForce(direction * throwForce, ForceMode.Impulse);
                BroadcastThrowSfxRpc();
            }
            else if (IsHeldByLocalPlayer)
            {
                RequestThrow(direction);
            }
            return;
        }

        if (!isHeld)
        {
            return;
        }

        ReleaseHold(clampResidualVelocity: false, resetVelocity: true);
        objectRigidbody.AddForce(direction * throwForce, ForceMode.Impulse);
        AudioManager.Play(SfxId.ObjectThrow);
        OnAnyThrown?.Invoke();
    }

    private void ReleaseHold(bool clampResidualVelocity, bool resetVelocity)
    {
        if (!isHeld)
        {
            return;
        }

        isHeld = false;
        hasServerTargetState = false;
        cameraTransform = null;
        localGrabOffset = Vector3.zero;
        breakTimer = 0f;
        rotateTickAccumulator = 0f;
        AudioManager.SetLoop(SfxId.ObjectCarryLoop, false);

        RestorePlayerCollisions();

        if (IsSpawned && IsServer)
        {
            networkIsHeld.Value = false;
            networkHolderClientId.Value = ulong.MaxValue;
            networkLocalGrabOffset.Value = Vector3.zero;
        }

        objectRigidbody.useGravity = wasUsingGravity;
        objectRigidbody.isKinematic = wasKinematic;
        objectRigidbody.collisionDetectionMode = previousCollisionMode;
        objectRigidbody.interpolation = previousInterpolation;
        objectRigidbody.linearDamping = previousLinearDamping;
        objectRigidbody.angularDamping = previousAngularDamping;
        objectRigidbody.maxAngularVelocity = previousMaxAngularVelocity;

        if (objectRigidbody.isKinematic)
        {
            return;
        }

        if (resetVelocity)
        {
            objectRigidbody.linearVelocity = Vector3.zero;
            objectRigidbody.angularVelocity = Vector3.zero;
        }
        else if (clampResidualVelocity)
        {
            objectRigidbody.linearVelocity = Vector3.ClampMagnitude(objectRigidbody.linearVelocity, 2.5f);
            objectRigidbody.angularVelocity = Vector3.ClampMagnitude(objectRigidbody.angularVelocity, 1.5f);
        }
    }

    public Vector3 GetCurrentGrabWorldPoint()
    {
        Vector3 offset = IsSpawned ? networkLocalGrabOffset.Value : localGrabOffset;
        return transform.position + transform.rotation * offset;
    }

    private Vector3 GetPhysicsGrabWorldPoint()
    {
        return objectRigidbody.position + objectRigidbody.rotation * localGrabOffset;
    }

    private void UpdateTargetGrabPointFromAim(Quaternion targetRotation)
    {
        if (cameraTransform == null)
        {
            return;
        }

        UpdateTargetGrabPointFromAim(cameraTransform.position, cameraTransform.forward.normalized, targetRotation);
    }

    private void UpdateTargetGrabPointFromAim(Vector3 rayOrigin, Vector3 forwardDir, Quaternion targetRotation)
    {
        float desiredDistance = grabFollowDistance;

        int hitCount = RaycastWithGrowingBuffer(
            rayOrigin,
            forwardDir,
            wallCastRadius,
            desiredDistance,
            wallCollisionMask,
            ref wallHitBuffer
        );
        float closestHit = desiredDistance;

        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = wallHitBuffer[i].collider;
            if (IsOwnCollider(hitCollider) || hitCollider.GetComponentInParent<FirstPersonController>() != null)
            {
                continue;
            }

            float safeDist = wallHitBuffer[i].distance - wallClearanceOffset;
            if (safeDist < closestHit)
            {
                closestHit = Mathf.Max(0f, safeDist);
            }
        }

        Vector3 desiredPoint = rayOrigin + forwardDir * closestHit;

        float grabToBottomOffset = GetBottomOffsetFromGrabPoint(targetRotation);
        float rayCheckLength = grabToBottomOffset + groundClearanceOffset + 0.35f;
        Vector3 downOrigin = desiredPoint + Vector3.up * 0.1f;

        int groundHitCount = RaycastWithGrowingBuffer(
            downOrigin,
            Vector3.down,
            0f,
            rayCheckLength + 0.1f,
            wallCollisionMask,
            ref groundHitBuffer
        );
        float highestGroundY = float.NegativeInfinity;

        for (int i = 0; i < groundHitCount; i++)
        {
            Collider hitCollider = groundHitBuffer[i].collider;
            if (IsOwnCollider(hitCollider) || hitCollider.GetComponentInParent<FirstPersonController>() != null)
            {
                continue;
            }

            if (groundHitBuffer[i].point.y > highestGroundY)
            {
                highestGroundY = groundHitBuffer[i].point.y;
            }
        }

        if (highestGroundY > float.NegativeInfinity)
        {
            float minAllowedGrabY = highestGroundY + grabToBottomOffset + groundClearanceOffset;
            if (desiredPoint.y < minAllowedGrabY)
            {
                desiredPoint.y = minAllowedGrabY;
            }
        }

        targetGrabWorldPoint = desiredPoint;
    }

    private static int RaycastWithGrowingBuffer(
        Vector3 origin,
        Vector3 direction,
        float radius,
        float distance,
        LayerMask layerMask,
        ref RaycastHit[] hitBuffer)
    {
        int hitCount = CastNonAlloc(origin, direction, radius, distance, layerMask, hitBuffer);

        while (hitCount == hitBuffer.Length)
        {
            Array.Resize(ref hitBuffer, hitBuffer.Length * 2);
            hitCount = CastNonAlloc(origin, direction, radius, distance, layerMask, hitBuffer);
        }

        return hitCount;
    }

    private static int CastNonAlloc(
        Vector3 origin,
        Vector3 direction,
        float radius,
        float distance,
        LayerMask layerMask,
        RaycastHit[] hitBuffer)
    {
        return radius > 0f
            ? Physics.SphereCastNonAlloc(
                origin,
                radius,
                direction,
                hitBuffer,
                distance,
                layerMask,
                QueryTriggerInteraction.Ignore
            )
            : Physics.RaycastNonAlloc(
                origin,
                direction,
                hitBuffer,
                distance,
                layerMask,
                QueryTriggerInteraction.Ignore
            );
    }

    private float GetBottomOffsetFromGrabPoint(Quaternion targetRotation)
    {
        Transform rbTransform = objectRigidbody.transform;
        Quaternion invRbRot = Quaternion.Inverse(rbTransform.rotation);
        float minY = float.PositiveInfinity;
        bool hasCollider = false;

        for (int i = 0; i < ownColliders.Length; i++)
        {
            Collider col = ownColliders[i];
            if (col == null || col.isTrigger)
            {
                continue;
            }

            hasCollider = true;

            if (col is BoxCollider box)
            {
                minY = Mathf.Min(minY, GetTransformedBoxMinY(box.transform, rbTransform, invRbRot, box.center, box.size, targetRotation));
            }
            else if (col is SphereCollider sphere)
            {
                Vector3 rbCenter = invRbRot * (sphere.transform.TransformPoint(sphere.center) - rbTransform.position);
                Vector3 s = sphere.transform.lossyScale;
                float worldRadius = sphere.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                minY = Mathf.Min(minY, (targetRotation * rbCenter).y - worldRadius);
            }
            else if (col is CapsuleCollider capsule)
            {
                minY = Mathf.Min(minY, GetTransformedCapsuleMinY(capsule, rbTransform, invRbRot, targetRotation));
            }
            else if (col is MeshCollider meshCol && meshCol.sharedMesh != null)
            {
                Bounds meshBounds = meshCol.sharedMesh.bounds;
                minY = Mathf.Min(minY, GetTransformedBoxMinY(meshCol.transform, rbTransform, invRbRot, meshBounds.center, meshBounds.size, targetRotation));
            }
            else
            {
                Bounds worldBounds = col.bounds;
                Vector3 rbCenter = invRbRot * (worldBounds.center - rbTransform.position);
                Vector3 half = worldBounds.extents;
                Vector3 axisX = invRbRot * new Vector3(half.x, 0f, 0f);
                Vector3 axisY = invRbRot * new Vector3(0f, half.y, 0f);
                Vector3 axisZ = invRbRot * new Vector3(0f, 0f, half.z);
                float centerY = (targetRotation * rbCenter).y;
                float extentY =
                    Mathf.Abs((targetRotation * axisX).y) +
                    Mathf.Abs((targetRotation * axisY).y) +
                    Mathf.Abs((targetRotation * axisZ).y);
                minY = Mathf.Min(minY, centerY - extentY);
            }
        }

        if (!hasCollider)
        {
            return 0.5f;
        }

        float grabY = (targetRotation * localGrabOffset).y;
        return Mathf.Max(0.05f, grabY - minY);
    }

    private static float GetTransformedBoxMinY(
        Transform colTransform,
        Transform rbTransform,
        Quaternion invRbRot,
        Vector3 localCenter,
        Vector3 localSize,
        Quaternion targetRotation)
    {
        Vector3 rbCenter = invRbRot * (colTransform.TransformPoint(localCenter) - rbTransform.position);
        Vector3 half = localSize * 0.5f;

        Vector3 axisX = invRbRot * colTransform.TransformVector(new Vector3(half.x, 0f, 0f));
        Vector3 axisY = invRbRot * colTransform.TransformVector(new Vector3(0f, half.y, 0f));
        Vector3 axisZ = invRbRot * colTransform.TransformVector(new Vector3(0f, 0f, half.z));

        float centerY = (targetRotation * rbCenter).y;
        float extentY =
            Mathf.Abs((targetRotation * axisX).y) +
            Mathf.Abs((targetRotation * axisY).y) +
            Mathf.Abs((targetRotation * axisZ).y);

        return centerY - extentY;
    }

    private static float GetTransformedCapsuleMinY(
        CapsuleCollider capsule,
        Transform rbTransform,
        Quaternion invRbRot,
        Quaternion targetRotation)
    {
        Transform colTransform = capsule.transform;
        Vector3 s = colTransform.lossyScale;
        Vector3 localAxis;
        float axisScale;
        float radiusScale;

        switch (capsule.direction)
        {
            case 0:
                localAxis = Vector3.right;
                axisScale = Mathf.Abs(s.x);
                radiusScale = Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z));
                break;
            case 2:
                localAxis = Vector3.forward;
                axisScale = Mathf.Abs(s.z);
                radiusScale = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y));
                break;
            default:
                localAxis = Vector3.up;
                axisScale = Mathf.Abs(s.y);
                radiusScale = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
                break;
        }

        float worldRadius = capsule.radius * radiusScale;
        float halfSegment = Mathf.Max(0f, capsule.height * 0.5f * axisScale - worldRadius);
        Vector3 rbCenter = invRbRot * (colTransform.TransformPoint(capsule.center) - rbTransform.position);
        Vector3 rbAxis = (invRbRot * colTransform.TransformDirection(localAxis)).normalized;

        Vector3 endA = rbCenter + rbAxis * halfSegment;
        Vector3 endB = rbCenter - rbAxis * halfSegment;
        return Mathf.Min((targetRotation * endA).y, (targetRotation * endB).y) - worldRadius;
    }

    private bool IsOwnCollider(Collider col)
    {
        for (int i = 0; i < ownColliders.Length; i++)
        {
            if (ownColliders[i] == col)
            {
                return true;
            }
        }
        return false;
    }

    private void IgnorePlayerCollision(Collider playerCollider)
    {
        if (playerCollider == null || !playerCollider.enabled || !playerCollider.gameObject.activeInHierarchy)
        {
            return;
        }

        for (int i = 0; i < ownColliders.Length; i++)
        {
            Collider objectCollider = ownColliders[i];
            if (objectCollider == null ||
                !objectCollider.enabled ||
                !objectCollider.gameObject.activeInHierarchy ||
                Physics.GetIgnoreCollision(objectCollider, playerCollider))
            {
                continue;
            }

            Physics.IgnoreCollision(objectCollider, playerCollider, true);
            ignoredPlayerCollisionPairs.Add(new IgnoredCollisionPair
            {
                objectCollider = objectCollider,
                playerCollider = playerCollider
            });
        }
    }

    private void RestorePlayerCollisions()
    {
        for (int i = 0; i < ignoredPlayerCollisionPairs.Count; i++)
        {
            IgnoredCollisionPair pair = ignoredPlayerCollisionPairs[i];
            if (pair.objectCollider != null &&
                pair.objectCollider.gameObject.activeInHierarchy &&
                pair.playerCollider != null &&
                pair.playerCollider.gameObject.activeInHierarchy)
            {
                Physics.IgnoreCollision(pair.objectCollider, pair.playerCollider, false);
            }
        }

        ignoredPlayerCollisionPairs.Clear();
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (dt <= 0f)
        {
            return;
        }

        if (IsSpawned)
        {
            if (IsHeldByLocalPlayer && cameraTransform != null && !IsServer)
            {
                float targetHoldDistance = Mathf.Max(minHoldDistance, holdDistance);
                grabFollowDistance = Mathf.MoveTowards(grabFollowDistance, targetHoldDistance, holdDistanceAdjustSpeed * dt);
                Quaternion clientTargetRotation = (cameraTransform.rotation * relativeRotationToCamera).normalized;
                UpdateTargetGrabPointFromAim(cameraTransform.position, cameraTransform.forward.normalized, clientTargetRotation);
                Vector3 currentGrab = GetPhysicsGrabWorldPoint();
                Vector3 grabErr = targetGrabWorldPoint - currentGrab;
                Vector3 desiredVel = Vector3.ClampMagnitude(grabErr * followForce, maxFollowSpeed);
                UpdateHoldTargetServerRpc(
                    cameraTransform.position,
                    cameraTransform.forward.normalized,
                    clientTargetRotation,
                    targetGrabWorldPoint,
                    desiredVel);
                return;
            }

            if (!IsServer || !isHeld)
            {
                return;
            }

            float serverTargetHoldDistance = Mathf.Max(minHoldDistance, holdDistance);
            grabFollowDistance = Mathf.MoveTowards(grabFollowDistance, serverTargetHoldDistance, holdDistanceAdjustSpeed * dt);

            Quaternion targetWorldRotation = serverTargetWorldRotation;
            if (cameraTransform != null && IsHeldByLocalPlayer)
            {
                targetWorldRotation = (cameraTransform.rotation * relativeRotationToCamera).normalized;
                UpdateTargetGrabPointFromAim(cameraTransform.position, cameraTransform.forward.normalized, targetWorldRotation);
            }
            else if (hasServerTargetState)
            {
                UpdateTargetGrabPointFromAim(serverAimPosition, serverAimForward, targetWorldRotation);
            }

            ApplyHoldPhysicsStep(targetWorldRotation, dt);
            return;
        }

        if (!isHeld || cameraTransform == null)
        {
            return;
        }

        float offlineTargetHoldDistance = Mathf.Max(minHoldDistance, holdDistance);
        grabFollowDistance = Mathf.MoveTowards(grabFollowDistance, offlineTargetHoldDistance, holdDistanceAdjustSpeed * dt);

        Quaternion offlineTargetRotation = (cameraTransform.rotation * relativeRotationToCamera).normalized;
        UpdateTargetGrabPointFromAim(offlineTargetRotation);
        ApplyHoldPhysicsStep(offlineTargetRotation, dt);
    }

    private void ApplyHoldPhysicsStep(Quaternion targetWorldRotation, float dt)
    {
        Vector3 currentGrabPoint = GetPhysicsGrabWorldPoint();
        Vector3 grabError = targetGrabWorldPoint - currentGrabPoint;

        if (grabError.magnitude > maxBreakDistance)
        {
            breakTimer += dt;
            if (breakTimer >= breakGraceDuration)
            {
                if (IsSpawned && IsServer)
                {
                    BroadcastTetherBreakSfxRpc();
                }
                else
                {
                    AudioManager.Play(SfxId.ObjectTetherBreak);
                }
                ReleaseHold(clampResidualVelocity: false, resetVelocity: true);
                return;
            }
        }
        else
        {
            breakTimer = 0f;
        }

        Quaternion currentRotation = objectRigidbody.rotation;
        Quaternion deltaRotation = targetWorldRotation * Quaternion.Inverse(currentRotation);
        if (deltaRotation.w < 0f)
        {
            deltaRotation = new Quaternion(-deltaRotation.x, -deltaRotation.y, -deltaRotation.z, -deltaRotation.w);
        }

        deltaRotation.ToAngleAxis(out float angleDeg, out Vector3 rotationAxis);
        bool hasRotationDelta = !float.IsNaN(rotationAxis.x) && rotationAxis.sqrMagnitude >= 0.000001f && angleDeg >= 0.001f;

        Vector3 desiredAngularVelocity = Vector3.zero;
        Quaternion predictedNextRotation = currentRotation;

        if (hasRotationDelta)
        {
            rotationAxis.Normalize();
            float leverArm = (localGrabOffset - objectRigidbody.centerOfMass).magnitude;
            float effectiveMaxAngularSpeed = leverArm > 0.01f
                ? Mathf.Min(maxAngularSpeed, maxPivotTangentialSpeed / leverArm)
                : maxAngularSpeed;

            float desiredAngleStepRad = angleDeg * Mathf.Deg2Rad * Mathf.Clamp01(rotationFollowSpeed * dt);
            float stepAngleRad = Mathf.Min(desiredAngleStepRad, effectiveMaxAngularSpeed * dt);

            desiredAngularVelocity = rotationAxis * (stepAngleRad / dt);
            predictedNextRotation = (Quaternion.AngleAxis(stepAngleRad * Mathf.Rad2Deg, rotationAxis) * currentRotation).normalized;
        }

        Vector3 desiredFollowVelocity = Vector3.ClampMagnitude(grabError * followForce, maxFollowSpeed);
        float maxNoOvershootSpeed = grabError.magnitude / dt;
        if (desiredFollowVelocity.magnitude > maxNoOvershootSpeed)
        {
            desiredFollowVelocity = grabError / dt;
        }

        Vector3 desiredNextGrabPoint = currentGrabPoint + desiredFollowVelocity * dt;
        Vector3 nextRootPosition = desiredNextGrabPoint - predictedNextRotation * localGrabOffset;

        Vector3 currentCoM = objectRigidbody.position + currentRotation * objectRigidbody.centerOfMass;
        Vector3 nextCoM = nextRootPosition + predictedNextRotation * objectRigidbody.centerOfMass;
        Vector3 desiredLinearVelocity = (nextCoM - currentCoM) / dt;

        objectRigidbody.angularVelocity = desiredAngularVelocity;
        objectRigidbody.linearVelocity = desiredLinearVelocity;
    }

    private float nextImpactSfxTime;

    private void OnCollisionEnter(Collision collision)
    {
        if (IsSpawned && !IsServer)
        {
            return;
        }

        if (Time.timeSinceLevelLoad < 0.5f || Time.time < nextImpactSfxTime)
        {
            return;
        }

        if (collision.collider == null || collision.collider.GetComponentInParent<FirstPersonController>() != null)
        {
            return;
        }

        float impactSpeed = collision.relativeVelocity.magnitude;
        if (impactSpeed < 1.8f)
        {
            return;
        }

        float t = Mathf.InverseLerp(1.8f, 12f, impactSpeed);
        float volumeScale = Mathf.Lerp(0.22f, 1f, t);
        Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
        nextImpactSfxTime = Time.time + 0.12f;

        if (IsSpawned)
        {
            BroadcastImpactSfxRpc(point, volumeScale);
        }
        else
        {
            AudioManager.PlayAt(SfxId.ObjectImpact, point, volumeScale);
        }
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    private void BroadcastImpactSfxRpc(Vector3 point, float volumeScale)
    {
        AudioManager.PlayAt(SfxId.ObjectImpact, point, volumeScale);
    }

    private void OnDisable()
    {
        ActiveGrabbables.Remove(this);
        if (!IsSpawned || IsServer)
        {
            Drop(playSound: false);
        }
        else
        {
            AudioManager.SetLoop(SfxId.ObjectCarryLoop, false);
            RestorePlayerCollisions();
        }
    }
}