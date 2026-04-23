using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class PhotonManager : MonoBehaviour, INetworkRunnerCallbacks
{
    [SerializeField] private NetworkPrefabRef prefab;
    [SerializeField] private NetworkRunner runner;
    [SerializeField] NetworkSceneManagerDefault sceneManager;
    [SerializeField] private Transform[] spawnPoint;

    [SerializeField] private Dictionary<PlayerRef, NetworkObject> players = new Dictionary<PlayerRef, NetworkObject>();
    [SerializeField] public UnityEvent onPlayerJoinedToGame;

    public List<SessionInfo> availableSessions = new List<SessionInfo>();
    public event Action onSessionListUpdated;
    public static PhotonManager _PhotonManager;
    public bool isHost;

    private string _nombreSesion;
    private int _maxJugadores = 4;

    private List<PlayerRef> _pendingSpawns = new List<PlayerRef>();
    private bool _sceneReady = false;

    private void Awake()
    {
        if (_PhotonManager == null) _PhotonManager = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        runner.AddCallbacks(this);
    }

    public async void JoinLobby()
    {
        await runner.JoinSessionLobby(SessionLobby.ClientServer);
    }

    public void StartGameAsHost()
    {
        _nombreSesion = null;
        _maxJugadores = 4;
        StartGame(GameMode.Host);
    }

    public void CreateSession(string nombreSesion, int maxJugadores)
    {
        _nombreSesion = nombreSesion;
        _maxJugadores = maxJugadores;
        StartGame(GameMode.Host);
    }

    public async void JoinSession(string sessionName)
    {
        runner.ProvideInput = true;
        var scene = SceneRef.FromIndex(0);
        var sceneInfo = new NetworkSceneInfo();
        if (scene.IsValid) sceneInfo.AddSceneRef(scene, LoadSceneMode.Additive);

        await runner.StartGame(new StartGameArgs()
        {
            GameMode = GameMode.Client,
            SessionName = sessionName,
            Scene = scene,
            SceneManager = sceneManager,
            IsVisible = true
        });
    }

    private async void StartGame(GameMode mode)
    {
        _sceneReady = false;
        _pendingSpawns.Clear();

        runner.ProvideInput = true;
        var scene = SceneRef.FromIndex(0);
        var sceneInfo = new NetworkSceneInfo();
        if (scene.IsValid) sceneInfo.AddSceneRef(scene, LoadSceneMode.Additive);

        string nombreFinal = string.IsNullOrEmpty(_nombreSesion) ? RandomSessionName(6) : _nombreSesion;
        int maxFinal = _maxJugadores > 0 ? _maxJugadores : 4;

        await runner.StartGame(new StartGameArgs()
        {
            GameMode = mode,
            SessionName = nombreFinal,
            Scene = scene,
            SceneManager = sceneManager,
            IsVisible = true,
            SessionProperties = new Dictionary<string, SessionProperty>()
            {
                { "MaxPlayers", maxFinal }
            }
        });

        _nombreSesion = null;
        _maxJugadores = 4;
    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
        _sceneReady = true;

        if (!runner.IsServer) return;

        foreach (PlayerRef player in _pendingSpawns)
            SpawnPlayer(runner, player);

        _pendingSpawns.Clear();
    }

    private void SpawnPlayer(NetworkRunner runner, PlayerRef player)
    {
        if (players.ContainsKey(player)) return;

        int randomSpawn = UnityEngine.Random.Range(0, spawnPoint.Length);
        NetworkObject networkPlayer = runner.Spawn(
            prefab,
            spawnPoint[randomSpawn].position,
            spawnPoint[randomSpawn].rotation,
            player
        );
        players.Add(player, networkPlayer);

        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null) gm.RegistrarNuevoJugador(player);
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        if (runner.IsServer)
        {
            if (_sceneReady)
                SpawnPlayer(runner, player);
            else
                _pendingSpawns.Add(player);
        }

        onPlayerJoinedToGame?.Invoke();

        if (runner.LocalPlayer == player)
            StartCoroutine(EnviarDatosConDelay(player));
    }

    private System.Collections.IEnumerator EnviarDatosConDelay(PlayerRef player)
    {
        yield return null;

        ScoreManager sm = FindFirstObjectByType<ScoreManager>();
        if (sm == null) yield break;

        string nombre = PlayFabManager.Instance != null && !string.IsNullOrEmpty(PlayFabManager.Instance.UsernameActual)
            ? PlayFabManager.Instance.UsernameActual
            : $"P{player.PlayerId}";

        sm.Rpc_EnviarNombre(player, nombre);

        if (PlayerCustomization.Instance != null)
        {
            string hex = ColorUtility.ToHtmlStringRGB(PlayerCustomization.Instance.ColorActual);
            sm.Rpc_EnviarColor(player, hex);
        }
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (players.TryGetValue(player, out NetworkObject networkPlayer))
        {
            runner.Despawn(networkPlayer);
            players.Remove(player);
        }
        _pendingSpawns.Remove(player);
    }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        NetworkInputData data = new NetworkInputData()
        {
            move = InputManager.Instance.GetMoveInput(),
            look = InputManager.Instance.GetMouseDelta(),
            isRunning = InputManager.Instance.WasRunInputPressed(),
            yRotation = Camera.main.transform.eulerAngles.y,
            shoot = InputManager.Instance.ShootInputPressed()
        };
        input.Set(data);
    }

    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {
        Debug.Log("Sesiones activas: " + sessionList.Count);
        availableSessions = sessionList;
        onSessionListUpdated?.Invoke();
    }

    #region Callbacks vacíos
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    #endregion

    public NetworkRunner GetRunner()
    {
        return runner;
    }

    private string RandomSessionName(int length)
    {
        string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890";
        string name = "";
        for (int i = 0; i < length; i++)
            name += chars[UnityEngine.Random.Range(0, chars.Length)];
        return name;
    }
}