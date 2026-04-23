using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class GameManager : NetworkBehaviour
{
    [Header("Configuracion de Tiempo")]
    [SerializeField] private float tiempoDePartida = 120f;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI textoTiempo;
    [SerializeField] private GameObject panelResultado;
    [SerializeField] private TextMeshProUGUI textoResultado;
    [SerializeField] private TextMeshProUGUI textoEstadisticas;

    [Header("Mensajes")]
    [SerializeField] private string mensajeVictoria = "¡VICTORIA!";
    [SerializeField] private string mensajeDerrota = "DERROTA";
    [SerializeField] private string mensajeEmpate = "¡EMPATE!";

    [Header("Eventos al finalizar la partida")]
    public UnityEvent onPartidaTerminada;

    [Networked] private TickTimer TimerPartida { get; set; }
    [Networked] private NetworkBool PartidaTerminada { get; set; }
    [Networked] private float TiempoRestante { get; set; }
    [Networked] private PlayerRef JugadorGanador { get; set; }

    private ScoreManager scoreManager;

    private void Awake()
    {
        if (panelResultado != null)
            panelResultado.SetActive(false);
    }

    private void OnEnable()
    {
        if (PhotonManager._PhotonManager != null)
            PhotonManager._PhotonManager.onPlayerJoinedToGame.AddListener(OnPlayerJoinedToGame);
    }

    private void OnDisable()
    {
        if (PhotonManager._PhotonManager != null)
            PhotonManager._PhotonManager.onPlayerJoinedToGame.RemoveListener(OnPlayerJoinedToGame);
    }

    public override void Spawned()
    {
        scoreManager = FindFirstObjectByType<ScoreManager>();

        if (panelResultado != null)
            panelResultado.SetActive(false);

        if (Object.HasStateAuthority)
        {
            TimerPartida = TickTimer.None;
            PartidaTerminada = false;
            JugadorGanador = PlayerRef.None;
            VerificarYArrancarSiLobbyLleno();
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (PartidaTerminada) return;

        if (TimerPartida.IsRunning)
            TiempoRestante = TimerPartida.RemainingTime(Runner) ?? 0f;

        if (Object.HasStateAuthority && TimerPartida.Expired(Runner))
            TerminarPartida();
    }

    public override void Render()
    {
        if (textoTiempo != null && !PartidaTerminada)
        {
            int minutos = Mathf.FloorToInt(TiempoRestante / 60f);
            int segundos = Mathf.FloorToInt(TiempoRestante % 60f);
            textoTiempo.text = $"{minutos:00}:{segundos:00}";
        }
    }

    private void TerminarPartida()
    {
        PartidaTerminada = true;

        if (scoreManager != null)
            JugadorGanador = scoreManager.ObtenerGanador();

        RPC_MostrarResultado(JugadorGanador);
        Time.timeScale = 0f;
        onPartidaTerminada?.Invoke();
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_MostrarResultado(PlayerRef ganador)
    {
        if (panelResultado == null) return;

        panelResultado.SetActive(true);

        PlayerRef localPlayer = Runner.LocalPlayer;
        bool gane = ganador != PlayerRef.None && localPlayer == ganador;
        bool empate = ganador == PlayerRef.None;

        if (textoResultado != null)
        {
            if (empate)
                textoResultado.text = mensajeEmpate;
            else if (gane)
                textoResultado.text = mensajeVictoria;
            else
                textoResultado.text = mensajeDerrota;
        }

        if (PlayerStatsManager.Instance != null)
        {
            PlayerStatsManager.Instance.RegistrarPartidaJugada();

            if (gane)
                PlayerStatsManager.Instance.RegistrarVictoria();

            MostrarEstadisticas(gane, empate);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void MostrarEstadisticas(bool gane, bool empate)
    {
        if (textoEstadisticas == null) return;

        int victorias = PlayerStatsManager.Instance.Victorias;
        int partidas = PlayerStatsManager.Instance.PartidasJugadas;

        if (gane)
            textoEstadisticas.text = $"Victoria #{victorias}\nPartidas jugadas: {partidas}";
        else
            textoEstadisticas.text = $"Partidas jugadas: {partidas}";
    }

    public bool PartidaEnCurso()
    {
        return !PartidaTerminada;
    }

    public void RegistrarNuevoJugador(PlayerRef jugador)
    {
        if (scoreManager != null)
            scoreManager.RegistrarJugador(jugador);
    }

    private void OnPlayerJoinedToGame()
    {
        if (!Object.HasStateAuthority) return;
        VerificarYArrancarSiLobbyLleno();
    }

    private void VerificarYArrancarSiLobbyLleno()
    {
        if (TimerPartida.IsRunning) return;

        var sessionInfo = Runner?.SessionInfo;
        if (sessionInfo == null) return;

        int jugadoresActuales = sessionInfo.PlayerCount;

        int maxJugadores = 4;
        if (sessionInfo.Properties != null &&
            sessionInfo.Properties.TryGetValue("MaxPlayers", out SessionProperty prop))
        {
            maxJugadores = (int)prop;
        }

        if (jugadoresActuales >= maxJugadores)
        {
            TimerPartida = TickTimer.CreateFromSeconds(Runner, tiempoDePartida);
            TiempoRestante = tiempoDePartida;
        }
    }
}