using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class TutorialPanelController : MonoBehaviour
{
    public enum TutorialTriggerType
    {
        MoveWithWASD,
        JumpWithSpace,
        AbsorbAnyProperty,
        ReleaseAnyProperty,
        SwapAnyProperty,
        GrabOrThrowObject,
        BreakAnyObject,
        ActivatePressurePlate,
        ManualTrigger
    }

    [Serializable]
    public struct TutorialStepData
    {
        [Tooltip("Adimin baslik metni (Turkce).")]
        public string titleTr;
        [Tooltip("Adimin baslik metni (Ingilizce).")]
        public string titleEn;
        [Tooltip("Oyuncuya yapmasi gerekeni anlatan aciklama (Turkce).")]
        [TextArea(2, 4)] public string instructionTr;
        [Tooltip("Oyuncuya yapmasi gerekeni anlatan aciklama (Ingilizce).")]
        [TextArea(2, 4)] public string instructionEn;
        [Tooltip("Bu adimin otomatik tamamlanmasi icin oyuncunun yapmasi gereken eylem.")]
        public TutorialTriggerType triggerType;
        [Tooltip("ActivatePressurePlate secildiginde izlenecek hedef PressurePlate.")]
        public PressurePlate targetPressurePlate;
        [Tooltip("ManualTrigger secildiginde izlenecek hedef TutorialZoneTrigger.")]
        public TutorialZoneTrigger targetManualTrigger;
    }

    [Header("UI References")]
    [Tooltip("Tutorial panelinin ana kok objesi (tum adimlar bitince gizlenebilir).")]
    [SerializeField] private GameObject panelRoot;
    [Tooltip("Panelin ustundeki adim sayaci metni (ornek: ADIM 1 / 3).")]
    [SerializeField] private TextMeshProUGUI stepCounterText;
    [Tooltip("Mevcut tutorial adiminin baslik metni.")]
    [SerializeField] private TextMeshProUGUI stepTitleText;
    [Tooltip("Mevcut tutorial adiminin detayli aciklama metni.")]
    [SerializeField] private TextMeshProUGUI stepInstructionText;

    [Header("Transition & Flow")]
    [Tooltip("Ara adimlar tamamlandiginda bir sonrakine gecmeden once beklenecek gecikme (saniye).")]
    [SerializeField] private float nextStepDelay = 0.45f;
    [Tooltip("Son adim tamamlandiginda panel kapanmadan once beklenecek gecikme (saniye).")]
    [SerializeField] private float finishDelay = 1.2f;
    [Tooltip("Isaretliyse son adim da tamamlandiginda tutorial paneli otomatik kapanir.")]
    [SerializeField] private bool hidePanelWhenFinished = true;
    [Tooltip("Bu sahnede gosterilecek tutorial adimlari. Tetikleyiciler: MoveWithWASD (WASD), JumpWithSpace (yerden ayrilma), GrabOrThrowObject (tutma/firlatma), BreakAnyObject (nesne kirilma), ActivatePressurePlate (plaka), ManualTrigger (bolge), Absorb/Release (ozellik cek/aktar).")]
    [SerializeField] private List<TutorialStepData> steps = new List<TutorialStepData>();

    private PropertyGun propertyGun;
    private FirstPersonController firstPersonController;
    private PropertyDefinition lastKnownStoredProperty;
    private int currentStepIndex;
    private bool isTransitioningStep;
    private bool isCompleted;

    private static bool restoreCheckpointOnNextLoad;
    private static bool hasSavedCheckpointState;
    private static string savedSceneName;
    private static int savedStepIndex;
    private static bool savedIsCompleted;

    public int CurrentStepIndex => currentStepIndex;

    public static void SaveCheckpointState()
    {
        TutorialPanelController instance = FindAnyObjectByType<TutorialPanelController>();
        if (instance == null)
        {
            return;
        }

        hasSavedCheckpointState = true;
        savedSceneName = SceneManager.GetActiveScene().name;
        savedStepIndex = instance.currentStepIndex;
        savedIsCompleted = instance.isCompleted;
    }

    public static void RestoreCheckpointOnNextLoad()
    {
        restoreCheckpointOnNextLoad = true;
    }

    private static TutorialPanelController activeInstance;

    public static void BindLocalPlayer(FirstPersonController controller, PropertyGun gun)
    {
        if (activeInstance == null)
        {
            return;
        }

        activeInstance.RebindLocalPlayer(controller, gun);
    }

    private void RebindLocalPlayer(FirstPersonController controller, PropertyGun gun)
    {
        if (propertyGun != null)
        {
            propertyGun.OnStoredPropertyChanged -= HandleStoredPropertyChanged;
        }

        firstPersonController = controller;
        propertyGun = gun;

        if (propertyGun != null)
        {
            lastKnownStoredProperty = propertyGun.StoredProperty;
            if (isActiveAndEnabled)
            {
                propertyGun.OnStoredPropertyChanged += HandleStoredPropertyChanged;
            }
        }
    }

    private void Awake()
    {
        activeInstance = this;
        propertyGun = FindAnyObjectByType<PropertyGun>();
        firstPersonController = FindAnyObjectByType<FirstPersonController>();
    }

    private void OnDestroy()
    {
        if (activeInstance == this)
        {
            activeInstance = null;
        }
    }

    private void OnEnable()
    {
        if (propertyGun != null)
        {
            lastKnownStoredProperty = propertyGun.StoredProperty;
            propertyGun.OnStoredPropertyChanged += HandleStoredPropertyChanged;
        }

        PropertyReceiver.OnAnyShattered += HandleAnyShattered;
        GrabbableObject.OnAnyGrabbed += HandleAnyGrabOrThrow;
        GrabbableObject.OnAnyThrown += HandleAnyGrabOrThrow;
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        if (propertyGun != null)
        {
            propertyGun.OnStoredPropertyChanged -= HandleStoredPropertyChanged;
        }

        PropertyReceiver.OnAnyShattered -= HandleAnyShattered;
        GrabbableObject.OnAnyGrabbed -= HandleAnyGrabOrThrow;
        GrabbableObject.OnAnyThrown -= HandleAnyGrabOrThrow;
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void Start()
    {
        if (steps == null || steps.Count == 0)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
            return;
        }

        string activeScene = SceneManager.GetActiveScene().name;
        if (restoreCheckpointOnNextLoad && hasSavedCheckpointState && savedSceneName == activeScene)
        {
            currentStepIndex = Mathf.Clamp(savedStepIndex, 0, steps.Count);
            isCompleted = savedIsCompleted || currentStepIndex >= steps.Count;
        }
        else
        {
            currentStepIndex = 0;
            isCompleted = false;
            hasSavedCheckpointState = false;
            savedSceneName = null;
        }

        restoreCheckpointOnNextLoad = false;

        if (panelRoot != null)
        {
            panelRoot.SetActive(!(isCompleted && hidePanelWhenFinished));
        }

        RefreshUI();
    }

    private void Update()
    {
        if (isCompleted || isTransitioningStep || steps == null || currentStepIndex >= steps.Count)
        {
            return;
        }

        TutorialTriggerType currentTrigger = steps[currentStepIndex].triggerType;
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        switch (currentTrigger)
        {
            case TutorialTriggerType.MoveWithWASD:
                if (keyboard != null && (keyboard.wKey.isPressed || keyboard.aKey.isPressed || keyboard.sKey.isPressed || keyboard.dKey.isPressed))
                {
                    CompleteCurrentStep();
                }
                break;

            case TutorialTriggerType.JumpWithSpace:
                if (firstPersonController != null && !firstPersonController.IsGrounded)
                {
                    CompleteCurrentStep();
                }
                break;

            case TutorialTriggerType.ActivatePressurePlate:
                PressurePlate targetPlate = steps[currentStepIndex].targetPressurePlate;
                if (targetPlate != null && targetPlate.IsPressed)
                {
                    CompleteCurrentStep();
                }
                break;
        }
    }

    private void HandleAnyShattered()
    {
        CompleteTrigger(TutorialTriggerType.BreakAnyObject);
    }

    private void HandleAnyGrabOrThrow()
    {
        CompleteTrigger(TutorialTriggerType.GrabOrThrowObject);
    }

    private void HandleStoredPropertyChanged(PropertyDefinition newProp)
    {
        PropertyDefinition previous = lastKnownStoredProperty;
        lastKnownStoredProperty = newProp;

        if (isCompleted || isTransitioningStep || steps == null || currentStepIndex >= steps.Count)
        {
            return;
        }

        TutorialTriggerType currentTrigger = steps[currentStepIndex].triggerType;

        if (currentTrigger == TutorialTriggerType.AbsorbAnyProperty && previous == null && newProp != null)
        {
            CompleteCurrentStep();
        }
        else if (currentTrigger == TutorialTriggerType.ReleaseAnyProperty && previous != null && newProp == null)
        {
            CompleteCurrentStep();
        }
        else if (currentTrigger == TutorialTriggerType.SwapAnyProperty && previous != null && newProp != null && previous != newProp)
        {
            CompleteCurrentStep();
        }
    }

    private void HandleLanguageChanged(Language _)
    {
        RefreshUI();
    }

    public void CompleteCurrentStep()
    {
        if (isCompleted || isTransitioningStep)
        {
            return;
        }

        StartCoroutine(AdvanceStepRoutine());
    }

    public void CompleteTrigger(TutorialTriggerType triggerToComplete)
    {
        if (isCompleted || isTransitioningStep || steps == null || currentStepIndex >= steps.Count)
        {
            return;
        }

        if (steps[currentStepIndex].triggerType == triggerToComplete)
        {
            CompleteCurrentStep();
        }
    }

    public bool TryCompleteManualStep(TutorialZoneTrigger trigger)
    {
        if (isCompleted || isTransitioningStep || steps == null || currentStepIndex >= steps.Count)
        {
            return false;
        }

        if (steps[currentStepIndex].triggerType != TutorialTriggerType.ManualTrigger)
        {
            return false;
        }

        TutorialZoneTrigger expected = steps[currentStepIndex].targetManualTrigger;
        if (expected != null && expected != trigger)
        {
            return false;
        }

        CompleteCurrentStep();
        return true;
    }

    public bool TryCompleteManualStep(int requiredStepIndex)
    {
        if (isCompleted || isTransitioningStep || steps == null || currentStepIndex >= steps.Count)
        {
            return false;
        }

        if (requiredStepIndex >= 0 && currentStepIndex != requiredStepIndex)
        {
            return false;
        }

        if (steps[currentStepIndex].triggerType != TutorialTriggerType.ManualTrigger)
        {
            return false;
        }

        CompleteCurrentStep();
        return true;
    }

    private IEnumerator AdvanceStepRoutine()
    {
        isTransitioningStep = true;
        bool isLastStep = currentStepIndex + 1 >= steps.Count;

        if (stepTitleText != null)
        {
            bool isTr = LocalizationManager.CurrentLanguage == Language.Turkish;
            stepTitleText.text = isTr ? "TAMAMLANDI!" : "COMPLETED!";
        }

        float delay = isLastStep ? finishDelay : nextStepDelay;
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        currentStepIndex++;
        isTransitioningStep = false;

        if (currentStepIndex >= steps.Count)
        {
            isCompleted = true;
            if (hidePanelWhenFinished && panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
            yield break;
        }

        RefreshUI();
        AudioManager.Play(SfxId.TutorialPopup);
    }

    public void RefreshUI()
    {
        if (steps == null || currentStepIndex >= steps.Count)
        {
            return;
        }

        TutorialStepData step = steps[currentStepIndex];
        bool isTr = LocalizationManager.CurrentLanguage == Language.Turkish;

        if (stepCounterText != null)
        {
            stepCounterText.text = isTr
                ? $"ADIM {currentStepIndex + 1} / {steps.Count}"
                : $"STEP {currentStepIndex + 1} / {steps.Count}";
        }

        if (stepTitleText != null)
        {
            stepTitleText.text = isTr ? step.titleTr : step.titleEn;
        }

        if (stepInstructionText != null)
        {
            stepInstructionText.text = isTr ? step.instructionTr : step.instructionEn;
        }
    }
}