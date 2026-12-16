using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerInteraction : NetworkBehaviour
{
    [Header("Raycast Settings")]
    [Tooltip("Bakis isinin cikacagi oyuncu kamerasi.")]
    [SerializeField] private Camera playerCamera;
    [Tooltip("Nesnelerle etkilesime girebilecegin maksimum mesafe.")]
    [SerializeField] private float interactionRange = 3.5f;
    [Tooltip("Etkilesime girilebilir nesnelerin katman maskesi.")]
    [SerializeField] private LayerMask interactableMask;
    [Tooltip("Uzerine gelindiginde outline cizilecek nesnelerin katman maskesi.")]
    [SerializeField] private LayerMask outlineMask;

    [Header("Carry Settings")]
    [Tooltip("Sag tik dondurme sirasinda kamera bakisini kilitleyen kontrolcu.")]
    [SerializeField] private FirstPersonController playerController;
    [Tooltip("Tutulan nesnelere giden elektrik isininin ortak cikis noktasi.")]
    [SerializeField] private Transform tetherOriginPoint;

    public event Action<IInteractable> OnTargetChanged;

    private IInteractable currentTarget;
    private Vector3 currentTargetHitPoint;
    private bool hasTargetHitPoint;
    private string lastPublishedPrompt;
    private GrabbableObject heldObject;
    private GrabbableObject pendingGrabObject;
    private float pendingGrabExpireTime;
    private InteractableOutline currentOutline;
    private CharacterController playerCharacterController;
    private readonly RaycastHit[] interactionHitBuffer = new RaycastHit[32];

    public Transform PlayerCameraTransform => playerCamera != null ? playerCamera.transform : transform;
    public Transform TetherOriginPoint => tetherOriginPoint;
    public Vector3 AimDirection => PlayerCameraTransform.forward;
    public bool HasLockedTarget => heldObject != null;
    public Collider PlayerCollider => playerCharacterController;
    public bool IsControlledLocally => IsSpawned
        ? IsOwner
        : (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening);

    private void Awake()
    {
        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
        }

        if (playerController == null)
        {
            playerController = GetComponent<FirstPersonController>();
        }

        playerCharacterController = GetComponent<CharacterController>();
        if (playerCharacterController == null && playerController != null)
        {
            playerCharacterController = playerController.GetComponent<CharacterController>();
        }
    }

    private void Update()
    {
        if (!IsControlledLocally || SceneManager.GetActiveScene().name == SceneFlowManager.MainMenuScene)
        {
            return;
        }

        if (playerCamera == null)
        {
            ClearOutline();
            SetLookLock(false);
            UpdateTarget(null, Vector3.zero, false);
            return;
        }

        if (Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked)
        {
            SetLookLock(false);
            return;
        }

        if (pendingGrabObject != null)
        {
            if (pendingGrabObject.IsHeldByLocalPlayer)
            {
                heldObject = pendingGrabObject;
                pendingGrabObject = null;
                ClearOutline();
                lastPublishedPrompt = heldObject.InteractionPrompt;
                OnTargetChanged?.Invoke(heldObject);
            }
            else if ((pendingGrabObject.IsHeld && !pendingGrabObject.IsHeldByLocalPlayer) || Time.unscaledTime > pendingGrabExpireTime)
            {
                pendingGrabObject = null;
            }
        }

        if (heldObject != null)
        {
            ClearOutline();

            if (!heldObject.IsHeld)
            {
                heldObject = null;
                SetLookLock(false);
                UpdateTarget(null, Vector3.zero, false);
            }
            else
            {
                HandleHeldInput();
                RefreshCurrentTargetPrompt();
                return;
            }
        }

        SetLookLock(false);
        DetectTargetAndOutline();
        HandleWorldInput();
        RefreshCurrentTargetPrompt();
    }

    public void RefreshCurrentTargetPrompt()
    {
        IInteractable activeTarget = heldObject != null ? heldObject : currentTarget;

        if (activeTarget == null)
        {
            if (lastPublishedPrompt != null)
            {
                lastPublishedPrompt = null;
                OnTargetChanged?.Invoke(null);
            }
            return;
        }

        string nextPrompt = activeTarget.InteractionPrompt;
        if (currentTarget == activeTarget && nextPrompt == lastPublishedPrompt)
        {
            return;
        }

        lastPublishedPrompt = nextPrompt;
        OnTargetChanged?.Invoke(activeTarget);
    }

    private void DetectTargetAndOutline()
    {
        if (playerCamera == null)
        {
            ClearOutline();
            UpdateTarget(null, Vector3.zero, false);
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        LayerMask combinedMask = interactableMask | outlineMask;

        if (TryGetFirstValidHit(ray, out RaycastHit hit))
        {
            if ((combinedMask.value & (1 << hit.collider.gameObject.layer)) == 0)
            {
                ClearOutline();
                UpdateTarget(null, Vector3.zero, false);
                return;
            }

            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            UpdateTarget(interactable, hit.point, true);

            InteractableOutline outline = hit.collider.GetComponentInParent<InteractableOutline>();
            if (outline == null)
            {
                outline = hit.collider.GetComponentInChildren<InteractableOutline>();
            }

            WaterVolumeEffect waterEffect = hit.collider.GetComponentInParent<WaterVolumeEffect>();
            if (waterEffect != null && waterEffect.IsWaterActive)
            {
                outline = null;
            }

            SetOutline(outline);
            return;
        }

        ClearOutline();
        UpdateTarget(null, Vector3.zero, false);
    }
    private bool TryGetFirstValidHit(Ray ray, out RaycastHit firstHit)
    {
        firstHit = default;
        int hitCount = Physics.RaycastNonAlloc(ray, interactionHitBuffer, interactionRange, ~0, QueryTriggerInteraction.Collide);
        int viewmodelLayer = LayerMask.NameToLayer("WeaponViewmodel");

        for (int i = 1; i < hitCount; i++)
        {
            RaycastHit key = interactionHitBuffer[i];
            int j = i - 1;
            while (j >= 0 && interactionHitBuffer[j].distance > key.distance)
            {
                interactionHitBuffer[j + 1] = interactionHitBuffer[j];
                j--;
            }
            interactionHitBuffer[j + 1] = key;
        }

        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = interactionHitBuffer[i].collider;
            if (hitCollider == null || hitCollider == playerCharacterController)
            {
                continue;
            }

            if (viewmodelLayer >= 0 && hitCollider.gameObject.layer == viewmodelLayer)
            {
                continue;
            }

            if (hitCollider.GetComponentInParent<FirstPersonController>() != null)
            {
                continue;
            }

            if (hitCollider.isTrigger && hitCollider.GetComponentInParent<IInteractable>() == null)
            {
                continue;
            }

            firstHit = interactionHitBuffer[i];
            return true;
        }

        return false;
    }

    private void SetOutline(InteractableOutline newOutline)
    {
        if (currentOutline == newOutline)
        {
            return;
        }

        ClearOutline();

        currentOutline = newOutline;
        if (currentOutline != null)
        {
            currentOutline.SetOutline(true);
        }
    }

    private void ClearOutline()
    {
        if (currentOutline != null)
        {
            currentOutline.SetOutline(false);
            currentOutline = null;
        }
    }

    private void UpdateTarget(IInteractable newTarget, Vector3 hitPoint, bool hasHit)
    {
        currentTargetHitPoint = hitPoint;
        hasTargetHitPoint = hasHit;

        if (currentTarget == newTarget)
        {
            return;
        }

        currentTarget = newTarget;
        lastPublishedPrompt = currentTarget != null ? currentTarget.InteractionPrompt : null;
        OnTargetChanged?.Invoke(currentTarget);
    }

    private void HandleWorldInput()
    {
        if (Keyboard.current == null || currentTarget == null)
        {
            return;
        }

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (currentTarget is GrabbableObject grabbable)
            {
                if (GrabbableObject.IsSupportingPlayer(playerCharacterController, grabbable))
                {
                    return;
                }

                Ray ray = new Ray(PlayerCameraTransform.position, PlayerCameraTransform.forward);
                Vector3 grabPoint = hasTargetHitPoint ? currentTargetHitPoint : grabbable.transform.position;

                if (Physics.Raycast(ray, out RaycastHit hit, interactionRange, interactableMask | outlineMask, QueryTriggerInteraction.Collide))
                {
                    if (hit.collider.GetComponentInParent<GrabbableObject>() == grabbable)
                    {
                        grabPoint = hit.point;
                    }
                }

                grabbable.RequestGrab(this, grabPoint);

                if (grabbable.IsHeldByLocalPlayer)
                {
                    heldObject = grabbable;
                    pendingGrabObject = null;
                    ClearOutline();
                    lastPublishedPrompt = heldObject.InteractionPrompt;
                    OnTargetChanged?.Invoke(heldObject);
                }
                else
                {
                    pendingGrabObject = grabbable;
                    pendingGrabExpireTime = Time.unscaledTime + 1.5f;
                }
            }
            else
            {
                currentTarget.Interact(this);
            }
        }
    }

    private void HandleHeldInput()
    {
        if (GrabbableObject.IsSupportingPlayer(playerCharacterController, heldObject))
        {
            heldObject.RequestDrop();
            heldObject = null;
            SetLookLock(false);
            UpdateTarget(null, Vector3.zero, false);
            return;
        }

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            heldObject.RequestDrop();
            heldObject = null;
            SetLookLock(false);
            UpdateTarget(null, Vector3.zero, false);
            return;
        }

        if (Mouse.current != null)
        {
            if (Mouse.current.rightButton.isPressed)
            {
                bool wasLookLocked = playerController != null && playerController.IsLookLocked;
                SetLookLock(true);

                if (wasLookLocked || playerController == null)
                {
                    Vector2 mouseDelta = Mouse.current.delta.ReadValue();
                    if (mouseDelta.sqrMagnitude > 0.001f)
                    {
                        heldObject.AddManualRotation(mouseDelta);
                    }
                }
            }
            else
            {
                SetLookLock(false);

                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    heldObject.RequestThrow(AimDirection);
                    heldObject = null;
                    UpdateTarget(null, Vector3.zero, false);
                }
            }
        }
    }

    private void SetLookLock(bool locked)
    {
        if (playerController != null)
        {
            playerController.IsLookLocked = locked;
        }
    }

    public void ResetForSceneLoad()
    {
        heldObject = null;
        pendingGrabObject = null;
        ClearOutline();
        SetLookLock(false);
        UpdateTarget(null, Vector3.zero, false);
    }

    private void OnDisable()
    {
        if (heldObject != null && IsControlledLocally)
        {
            heldObject.RequestDrop(playSound: false);
            heldObject = null;
        }

        pendingGrabObject = null;
        ClearOutline();
        SetLookLock(false);
        UpdateTarget(null, Vector3.zero, false);
    }

    public bool TryGetHeldGrabWorldPoint(out Vector3 grabWorldPoint)
    {
        if (heldObject != null && heldObject.IsHeld)
        {
            grabWorldPoint = heldObject.GetCurrentGrabWorldPoint();
            return true;
        }

        if (IsSpawned && GrabbableObject.TryGetHeldByClient(OwnerClientId, out GrabbableObject networkedHeld))
        {
            grabWorldPoint = networkedHeld.GetCurrentGrabWorldPoint();
            return true;
        }

        grabWorldPoint = Vector3.zero;
        return false;
    }
}