using UnityEngine;

namespace Noraxon.UnityPlugin.Data
{
    /// <summary>
    /// ScriptableObject that holds global configuration for the Noraxon Unity plugin.
    /// Includes network port, mock client toggle, and debug logging settings.
    /// </summary>
    [CreateAssetMenu(fileName = "NetworkConfig", menuName = "Noraxon/Config/NetworkConfig")]
    public class GlobalConfig : ScriptableObject
    {
        private const int DefaultPort = 4087;

        [Header("Network Settings")]
        [Tooltip("UDP port to listen for incoming motion capture data.")]
        [SerializeField, Range(1024, 65535)] private int udpPort = DefaultPort;

        [Tooltip("Enable the internal mock data client for testing without a live data stream.")]
        [SerializeField] private bool enableMockClient = true;

        [Space]
        [Header("Logging Settings")]
        [Tooltip("Enable verbose debug logging for troubleshooting purposes.")]
        [SerializeField] private bool debugLogging = true;

        /// <summary>
        /// Gets the UDP port to listen on for motion capture data.
        /// </summary>
        public int UdpPort => udpPort;

        /// <summary>
        /// Indicates whether to use the internal mock data client.
        /// </summary>
        public bool EnableMockClient => enableMockClient;

        /// <summary>
        /// Indicates whether debug logging is enabled.
        /// </summary>
        public bool DebugLogging => debugLogging;

        /// <summary>
        /// Creates a new instance of GlobalConfig with optional parameters.
        /// Useful for programmatic config injection during testing.
        /// </summary>
        /// <param name="port">UDP port number to use.</param>
        /// <param name="mockClient">Whether to enable the mock data client.</param>
        /// <param name="logging">Whether to enable debug logging.</param>
        /// <returns>A configured instance of GlobalConfig.</returns>
        public static GlobalConfig CreateInstance(int port = DefaultPort, bool mockClient = true, bool logging = true)
        {
            var config = CreateInstance<GlobalConfig>();
            config.udpPort = port;
            config.enableMockClient = mockClient;
            config.debugLogging = logging;
            return config;
        }
    }
}
