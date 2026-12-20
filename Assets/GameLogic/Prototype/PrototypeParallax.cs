using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class PrototypeParallax : MonoBehaviour
{
    [SerializeField] private Transform view;
    [SerializeField, Range(0f, 1f)] private float horizontalFactor = 0.6f;

    [SerializeField, Range(0f, 1f)] private float verticalFactor = 0.8f;

    private Vector3 origin;
    private Vector2 cameraOrigin;

    private void Start()
    {
        origin = transform.position;
        cameraOrigin = view != null ? (Vector2)view.position : Vector2.zero;
    }

    private void LateUpdate()
    {
        if (view != null)
        {
            Vector2 movement = (Vector2)view.position - cameraOrigin;
            transform.position = origin + new Vector3(movement.x * horizontalFactor, movement.y * verticalFactor);
        }
    }
}

