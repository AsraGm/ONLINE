using Fusion;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyManager : MonoBehaviour
{
    [Header("Lista de Sesiones")]
    [SerializeField] private Transform viewportContent;
    [SerializeField] private GameObject lobbyPrefab;
    [SerializeField] private GameObject warningMessage;

    [Header("Panel Crear Sesion")]
    [SerializeField] private GameObject panelCrearSesion;
    [SerializeField] private TMP_InputField inputNombreSesion;
    [SerializeField] private TMP_InputField inputMaxJugadores;
    [SerializeField] private Button confirmButton;
    [SerializeField] private TextMeshProUGUI textoError;

    [Header("Messages")]
    [SerializeField] private TextMeshProUGUI messageWaitingPlayers;

    [Header("Gameplay")]
    [SerializeField] private GameObject enemigos;

    private void OnEnable()
    {
        PhotonManager._PhotonManager.onSessionListUpdated += DestroyCanvasContent;
        PhotonManager._PhotonManager.onSessionListUpdated += UpdateSessionCanvas;
        PhotonManager._PhotonManager.onPlayerJoinedToGame.AddListener(VerificarLobbyLlena);

        if (panelCrearSesion != null) panelCrearSesion.SetActive(false);
        if (inputMaxJugadores != null) inputMaxJugadores.text = "4";
        if (enemigos != null) enemigos.SetActive(false);

        // Ocultamos el panel de mensaje de espera
        if (messageWaitingPlayers != null)
        {
            messageWaitingPlayers.transform.parent.gameObject.SetActive(false);
            messageWaitingPlayers.text = "";
        }

        // Conectamos el confirmButton por código para no depender del inspector
        if (confirmButton != null)
            confirmButton.onClick.AddListener(OnConfirmarCrearSesion);

        // Validamos en tiempo real mientras el usuario escribe
        if (inputNombreSesion != null)
            inputNombreSesion.onValueChanged.AddListener(_ => ValidarCamposEnTiempoReal());
        if (inputMaxJugadores != null)
            inputMaxJugadores.onValueChanged.AddListener(_ => ValidarCamposEnTiempoReal());
    }

    private void OnDisable()
    {
        PhotonManager._PhotonManager.onSessionListUpdated -= DestroyCanvasContent;
        PhotonManager._PhotonManager.onSessionListUpdated -= UpdateSessionCanvas;
        PhotonManager._PhotonManager.onPlayerJoinedToGame.RemoveListener(VerificarLobbyLlena);

        // Limpiamos listeners para evitar duplicados si el objeto se reactiva
        if (confirmButton != null)
            confirmButton.onClick.RemoveListener(OnConfirmarCrearSesion);
        if (inputNombreSesion != null)
            inputNombreSesion.onValueChanged.RemoveAllListeners();
        if (inputMaxJugadores != null)
            inputMaxJugadores.onValueChanged.RemoveAllListeners();
    }

    // ─── Validación en tiempo real mientras escribe ─────────────────────────
    private void ValidarCamposEnTiempoReal()
    {
        // Limpiamos error previo mientras escribe para no confundir
        if (textoError != null) textoError.text = "";

        // Deshabilitamos el botón si los campos están vacíos
        if (confirmButton != null)
            confirmButton.interactable = !string.IsNullOrEmpty(inputNombreSesion?.text.Trim());
    }

    // ─── Validación completa al presionar Confirmar ─────────────────────────
    public void OnConfirmarCrearSesion()
    {
        if (textoError != null) textoError.text = "";

        string nombre = inputNombreSesion != null ? inputNombreSesion.text.Trim() : "";

        // ── Validar nombre ──────────────────────────────────────────────────
        if (string.IsNullOrEmpty(nombre))
        {
            MostrarError("El nombre de la sesión no puede estar vacío.");
            return;
        }
        if (nombre.Length < 3)
        {
            MostrarError($"El nombre es muy corto ({nombre.Length}/3 caracteres mínimo).");
            return;
        }
        if (nombre.Length > 6)
        {
            MostrarError($"El nombre es muy largo ({nombre.Length}/6 caracteres máximo).");
            return;
        }

        // ── Validar número de jugadores ─────────────────────────────────────
        if (inputMaxJugadores == null || string.IsNullOrEmpty(inputMaxJugadores.text))
        {
            MostrarError("Indica cuántos jugadores tendrá la sesión.");
            return;
        }
        if (!int.TryParse(inputMaxJugadores.text, out int maxJugadores))
        {
            MostrarError("El número de jugadores debe ser un valor numérico.");
            return;
        }
        if (maxJugadores < 2)
        {
            MostrarError($"Mínimo 2 jugadores (pusiste {maxJugadores}).");
            inputMaxJugadores.text = "2";
            return;
        }
        if (maxJugadores > 4)
        {
            MostrarError($"Máximo 4 jugadores (pusiste {maxJugadores}).");
            inputMaxJugadores.text = "4";
            return;
        }

        // ── Todo válido: creamos la sesión ──────────────────────────────────
        Debug.Log($"[LOBBY] Creando sesión '{nombre}' con {maxJugadores} jugadores.");
        PhotonManager._PhotonManager.CreateSession(nombre, maxJugadores);

        // Limpiamos y cerramos el panel
        if (inputNombreSesion != null) inputNombreSesion.text = "";
        if (inputMaxJugadores != null) inputMaxJugadores.text = "4";
        if (textoError != null) textoError.text = "";
        if (panelCrearSesion != null) panelCrearSesion.SetActive(false);
    }

    private void MostrarError(string mensaje)
    {
        if (textoError == null) return;
        textoError.text = mensaje;

        // Cancela el shake anterior si sigue corriendo
        if (_shakeCoroutine != null) StopCoroutine(_shakeCoroutine);
        _shakeCoroutine = StartCoroutine(ShakeTexto(textoError.rectTransform));
    }

    private Coroutine _shakeCoroutine;
    private IEnumerator ShakeTexto(RectTransform rect)
    {
        Vector3 posOriginal = rect.localPosition;
        float duracion = 0.4f;
        float magnitud = 5f;
        float transcurrido = 0f;

        while (transcurrido < duracion)
        {
            float offsetX = Random.Range(-1f, 1f) * magnitud;
            rect.localPosition = new Vector3(posOriginal.x + offsetX, posOriginal.y, posOriginal.z);
            transcurrido += Time.deltaTime;
            yield return null;
        }

        rect.localPosition = posOriginal; // Regresa a su lugar
        _shakeCoroutine = null;
    }

    private void VerificarLobbyLlena()
    {
        NetworkRunner runner = PhotonManager._PhotonManager.GetRunner();
        if (runner == null || !runner.IsRunning) return;

        int jugadoresActuales = runner.SessionInfo.PlayerCount;

        int maxJugadores = 4;
        if (runner.SessionInfo.Properties != null &&
            runner.SessionInfo.Properties.TryGetValue("MaxPlayers", out SessionProperty prop))
        {
            maxJugadores = (int)prop;
        }

        bool lobbyLlena = jugadoresActuales >= maxJugadores;

        if (lobbyLlena)
        {
            if (enemigos != null) enemigos.SetActive(true);
            if (messageWaitingPlayers != null)
            {
                messageWaitingPlayers.transform.parent.gameObject.SetActive(false);
                messageWaitingPlayers.text = "";
            }
        }
        else
        {
            if (enemigos != null) enemigos.SetActive(false);
            if (messageWaitingPlayers != null)
            {
                messageWaitingPlayers.transform.parent.gameObject.SetActive(true);
                messageWaitingPlayers.text = $"Esperando jugadores... {jugadoresActuales}/{maxJugadores}";
            }
        }
    }

    // ─── Canvas de sesiones ─────────────────────────────────────────────────
    public void UpdateSessionCanvas()
    {
        DestroyCanvasContent();

        if (lobbyPrefab == null) return;

        foreach (SessionInfo session in PhotonManager._PhotonManager.availableSessions)
        {
            GameObject sessionInstance = Instantiate(lobbyPrefab, viewportContent);
            sessionInstance.GetComponent<SessionEntry>().SetInfo(session);
        }
    }

    public void DestroyCanvasContent()
    {
        warningMessage.SetActive(PhotonManager._PhotonManager.availableSessions.Count <= 0);
        for (int i = 0; i < viewportContent.childCount; i++)
            Destroy(viewportContent.GetChild(i).gameObject);
    }

    // ─── Botones ────────────────────────────────────────────────────────────
    public void OnBuscarSesionesPressed()
    {
        PhotonManager._PhotonManager.JoinLobby();
    }

    public void OnCrearSesionPressed()
    {
        if (textoError != null) textoError.text = "";
        if (confirmButton != null) confirmButton.interactable = false; // Deshabilitado hasta que llenen los campos
        if (panelCrearSesion != null) panelCrearSesion.SetActive(true);
    }

    public void OnCancelarCrearSesion()
    {
        if (inputNombreSesion != null) inputNombreSesion.text = "";
        if (inputMaxJugadores != null) inputMaxJugadores.text = "4";
        if (textoError != null) textoError.text = "";
        if (panelCrearSesion != null) panelCrearSesion.SetActive(false);
    }
}