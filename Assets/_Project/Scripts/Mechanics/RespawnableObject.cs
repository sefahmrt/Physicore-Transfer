using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class RespawnableObject : MonoBehaviour
{
    private Rigidbody rb;
    private GrabbableObject grabbable;
    private Vector3 initialPosition;
    private Quaternion initialRotation;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        grabbable = GetComponent<GrabbableObject>();
        initialPosition = transform.position;
        initialRotation = transform.rotation;
    }

    public void Respawn()
    {
        if (grabbable != null && grabbable.IsHeld)
        {
            grabbable.Drop();
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = initialPosition;
            rb.rotation = initialRotation;
        }

        transform.SetPositionAndRotation(initialPosition, initialRotation);
    }
}
