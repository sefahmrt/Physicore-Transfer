using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class RespawnableObject : MonoBehaviour
{
    private Rigidbody rb;
    private GrabbableObject grabbable;
    private PropertyReceiver propertyReceiver;
    private PropertyDefinition initialProperty;
    private Vector3 initialPosition;
    private Quaternion initialRotation;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        grabbable = GetComponent<GrabbableObject>();
        propertyReceiver = GetComponent<PropertyReceiver>();
        if (propertyReceiver != null)
        {
            initialProperty = propertyReceiver.CurrentProperty;
        }
        initialPosition = transform.position;
        initialRotation = transform.rotation;
    }

    public void Respawn()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && !NetworkManager.Singleton.IsServer)
        {
            return;
        }

        if (grabbable != null && grabbable.IsHeld)
        {
            grabbable.Drop(playSound: false);
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = initialPosition;
            rb.rotation = initialRotation;
        }

        transform.SetPositionAndRotation(initialPosition, initialRotation);

        if (propertyReceiver != null && propertyReceiver.gameObject.activeInHierarchy && propertyReceiver.CurrentProperty != initialProperty)
        {
            propertyReceiver.ApplyProperty(initialProperty);
        }
    }
}
