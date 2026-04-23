using Fusion;
using TMPro;
using UnityEngine;

public class ScoreManager : NetworkBehaviour
{
    [Networked, Capacity(16)]
    private NetworkDictionary<PlayerRef, int> Puntajes => default;

    [Networked, Capacity(4)]
    private NetworkArray<PlayerRef> JugadoresOrdenados => default;

    [Networked, Capacity(4)]
    private NetworkArray<NetworkString<_32>> NombresJugadores => default;

    [Networked, Capacity(4)]
    private NetworkArray<NetworkString<_16>> ColoresJugadores => default;

    [Networked]
    private int JugadoresRegistrados { get; set; }

    private GameManager gameManager;
    private string[] _nombresAnteriores = new string[4];
    private string[] _coloresAnteriores = new string[4];

    [Header("Text Score UI")]
    [SerializeField] private TextMeshProUGUI scoreTxtP1;
    [SerializeField] private TextMeshProUGUI scoreTxtP2;
    [SerializeField] private TextMeshProUGUI scoreTxtP3;
    [SerializeField] private TextMeshProUGUI scoreTxtP4;

    private int[] _puntajesAnteriores = new int[4];
    private int _jugadoresRegistradosAnteriores = 0;

    public override void Spawned()
    {
        gameManager = FindFirstObjectByType<GameManager>();
        LimpiarUI();
    }

    public override void Render()
    {
        bool huboCambio = false;

        if (JugadoresRegistrados != _jugadoresRegistradosAnteriores)
        {
            _jugadoresRegistradosAnteriores = JugadoresRegistrados;
            huboCambio = true;
        }

        for (int i = 0; i < JugadoresRegistrados; i++)
        {
            PlayerRef jugador = JugadoresOrdenados[i];
            int puntajeActual = Puntajes.ContainsKey(jugador) ? Puntajes[jugador] : 0;
            string nombreActual = NombresJugadores[i].ToString();
            string colorActual = ColoresJugadores[i].ToString();

            if (puntajeActual != _puntajesAnteriores[i])
            {
                _puntajesAnteriores[i] = puntajeActual;
                huboCambio = true;
            }

            if (nombreActual != _nombresAnteriores[i])
            {
                _nombresAnteriores[i] = nombreActual;
                huboCambio = true;
            }

            if (colorActual != _coloresAnteriores[i])
            {
                _coloresAnteriores[i] = colorActual;
                huboCambio = true;
            }
        }

        if (huboCambio)
            ActualizarUI();
    }

    private void ActualizarUI()
    {
        TextMeshProUGUI[] textos = { scoreTxtP1, scoreTxtP2, scoreTxtP3, scoreTxtP4 };

        foreach (var txt in textos)
            if (txt != null) txt.text = "";

        for (int i = 0; i < JugadoresRegistrados; i++)
        {
            if (textos[i] == null) continue;

            PlayerRef jugador = JugadoresOrdenados[i];
            int puntaje = Puntajes.ContainsKey(jugador) ? Puntajes[jugador] : 0;
            string nombre = NombresJugadores[i].ToString().Trim();
            string hex = ColoresJugadores[i].ToString().Trim();

            if (string.IsNullOrEmpty(nombre))
                nombre = $"{i + 1}";

            if (!string.IsNullOrEmpty(hex))
                textos[i].text = $"<color=#{hex}>{nombre}</color> {puntaje}";
            else
                textos[i].text = $"{nombre} {puntaje}";
        }
    }

    private void LimpiarUI()
    {
        TextMeshProUGUI[] textos = { scoreTxtP1, scoreTxtP2, scoreTxtP3, scoreTxtP4 };
        foreach (var txt in textos)
            if (txt != null) txt.text = "";
    }

    public void RegistrarJugador(PlayerRef jugador)
    {
        if (!Object.HasStateAuthority) return;

        for (int i = 0; i < JugadoresRegistrados; i++)
            if (JugadoresOrdenados[i] == jugador) return;

        if (JugadoresRegistrados >= 4) return;

        if (!Puntajes.ContainsKey(jugador))
            Puntajes.Add(jugador, 0);

        JugadoresOrdenados.Set(JugadoresRegistrados, jugador);
        NombresJugadores.Set(JugadoresRegistrados, "");
        ColoresJugadores.Set(JugadoresRegistrados, "");

        JugadoresRegistrados++;

        Debug.Log($"[SCORE] Jugador {jugador.PlayerId} registrado en slot {JugadoresRegistrados - 1}");
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void Rpc_EnviarNombre(PlayerRef jugador, string nombre)
    {
        for (int i = 0; i < JugadoresRegistrados; i++)
        {
            if (JugadoresOrdenados[i] == jugador)
            {
                NombresJugadores.Set(i, nombre);
                Debug.Log($"[SCORE] Nombre '{nombre}' guardado para jugador {jugador.PlayerId}");
                return;
            }
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void Rpc_EnviarColor(PlayerRef jugador, string hexColor)
    {
        for (int i = 0; i < JugadoresRegistrados; i++)
        {
            if (JugadoresOrdenados[i] == jugador)
            {
                ColoresJugadores.Set(i, hexColor);
                Debug.Log($"[SCORE] Color '{hexColor}' guardado para jugador {jugador.PlayerId}");
                return;
            }
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void Rpc_AgregarPuntaje(PlayerRef jugador)
    {
        if (gameManager != null && !gameManager.PartidaEnCurso()) return;

        if (Puntajes.ContainsKey(jugador))
            Puntajes.Set(jugador, Puntajes[jugador] + 1);
        else
            Puntajes.Add(jugador, 1);

        Debug.Log($"[SCORE] Jugador {jugador.PlayerId} anotó. Puntaje: {Puntajes[jugador]}");
    }

    public void AgregarPuntajeDirecto(PlayerRef jugador)
    {
        if (!Object.HasStateAuthority) return;
        if (gameManager != null && !gameManager.PartidaEnCurso()) return;

        if (Puntajes.ContainsKey(jugador))
            Puntajes.Set(jugador, Puntajes[jugador] + 1);
        else
            Puntajes.Add(jugador, 1);

        Debug.Log($"[SCORE] Jugador {jugador.PlayerId} anotó. Puntaje: {Puntajes[jugador]}");
    }

    public int ObtenerPuntaje(PlayerRef jugador)
    {
        return Puntajes.ContainsKey(jugador) ? Puntajes[jugador] : 0;
    }

    public PlayerRef ObtenerGanador()
    {
        PlayerRef ganador = PlayerRef.None;
        int maxPuntaje = 0;
        bool empate = false;

        foreach (var kvp in Puntajes)
        {
            if (kvp.Value > maxPuntaje)
            {
                maxPuntaje = kvp.Value;
                ganador = kvp.Key;
                empate = false;
            }
            else if (kvp.Value == maxPuntaje && kvp.Value > 0)
            {
                empate = true;
            }
        }

        return empate ? PlayerRef.None : ganador;
    }
}