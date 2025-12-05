using UnityEngine;

namespace Noraxon.UnityPlugin.Camera
{
    /// <summary>
    /// A smooth third-person camera that orbits around a target using mouse input.
    /// Supports scroll wheel zoom, mouse rotation, and follow smoothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Transform to follow.")]
        [SerializeField] private Transform target;

        [Header("Offsets & Distance")]
        [Tooltip("Initial offset from the target.")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 5f, -10f);

        [Tooltip("Minimum zoom distance.")]
        [SerializeField] private float minDistance = 2f;

        [Tooltip("Maximum zoom distance.")]
        [SerializeField] private float maxDistance = 20f;

        [Tooltip("Zoom scroll sensitivity.")]
        [SerializeField] private float scrollSpeed = 2f;

        [Header("Rotation")]
        [Tooltip("Mouse rotation speed.")]
        [SerializeField] private float rotationSpeed = 5f;

        [Tooltip("Minimum vertical angle (pitch) in degrees.")]
        [SerializeField] private float minPitch = -20f;

        [Tooltip("Maximum vertical angle (pitch) in degrees.")]
        [SerializeField] private float maxPitch = 80f;

        [Header("Smoothing")]
        [Tooltip("Speed at which the camera smooths to the new position.")]
        [SerializeField] private float followSpeed = 5f;

        [Tooltip("Minimum movement required to trigger position smoothing.")]
        [SerializeField] private float moveThreshold = 0.1f;

        private float yaw = 0f;
        private float pitch = 20f;
        private float currentDistance;
        private Vector3 smoothedPosition;

        /// <summary>
        /// Initializes internal distance and smoothing position.
        /// </summary>
        private void Start()
        {
            currentDistance = -offset.z;
            smoothedPosition = transform.position;
        }

        /// <summary>
        /// Called after all Update functions. Handles camera movement and rotation.
        /// </summary>
        private void LateUpdate()
        {
            if (target == null)
                return;

            HandleScrollInput();
            HandleMouseRotation();

            // Calculate orbit position
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredPosition = target.position + rotation * offset;

            // Smooth movement
            if (Vector3.Distance(smoothedPosition, desiredPosition) > moveThreshold)
            {
                smoothedPosition = Vector3.Lerp(smoothedPosition, desiredPosition, followSpeed * Time.deltaTime);
            }

            transform.position = smoothedPosition;
            transform.LookAt(target.position);
        }

        /// <summary>
        /// Handles scroll input for zooming the camera in and out.
        /// </summary>
        private void HandleScrollInput()
        {
            float scrollInput = Input.GetAxis("Mouse ScrollWheel");

            if (Mathf.Abs(scrollInput) > 0.01f)
            {
                currentDistance -= scrollInput * scrollSpeed;
                currentDistance = Mathf.Clamp(currentDistance, minDistance, maxDistance);
                offset.z = -currentDistance;
            }
        }

        /// <summary>
        /// Handles mouse input for rotating the camera around the target.
        /// </summary>
        private void HandleMouseRotation()
        {
            if (Input.GetMouseButton(1)) // Right mouse button
            {
                yaw += Input.GetAxis("Mouse X") * rotationSpeed;
                pitch -= Input.GetAxis("Mouse Y") * rotationSpeed;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }
        }

        /// <summary>
        /// Sets a new follow target at runtime.
        /// </summary>
        /// <param name="newTarget">Transform to follow.</param>
        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        /// <summary>
        /// Gets the current follow target.
        /// </summary>
        /// <returns>The current follow target Transform.</returns>
        public Transform GetTarget() => target;
    }
}