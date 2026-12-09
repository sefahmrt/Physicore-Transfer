using UnityEngine;

public class MainMenuCameraOrbit : MonoBehaviour
{
    [SerializeField] private Vector3 lookTarget = new Vector3(0f, 1.1f, 0f);
    [SerializeField] private float radius = 9.5f;
    [SerializeField] private float height = 4.2f;
    [SerializeField] private float orbitSpeed = 10f;

    private float currentAngle = 25f;

    private void LateUpdate()
    {
        currentAngle += orbitSpeed * Time.deltaTime;
        float rad = currentAngle * Mathf.Deg2Rad;

        Vector3 offset = new Vector3(Mathf.Sin(rad) * radius, height, -Mathf.Cos(rad) * radius);
        transform.position = lookTarget + offset;
        transform.LookAt(lookTarget);
    }
}
