using UnityEngine;
using Noraxon.UnityPlugin.Data;
using Noraxon.UnityPlugin.MocapData;
using Noraxon.UnityPlugin.Networking;

namespace Noraxon.UnityPlugin
{
    /// <summary>
    /// CompositionRoot is the entry point for initializing the Noraxon Motion Capture system.
    /// It validates the required configuration and sets up UDP data processing via the NetworkManager.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CompositionRoot : MonoBehaviour
    {
        [Header("Configuration")]
        [Tooltip("Global configuration object containing UDP settings and runtime options.")]
        [SerializeField] private GlobalConfig globalConfig;

        [Header("Animator Reference")]
        [Tooltip("Unity Animator component for applying motion capture data to a rigged model.")]
        [SerializeField] private Animator animator;

        // Internal processor that handles incoming mocap data.
        private MocapDataProcessor _dataProcessor;

        /// <summary>
        /// Unity lifecycle method called when the script instance is being loaded.
        /// Checks for required references and disables the component if misconfigured.
        /// </summary>
        private void Awake()
        {
            if (globalConfig == null)
            {
                Debug.LogError("[Noraxon SDK] GlobalConfig is not assigned.");
                enabled = false;
                return;
            }

            if (animator == null)
            {
                Debug.LogError("[Noraxon SDK] Animator reference is not assigned.");
                enabled = false;
                return;
            }
        }

        /// <summary>
        /// Unity lifecycle method called on the frame when a script is enabled just before
        /// any of the Update methods are called the first time.
        /// </summary>
        private void Start()
        {
            InitializeSystem();
        }

        /// <summary>
        /// Initializes the mocap processing system, setting up the data processor
        /// and starting the UDP listener using the NetworkManager.
        /// </summary>
        private void InitializeSystem()
        {
            Debug.Log($"[Noraxon SDK] Initializing on port {globalConfig.UdpPort}, MockClient: {globalConfig.EnableMockClient}");

            _dataProcessor = new MocapDataProcessor();

            if (NetworkManager.Instance == null)
            {
                Debug.LogError("[Noraxon SDK] NetworkManager instance is missing.");
                return;
            }

            // Starts listening for incoming UDP mocap data on the specified port.
            NetworkManager.Instance.StartListening(globalConfig.UdpPort, _dataProcessor);
        }
    }
}