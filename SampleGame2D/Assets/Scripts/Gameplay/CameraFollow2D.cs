using UnityEngine;

namespace SampleGame2D.Gameplay
{
    /// <summary>
    /// Smooth 2D camera follower with boundary clamping.
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("Target Settings")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0, 1.5f, -10f);
        [SerializeField] private float smoothTime = 0.2f;

        [Header("Level Bounds (Optional)")]
        [SerializeField] private bool useBounds = true;
        [SerializeField] private Vector2 minBounds = new Vector2(-10f, -2f);
        [SerializeField] private Vector2 maxBounds = new Vector2(35f, 10f);

        private Vector3 _currentVelocity;

        private void Start()
        {
            if (target == null && PlayerController2D.Instance != null)
            {
                target = PlayerController2D.Instance.transform;
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                if (PlayerController2D.Instance != null) target = PlayerController2D.Instance.transform;
                return;
            }

            Vector3 targetPosition = target.position + offset;

            if (useBounds)
            {
                targetPosition.x = Mathf.Clamp(targetPosition.x, minBounds.x, maxBounds.x);
                targetPosition.y = Mathf.Clamp(targetPosition.y, minBounds.y, maxBounds.y);
            }

            transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref _currentVelocity, smoothTime);
        }
    }
}
