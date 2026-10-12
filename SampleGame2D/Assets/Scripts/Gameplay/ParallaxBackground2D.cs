using UnityEngine;

namespace SampleGame2D.Gameplay
{
    /// <summary>
    /// Smooth parallax scrolling effect for 2D backgrounds.
    /// Moves the background relative to the camera to create a convincing sense of depth.
    /// </summary>
    public class ParallaxBackground2D : MonoBehaviour
    {
        [Header("Camera & Tracking")]
        [SerializeField] private Camera targetCamera;
        
        [Header("Parallax Settings")]
        [Tooltip("0 = locked to world, 1 = locked to camera. 0.85 means it moves at 85% of camera speed, appearing distant.")]
        [Range(0f, 1f)]
        [SerializeField] private float parallaxFactorX = 0.85f;
        [Range(0f, 1f)]
        [SerializeField] private float parallaxFactorY = 0.3f;

        private Vector3 _lastCameraPosition;
        private Vector3 _startPosition;

        private void Start()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (targetCamera != null)
            {
                _lastCameraPosition = targetCamera.transform.position;
            }
            
            _startPosition = transform.position;
        }

        private void LateUpdate()
        {
            if (targetCamera == null) return;

            Vector3 cameraDelta = targetCamera.transform.position - _lastCameraPosition;
            
            // Move background in the direction of camera movement scaled by parallax factor
            transform.position += new Vector3(cameraDelta.x * parallaxFactorX, cameraDelta.y * parallaxFactorY, 0);

            _lastCameraPosition = targetCamera.transform.position;
        }

        /// <summary>
        /// Resets the background position to its starting alignment.
        /// </summary>
        public void ResetPosition(Vector3 newStartPos)
        {
            _startPosition = newStartPos;
            transform.position = newStartPos;
            if (targetCamera != null)
            {
                _lastCameraPosition = targetCamera.transform.position;
            }
        }
    }
}
