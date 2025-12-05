using UnityEngine;
using System;
using System.Collections.Generic;
using Noraxon.UnityPlugin.Networking;

namespace Noraxon.UnityPlugin.Mocap
{
    /// <summary>
    /// Defines per-bone offsets for position and rotation, allowing fine-tuning of animation results.
    /// </summary>
    [Serializable]
    public class BoneOffset
    {
        public HumanBodyBones bone;
        public Vector3 positionOffset;
        public Vector3 rotationOffset;
    }

    /// <summary>
    /// Applies incoming mocap data to a humanoid Animator by updating bone rotations and root position in real time.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MocapAnimator : MonoBehaviour
    {
        [Header("Animator Reference")]
        [Tooltip("Humanoid Animator to drive bone motion.")]
        [SerializeField] private Animator animator;

        [Header("Root Position Axis Remapping & Scaling")]
        [Tooltip("Multiplier applied per axis for incoming root position data.")]
        [SerializeField] private Vector3 rootPositionAxisRemap = new Vector3(1, 1, 1);

        [Tooltip("Overall multiplier for root position movement.")]
        [SerializeField] private float rootPositionMultiplier = 1f;

        [Header("Enable Root Position")]
        [Tooltip("Enable processing of root (hips) position data from mocap stream.")]
        [SerializeField] private bool enableRootPosition = false;

        [Header("Bone Offsets")]
        [Tooltip("Optional positional and rotational offsets applied to each bone.")]
        [SerializeField] private List<BoneOffset> boneOffsets = new List<BoneOffset>();

        private Vector3 rootOffset;
        private bool rootCalibrated = false;

        private Dictionary<int, HumanBodyBones> segmentToBoneMap;
        private Dictionary<int, Transform> boneTransforms;
        private Dictionary<HumanBodyBones, BoneOffset> offsetLookup;

        [Header("Axis Swap Options")]
        [Tooltip("Swap X and Y axes.")]
        [SerializeField] private bool swapXY = false;

        [Tooltip("Swap X and Z axes.")]
        [SerializeField] private bool swapXZ = false;

        [Tooltip("Swap Y and Z axes.")]
        [SerializeField] private bool swapYZ = false;

        /// <summary>
        /// Ensures animator is assigned and humanoid, and initializes bone mappings.
        /// </summary>
        private void Awake()
        {
            if (animator == null)
                animator = GetComponent<Animator>();

            if (animator == null || !animator.isHuman)
            {
                Debug.LogError("[Noraxon SDK] MocapAnimator requires a humanoid Animator.");
                enabled = false;
                return;
            }

            InitializeMappings();
            animator.enabled = false; // Disable Unity's Animator control (handled manually via mocap)
        }

        /// <summary>
        /// Subscribes to the NetworkManager's OnDataReceived event.
        /// </summary>
        private void OnEnable()
        {
            if (NetworkManager.Instance != null)
            {
                NetworkManager.Instance.OnDataReceived += ApplySegmentRotations;
            }
        }

        /// <summary>
        /// Unsubscribes from the NetworkManager's OnDataReceived event.
        /// </summary>
        private void OnDisable()
        {
            if (NetworkManager.Instance != null)
            {
                NetworkManager.Instance.OnDataReceived -= ApplySegmentRotations;
            }
        }

        /// <summary>
        /// Initializes mappings from incoming segment indices to HumanBodyBones and their transforms.
        /// </summary>
        private void InitializeMappings()
        {
            segmentToBoneMap = new Dictionary<int, HumanBodyBones>
            {
                { 0,  HumanBodyBones.Hips },
                { 1,  HumanBodyBones.Head },
                { 2,  HumanBodyBones.Chest },
                { 3,  HumanBodyBones.Spine },
                { 4,  HumanBodyBones.LeftUpperLeg },
                { 5,  HumanBodyBones.RightUpperLeg },
                { 6,  HumanBodyBones.LeftLowerLeg },
                { 7,  HumanBodyBones.RightLowerLeg },
                { 8,  HumanBodyBones.LeftFoot },
                { 9,  HumanBodyBones.RightFoot },
                {10, HumanBodyBones.LeftToes },
                {11, HumanBodyBones.RightToes },
                {12, HumanBodyBones.LeftUpperArm },
                {13, HumanBodyBones.RightUpperArm },
                {14, HumanBodyBones.LeftLowerArm },
                {15, HumanBodyBones.RightLowerArm },
                {16, HumanBodyBones.LeftHand },
                {17, HumanBodyBones.RightHand }
            };

            boneTransforms = new Dictionary<int, Transform>();
            foreach (var kvp in segmentToBoneMap)
            {
                var transform = animator.GetBoneTransform(kvp.Value);
                if (transform != null)
                {
                    boneTransforms[kvp.Key] = transform;
                }
            }

            BuildOffsetLookup();
        }

        /// <summary>
        /// Builds a lookup table for per-bone offsets.
        /// </summary>
        private void BuildOffsetLookup()
        {
            offsetLookup = new Dictionary<HumanBodyBones, BoneOffset>();
            foreach (var offset in boneOffsets)
            {
                if (!offsetLookup.ContainsKey(offset.bone))
                {
                    offsetLookup.Add(offset.bone, offset);
                }
            }
        }

        /// <summary>
        /// Applies segment rotations and optional root position to the Animator's bones.
        /// </summary>
        private void ApplySegmentRotations(Vector3[] positions, Quaternion[] rotations, Vector3 rootPosition, int frameCount)
        {
            if (rotations == null || rotations.Length < 18)
            {
                Debug.LogWarning("[Noraxon SDK] Insufficient rotation data received.");
                return;
            }

            BuildOffsetLookup();

            Transform hipsTransform = animator.GetBoneTransform(HumanBodyBones.Hips);

            if (enableRootPosition && hipsTransform != null)
            {
                Vector3 adjustedRoot = rootPosition;

                // Axis remapping
                if (swapXY) (adjustedRoot.x, adjustedRoot.y) = (adjustedRoot.y, adjustedRoot.x);
                if (swapXZ) (adjustedRoot.x, adjustedRoot.z) = (adjustedRoot.z, adjustedRoot.x);
                if (swapYZ) (adjustedRoot.y, adjustedRoot.z) = (adjustedRoot.z, adjustedRoot.y);

                Vector3 scaledRoot = Vector3.Scale(adjustedRoot, rootPositionAxisRemap) * rootPositionMultiplier;

                // Adjust for posture (optional compensation)
                if (boneTransforms.TryGetValue(4, out var leftLeg) &&
                    boneTransforms.TryGetValue(5, out var rightLeg))
                {
                    float hipAngle = Vector3.SignedAngle(Vector3.up, hipsTransform.up, hipsTransform.right);
                    float leftAngle = Vector3.SignedAngle(Vector3.up, leftLeg.up, leftLeg.right);
                    float rightAngle = Vector3.SignedAngle(Vector3.up, rightLeg.up, rightLeg.right);
                    float avgForward = (hipAngle + leftAngle + rightAngle) / 3f;
                    float yCompensation = Mathf.Sin(avgForward * Mathf.Deg2Rad) * 0.5f;

                    scaledRoot.y += yCompensation;
                }

                // Calibrate root offset
                if (!rootCalibrated)
                {
                    rootOffset = hipsTransform.localPosition - scaledRoot;
                    rootCalibrated = true;
                }

                hipsTransform.localPosition = rootOffset + scaledRoot;
            }

            // Apply rotations with optional offsets
            foreach (var kvp in segmentToBoneMap)
            {
                int segmentIndex = kvp.Key;
                if (!boneTransforms.TryGetValue(segmentIndex, out Transform boneTransform)) continue;
                if (segmentIndex < 0 || segmentIndex >= rotations.Length)
                {
                    Debug.LogWarning($"[Noraxon SDK] Skipping segment {segmentIndex} — no rotation data.");
                    continue;
                }

                Quaternion rotation = rotations[segmentIndex];

                if (offsetLookup.TryGetValue(kvp.Value, out var offset))
                {
                    rotation *= Quaternion.Euler(offset.rotationOffset);
                    boneTransform.localPosition += offset.positionOffset;
                }

                boneTransform.rotation = rotation;
            }
        }

        /// <summary>
        /// Resets the calibration used for root position offset.
        /// </summary>
        [ContextMenu("Reset Model Calibration")]
        public void ResetCalibration()
        {
            rootCalibrated = false;
        }

        /// <summary>
        /// Gets the list of configured bone offsets.
        /// </summary>
        public IReadOnlyList<BoneOffset> Offsets => boneOffsets;
    }
}