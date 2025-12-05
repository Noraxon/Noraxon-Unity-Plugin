using UnityEngine;
using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Noraxon.UnityPlugin.MocapData;

namespace Noraxon.UnityPlugin.Networking
{
    /// <summary>
    /// Singleton manager responsible for receiving UDP packets and parsing incoming motion capture data.
    /// Handles threading, queueing, and safe delivery of parsed animation data to subscribers.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NetworkManager : MonoBehaviour
    {
        private static NetworkManager _instance;
        private static readonly object _lock = new object();

        /// <summary>
        /// Singleton instance of the NetworkManager. Automatically creates a GameObject if none exists.
        /// </summary>
        public static NetworkManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            var obj = new GameObject("NetworkManager");
                            _instance = obj.AddComponent<NetworkManager>();
                            DontDestroyOnLoad(obj);
                        }
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// Event invoked when new motion capture data is received and parsed.
        /// Provides positions, rotations, root position, and frame count.
        /// </summary>
        public event Action<Vector3[], Quaternion[], Vector3, int> OnDataReceived;

        [Header("Debug Settings")]
        [Tooltip("UDP port to listen on for incoming Noraxon mocap data.")]
        [SerializeField] private int udpPort = 4087;

        private UdpClient udpClient;
        private IPEndPoint localEndPoint;
        private Thread receiveThread;
        private volatile bool isRunning;

        private readonly ConcurrentQueue<byte[]> packetQueue = new ConcurrentQueue<byte[]>();

        private IDataParser<(Vector3[] positions, Quaternion[] rotations, Vector3 rootPosition, int frameCount)> dataParser;

        /// <summary>
        /// Unity lifecycle method. Ensures singleton enforcement.
        /// </summary>
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Initializes the default mocap data parser and starts the UDP listener.
        /// </summary>
        private void Start()
        {
            dataParser = new MocapDataProcessor();
            StartListening(udpPort, dataParser);
        }

        /// <summary>
        /// Starts listening on the specified UDP port using the given data parser.
        /// Spawns a background thread for packet reception.
        /// </summary>
        /// <param name="port">UDP port to bind to.</param>
        /// <param name="parser">Parser for converting raw UDP data into animation data.</param>
        public void StartListening(int port, IDataParser<(Vector3[] positions, Quaternion[] rotations, Vector3 rootPosition, int frameCount)> parser)
        {
            if (parser == null)
            {
                Debug.LogError("[Noraxon SDK] Data parser cannot be null.");
                return;
            }

            try
            {
                udpPort = port;
                dataParser = parser;

                localEndPoint = new IPEndPoint(IPAddress.Any, udpPort);
                udpClient = new UdpClient(localEndPoint);
                isRunning = true;

                receiveThread = new Thread(ReceiveLoop)
                {
                    IsBackground = true,
                    Name = "Mocap UDP Receiver"
                };
                receiveThread.Start();

                Debug.Log($"[Noraxon SDK] Listening for UDP packets on port {udpPort}.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[Noraxon SDK] Failed to start UDP listener: {e.Message}");
            }
        }

        /// <summary>
        /// Stops listening for UDP packets and cleans up networking resources.
        /// </summary>
        public void StopListening()
        {
            isRunning = false;

            try
            {
                udpClient?.Close();
                udpClient = null;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Noraxon SDK] Error closing UDP client: {e.Message}");
            }

            if (receiveThread != null && receiveThread.IsAlive)
            {
                try
                {
                    receiveThread.Join(500);
                    receiveThread = null;
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Noraxon SDK] Error stopping receive thread: {e.Message}");
                }
            }

            Debug.Log("[Noraxon SDK] UDP listener stopped.");
        }

        /// <summary>
        /// Unity lifecycle method called when the GameObject is destroyed.
        /// Ensures proper shutdown of the listener.
        /// </summary>
        private void OnDestroy()
        {
            StopListening();
        }

        /// <summary>
        /// Background thread loop for receiving incoming UDP packets.
        /// Adds valid packets to a thread-safe queue for processing on the main thread.
        /// </summary>
        private void ReceiveLoop()
        {
            while (isRunning)
            {
                try
                {
                    IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
                    byte[] data = udpClient.Receive(ref remoteEP);

                    if (data?.Length > 0)
                    {
                        packetQueue.Enqueue(data);
                    }
                }
                catch (SocketException ex) when (ex.SocketErrorCode == SocketError.Interrupted)
                {
                    Debug.Log("[Noraxon SDK] UDP receive interrupted.");
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return; // Likely due to shutdown
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Noraxon SDK] UDP receive error: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Unity Update loop. Dequeues and processes incoming packets on the main thread.
        /// Invokes OnDataReceived with parsed mocap data.
        /// </summary>
        private void Update()
        {
            while (packetQueue.TryDequeue(out byte[] data))
            {
                if (dataParser == null)
                {
                    Debug.LogWarning("[Noraxon SDK] No data parser assigned.");
                    return;
                }

                var (positions, rotations, rootPosition, frameCount) = dataParser.Parse(data);

                if (positions == null || rotations == null)
                {
                    Debug.LogWarning("[Noraxon SDK] Parsed mocap data is null.");
                    continue;
                }

                OnDataReceived?.Invoke(positions, rotations, rootPosition, frameCount);
            }
        }
    }
}