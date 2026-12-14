using System;
using System.Collections;
using ArenaStrike.Match;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaStrike.Net
{
    /// <summary>Starts, admits and ends a direct-IP, two-player session.</summary>
    public class NetworkSession : MonoBehaviour
    {
        public const ushort DefaultPort = 7777;
        private const int MaxPlayers = 2;

        [SerializeField] private NetworkManager network;

        private static bool commandLineHandled;

        /// <summary>Why the last session ended; survives the scene reload.</summary>
        public static string LastMessage { get; private set; } = string.Empty;

        public bool IsRunning => network != null && network.IsListening;

        private void Start()
        {
            network.ConnectionApprovalCallback = Approve;
            network.OnClientStopped += OnStopped;
            StartFromCommandLine(Environment.GetCommandLineArgs());
        }

        private void OnDestroy()
        {
            if (network != null) network.OnClientStopped -= OnStopped;
        }

        public bool Host()
        {
            LastMessage = string.Empty;
            Transport.SetConnectionData("127.0.0.1", DefaultPort, "0.0.0.0");
            if (network.StartHost()) return true;

            LastMessage = $"Could not host on port {DefaultPort}.";
            return false;
        }

        public bool Join(string address)
        {
            LastMessage = string.Empty;
            address = string.IsNullOrWhiteSpace(address) ? "127.0.0.1" : address.Trim();
            Transport.SetConnectionData(address, DefaultPort);
            if (network.StartClient()) return true;

            LastMessage = $"'{address}' is not a valid IP address.";
            return false;
        }

        public void Leave()
        {
            if (IsRunning) network.Shutdown();
        }

        private UnityTransport Transport => (UnityTransport)network.NetworkConfig.NetworkTransport;

        private void Approve(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            bool hasRoom = network.ConnectedClientsIds.Count < MaxPlayers;
            response.Approved = hasRoom;
            response.Reason = hasRoom ? string.Empty : "The match is full.";
            response.CreatePlayerObject = hasRoom;
            if (!hasRoom || MatchManager.Instance == null) return;

            Transform spawn = MatchManager.Instance.PickSpawn();
            response.Position = spawn.position;
            response.Rotation = spawn.rotation;
        }

        private void OnStopped(bool wasHost)
        {
            if (!wasHost)
                LastMessage = string.IsNullOrEmpty(network.DisconnectReason)
                    ? "Disconnected from the host."
                    : network.DisconnectReason;

            if (isActiveAndEnabled) StartCoroutine(ReloadArena());
        }

        // A fresh scene is the simplest way to reset every networked and local object.
        private IEnumerator ReloadArena()
        {
            while (network.ShutdownInProgress) yield return null;
            Scene scene = SceneManager.GetActiveScene();
            Destroy(network.gameObject);
            yield return null;
            SceneManager.LoadScene(scene.name);
        }

        // "-host" or "-join <ip>" skip the menu; used to launch test instances.
        private void StartFromCommandLine(string[] args)
        {
            // Only at launch: the scene reload after a session must end up in the menu.
            if (commandLineHandled) return;
            commandLineHandled = true;

            if (Array.IndexOf(args, "-host") >= 0) Host();

            int join = Array.IndexOf(args, "-join");
            if (join >= 0 && join + 1 < args.Length) Join(args[join + 1]);
        }
    }
}
