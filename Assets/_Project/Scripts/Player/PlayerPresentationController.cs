using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

public enum PlayerPresentationMode
{
    AutoByOwnership,
    ForceFirstPerson,
    ForceThirdPerson
}

public class PlayerPresentationController : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private const string EmissionKeyword = "_EMISSION";

    [Header("Mode")]
    [SerializeField] private PlayerPresentationMode presentationMode = PlayerPresentationMode.AutoByOwnership;

    [Header("First Person")]
    [SerializeField] private GameObject fpsViewmodelRoot;
    [SerializeField] private Camera weaponCamera;
    [SerializeField] private MonoBehaviour cameraHeadFollowToDisableInFps;
    [SerializeField] private MonoBehaviour legacyArmOnlyViewToDisable;

    [Header("World Renderers")]
    [SerializeField] private Renderer[] worldBodyRenderers;
    [SerializeField] private Renderer[] worldWeaponRenderers;
    [SerializeField] private bool keepLocalBodyShadow = true;
    [SerializeField] private bool keepLocalWorldWeaponShadow = true;

    [Header("World Weapon Core")]
    [SerializeField] private PropertyGun sourcePropertyGun;
    [SerializeField] private Renderer worldWeaponCoreRenderer;
    [SerializeField] private Color emptyWorldCoreColor = new Color(0.2f, 0.2f, 0.25f, 1f);
    [SerializeField] private float worldCoreEmissionStrength = 2.2f;

    private NetworkObject parentNetworkObject;
    private Material runtimeCoreMaterial;
    private bool isApplied;
    private bool appliedUseFirstPerson;

    private void Awake()
    {
        parentNetworkObject = GetComponentInParent<NetworkObject>();
    }

    private void Start()
    {
        Refresh();
    }

    private void Update()
    {
        bool useFirstPerson = ResolveUseFirstPerson();
        if (!isApplied || useFirstPerson != appliedUseFirstPerson)
        {
            Apply(useFirstPerson);
        }
    }

    private void OnEnable()
    {
        if (sourcePropertyGun == null)
        {
            return;
        }

        sourcePropertyGun.OnStoredPropertyChanged += HandleStoredPropertyChanged;
        HandleStoredPropertyChanged(sourcePropertyGun.StoredProperty);
    }

    private void OnDisable()
    {
        if (sourcePropertyGun != null)
        {
            sourcePropertyGun.OnStoredPropertyChanged -= HandleStoredPropertyChanged;
        }
    }

    private void OnDestroy()
    {
        if (runtimeCoreMaterial != null)
        {
            Destroy(runtimeCoreMaterial);
        }
    }

    public void Refresh()
    {
        Apply(ResolveUseFirstPerson());
    }

    private bool ResolveUseFirstPerson()
    {
        switch (presentationMode)
        {
            case PlayerPresentationMode.ForceFirstPerson:
                return true;
            case PlayerPresentationMode.ForceThirdPerson:
                return false;
            default:
                return parentNetworkObject == null || !parentNetworkObject.IsSpawned || parentNetworkObject.IsOwner;
        }
    }

    private void Apply(bool useFirstPerson)
    {
        isApplied = true;
        appliedUseFirstPerson = useFirstPerson;

        if (fpsViewmodelRoot != null)
        {
            fpsViewmodelRoot.SetActive(useFirstPerson);
        }

        if (weaponCamera != null)
        {
            weaponCamera.enabled = useFirstPerson;
        }

        if (useFirstPerson)
        {
            SetBehaviourDisabled(cameraHeadFollowToDisableInFps);
            SetBehaviourDisabled(legacyArmOnlyViewToDisable);
            ApplyRenderers(worldBodyRenderers, keepLocalBodyShadow, ShadowCastingMode.ShadowsOnly);
            ApplyRenderers(worldWeaponRenderers, keepLocalWorldWeaponShadow, ShadowCastingMode.ShadowsOnly);
        }
        else
        {
            ApplyRenderers(worldBodyRenderers, true, ShadowCastingMode.On);
            ApplyRenderers(worldWeaponRenderers, true, ShadowCastingMode.On);
        }
    }

    private void SetBehaviourDisabled(MonoBehaviour behaviour)
    {
        if (behaviour != null)
        {
            behaviour.enabled = false;
        }
    }

    private void ApplyRenderers(Renderer[] renderers, bool isEnabled, ShadowCastingMode shadowMode)
    {
        if (renderers == null)
        {
            return;
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer targetRenderer = renderers[i];
            if (targetRenderer == null)
            {
                continue;
            }

            targetRenderer.enabled = isEnabled;
            if (isEnabled)
            {
                targetRenderer.shadowCastingMode = shadowMode;
            }
        }
    }

    private void HandleStoredPropertyChanged(PropertyDefinition property)
    {
        if (worldWeaponCoreRenderer == null)
        {
            return;
        }

        if (runtimeCoreMaterial == null)
        {
            runtimeCoreMaterial = worldWeaponCoreRenderer.material;
        }

        bool hasProperty = property != null && property.propertyType != ObjectPropertyType.None;
        Color coreColor = hasProperty ? property.propertyColor : emptyWorldCoreColor;
        Color emissionColor = hasProperty ? property.propertyColor * worldCoreEmissionStrength : Color.black;

        if (runtimeCoreMaterial.HasProperty(BaseColorId))
        {
            runtimeCoreMaterial.SetColor(BaseColorId, coreColor);
        }

        if (runtimeCoreMaterial.HasProperty(ColorId))
        {
            runtimeCoreMaterial.SetColor(ColorId, coreColor);
        }

        if (hasProperty)
        {
            runtimeCoreMaterial.EnableKeyword(EmissionKeyword);
        }
        else
        {
            runtimeCoreMaterial.DisableKeyword(EmissionKeyword);
        }

        if (runtimeCoreMaterial.HasProperty(EmissionColorId))
        {
            runtimeCoreMaterial.SetColor(EmissionColorId, emissionColor);
        }
    }
}
