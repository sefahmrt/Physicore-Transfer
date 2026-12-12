using UnityEngine;

public class GoalBeaconAnimator : MonoBehaviour
{
    [SerializeField] private float rotateSpeed = 55f;
    [SerializeField] private float bobAmplitude = 0.16f;
    [SerializeField] private float bobFrequency = 2.2f;

    private Vector3 startLocalPosition;
    private AudioSource beaconAudioSource;
    private float beaconBaseVolume = 1f;

    private void Awake()
    {
        startLocalPosition = transform.localPosition;
    }

    private void Start()
    {
        if (AudioManager.TryGetClip(SfxId.GoalBeaconLoop, out AudioClip clip, out float baseVol))
        {
            beaconBaseVolume = baseVol;
            beaconAudioSource = gameObject.AddComponent<AudioSource>();
            beaconAudioSource.clip = clip;
            beaconAudioSource.loop = true;
            beaconAudioSource.playOnAwake = false;
            beaconAudioSource.spatialBlend = 1f;
            beaconAudioSource.minDistance = 2.5f;
            beaconAudioSource.maxDistance = 22f;
            beaconAudioSource.volume = beaconBaseVolume * SettingsManager.SfxVolume;
            beaconAudioSource.Play();
        }
    }

    private void OnEnable()
    {
        SettingsManager.OnAudioSettingsChanged += HandleAudioSettingsChanged;
        HandleAudioSettingsChanged();
    }

    private void OnDisable()
    {
        SettingsManager.OnAudioSettingsChanged -= HandleAudioSettingsChanged;
    }

    private void HandleAudioSettingsChanged()
    {
        if (beaconAudioSource != null)
        {
            beaconAudioSource.volume = beaconBaseVolume * SettingsManager.SfxVolume;
        }
    }

    private void Update()
    {
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        float offsetY = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        transform.localPosition = startLocalPosition + Vector3.up * offsetY;
    }
}
