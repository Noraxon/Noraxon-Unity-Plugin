using UnityEngine;
using System;

namespace Noraxon.UnityPlugin.MocapData
{
    /// <summary>
    /// Parses incoming byte data into structured motion capture output including
    /// bone rotations and root position.
    /// </summary>
    public class MocapDataProcessor : IDataParser<(Vector3[] positions, Quaternion[] rotations, Vector3 rootPosition, int frameCount)>
    {
        /// <summary>
        /// Number of bone rotations expected in each packet.
        /// </summary>
        private const int RotationCount = 18;

        /// <summary>
        /// Number of position entries (typically root/sacrum position).
        /// </summary>
        private const int PositionCount = 1;

        /// <summary>
        /// Each Vector3 is encoded using 16 bytes (includes padding/extra float).
        /// </summary>
        private const int Vector3SizeInBytes = 16;

        /// <summary>
        /// Total minimum size of a valid UDP packet.
        /// </summary>
        private const int TotalExpectedBytes = (RotationCount + PositionCount) * Vector3SizeInBytes;

        /// <summary>
        /// Rotation correction to align Noraxon coordinate system with Unity.
        /// </summary>
        private static readonly Quaternion RotationAdjustment = Quaternion.Euler(-90f, 0f, 0f);

        /// <summary>
        /// Parses a mocap byte stream into rotation quaternions and a root position.
        /// </summary>
        /// <param name="data">Byte array containing encoded mocap frame data.</param>
        /// <returns>
        /// Tuple containing:
        /// - Empty positions array (currently unused),
        /// - Array of 18 bone rotation quaternions,
        /// - Transformed root position vector,
        /// - Frame count (currently 0).
        /// </returns>
        public (Vector3[] positions, Quaternion[] rotations, Vector3 rootPosition, int frameCount) Parse(byte[] data)
        {
            if (data == null || data.Length < TotalExpectedBytes)
            {
                Debug.LogError($"[MocapDataProcessor] Insufficient data. Expected at least {TotalExpectedBytes} bytes, received {data?.Length ?? 0}.");
                return (null, null, Vector3.zero, 0);
            }

            int offset = 0;

            // === ROTATION DATA ===

            // Step 1: Read rotation vectors
            Vector3[] rotationVectors = new Vector3[RotationCount];
            for (int i = 0; i < RotationCount; i++, offset += Vector3SizeInBytes)
            {
                float x = BitConverter.ToSingle(data, offset);
                float y = BitConverter.ToSingle(data, offset + 4);
                float z = BitConverter.ToSingle(data, offset + 8);
                rotationVectors[i] = new Vector3(x, y, z);
            }

            // Step 2: Convert vectors to quaternions
            Quaternion[] rotations = new Quaternion[RotationCount];
            for (int i = 0; i < RotationCount; i++)
            {
                rotations[i] = ConvertVectorToQuaternion(rotationVectors[i]);
            }

            // === ROOT POSITION DATA ===

            int sacrumStart = offset;

            float px = BitConverter.ToSingle(data, offset);
            float py = BitConverter.ToSingle(data, offset + 4);
            float pz = BitConverter.ToSingle(data, offset + 8);
            float pw = BitConverter.ToSingle(data, offset + 12); // Not currently used

            Vector3 rootPositionRaw = new Vector3(px, py, pz);

            // Adjust for Unity’s coordinate system and scale from cm to m
            Vector3 rootPosition = new Vector3(
                rootPositionRaw.x,
                -rootPositionRaw.y,
                -rootPositionRaw.z
            ) * 0.01f;

            // Debug output to verify root data
            Debug.Log($"[Mocap] Root bytes: {BitConverter.ToString(data, sacrumStart, 16)}");
            Debug.Log($"[Mocap] Root Vector3 (raw): {rootPositionRaw}");
            Debug.Log($"[Mocap] Root Vector3 (scaled): {rootPosition}");
            Debug.Log($"[Mocap] Root Quaternion (raw): {new Quaternion(px, py, pz, pw)}");
            Debug.Log($"[Mocap] Root Quaternion Euler: {new Quaternion(px, py, pz, pw).eulerAngles}");

            // Placeholder: Frame count is not yet decoded
            int frameCount = 0;

            return (Array.Empty<Vector3>(), rotations, rootPosition, frameCount);
        }

        /// <summary>
        /// Converts a Vector3 (assumed unit-length) to a Quaternion using inferred w component.
        /// Adjusts for Unity's coordinate conventions.
        /// </summary>
        /// <param name="vector">3D vector representing x, y, z of quaternion.</param>
        /// <returns>Normalized Quaternion aligned with Unity’s coordinate system.</returns>
        private static Quaternion ConvertVectorToQuaternion(Vector3 vector)
        {
            float magnitudeSquared = vector.sqrMagnitude;
            float w = Mathf.Sqrt(Mathf.Max(0f, 1f - magnitudeSquared));

            // Flip Y/Z to convert to Unity space, and normalize
            Quaternion q = new Quaternion(vector.x, -vector.y, -vector.z, w);
            q.Normalize();

            // Apply Noraxon-to-Unity orientation correction
            return RotationAdjustment * q;
        }
    }
}