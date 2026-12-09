using UnityEngine;

public class GoalBeaconAnimator : MonoBehaviour
{
    [SerializeField] private float rotateSpeed = 55f;
    [SerializeField] private float bobAmplitude = 0.16f;
    [SerializeField] private float bobFrequency = 2.2f;

    private Vector3 startLocalPosition;

    private void Awake()
    {
        startLocalPosition = transform.localPosition;
    }

    private void Update()
    {
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        float offsetY = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        transform.localPosition = startLocalPosition + Vector3.up * offsetY;
    }
}
