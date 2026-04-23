using PlayFab;
using PlayFab.ClientModels;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class PlayFabManager : MonoBehaviour
{
    public static PlayFabManager Instance;

    [Header("Inputs Login")]
    [SerializeField] private TMP_InputField emailLogin;
    [SerializeField] private TMP_InputField passwordLogin;

    [Header("Inputs Register")]
    [SerializeField] private TMP_InputField usernameRegister;
    [SerializeField] private TMP_InputField emailRegister;
    [SerializeField] private TMP_InputField passwordRegister;

    [Header("Buttons")]
    [SerializeField] private Button loginButton;
    [SerializeField] private Button registerButton;

    [Header("Feedback UI")]
    [SerializeField] private TextMeshProUGUI loginFeedback;
    [SerializeField] private TextMeshProUGUI registerFeedback;
    [SerializeField] private TextMeshProUGUI messageError;

    [Header("Al Terminar Login/Register")]
    public UnityEvent onLoginSuccess;

    public string UsernameActual { get; private set; } = "";

    void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); }
        else { Destroy(gameObject); return; }

        if (loginButton != null) loginButton.onClick.AddListener(Login);
        if (registerButton != null) registerButton.onClick.AddListener(Register);

        if (emailLogin != null) emailLogin.onValueChanged.AddListener(OnLoginInputChanged);
        if (passwordLogin != null) passwordLogin.onValueChanged.AddListener(OnLoginInputChanged);

        if (usernameRegister != null) usernameRegister.onValueChanged.AddListener(OnRegisterInputChanged);
        if (emailRegister != null) emailRegister.onValueChanged.AddListener(OnRegisterInputChanged);
        if (passwordRegister != null) passwordRegister.onValueChanged.AddListener(OnRegisterInputChanged);

        UpdateLoginButtonState();
        UpdateRegisterButtonState();

        if (loginFeedback != null)
        {
            loginFeedback.text = "";
            loginFeedback.transform.parent.gameObject.SetActive(false);
        }
        if (registerFeedback != null)
        {
            registerFeedback.text = "";
            registerFeedback.transform.parent.gameObject.SetActive(false);
        }
        if (messageError != null) messageError.text = "";
    }

    private void OnDestroy()
    {
        if (loginButton != null) loginButton.onClick.RemoveListener(Login);
        if (registerButton != null) registerButton.onClick.RemoveListener(Register);

        if (emailLogin != null) emailLogin.onValueChanged.RemoveListener(OnLoginInputChanged);
        if (passwordLogin != null) passwordLogin.onValueChanged.RemoveListener(OnLoginInputChanged);

        if (usernameRegister != null) usernameRegister.onValueChanged.RemoveListener(OnRegisterInputChanged);
        if (emailRegister != null) emailRegister.onValueChanged.RemoveListener(OnRegisterInputChanged);
        if (passwordRegister != null) passwordRegister.onValueChanged.RemoveListener(OnRegisterInputChanged);
    }

    private void OnLoginInputChanged(string _)
    {
        LimpiarError();
        UpdateLoginButtonState();
    }

    private void OnRegisterInputChanged(string _)
    {
        LimpiarError();
        UpdateRegisterButtonState();
    }

    private void UpdateLoginButtonState()
    {
        if (loginButton == null) return;
        bool emailOk = emailLogin != null && !string.IsNullOrWhiteSpace(emailLogin.text);
        bool passOk = passwordLogin != null && !string.IsNullOrEmpty(passwordLogin.text);
        loginButton.interactable = emailOk && passOk;
    }

    private void UpdateRegisterButtonState()
    {
        if (registerButton == null) return;
        bool userOk = usernameRegister != null && !string.IsNullOrWhiteSpace(usernameRegister.text);
        bool emailOk = emailRegister != null && !string.IsNullOrWhiteSpace(emailRegister.text);
        bool passOk = passwordRegister != null && passwordRegister.text != null && passwordRegister.text.Length >= 6;
        registerButton.interactable = userOk && emailOk && passOk;
    }

    public void Login()
    {
        LimpiarError();

        string email = emailLogin != null ? emailLogin.text.Trim() : "";
        string password = passwordLogin != null ? passwordLogin.text : "";

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            MostrarError("Email o contraseña vacíos");
            return;
        }

        if (loginButton != null) loginButton.interactable = false;
        SetLoginFeedback("Iniciando sesión...");

        PlayFabClientAPI.LoginWithEmailAddress(new LoginWithEmailAddressRequest
        {
            Email = email,
            Password = password,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams { GetPlayerProfile = true }
        },
        result =>
        {
            string username = result.InfoResultPayload?.PlayerProfile?.DisplayName;

            if (string.IsNullOrEmpty(username))
                ObtenerUsernameYFinalizar(result.PlayFabId);
            else
                FinalizarLogin(username);

            if (emailLogin != null) emailLogin.text = "";
            if (passwordLogin != null) passwordLogin.text = "";
            UpdateLoginButtonState();
        },
        error =>
        {
            MostrarError("Error al iniciar sesión: " + error.ErrorMessage);
            Debug.LogError("Error login: " + error.ErrorMessage);
            UpdateLoginButtonState();
        });
    }

    private void ObtenerUsernameYFinalizar(string playFabId)
    {
        PlayFabClientAPI.GetAccountInfo(new GetAccountInfoRequest { PlayFabId = playFabId },
        result =>
        {
            string username = result.AccountInfo?.Username ?? "Jugador";
            FinalizarLogin(username);
        },
        error =>
        {
            Debug.LogWarning("No se pudo obtener el username: " + error.ErrorMessage);
            FinalizarLogin("Jugador");
        });
    }

    private void FinalizarLogin(string username)
    {
        UsernameActual = username;
        SetLoginFeedback($"¡Bienvenido, {username}!");
        Debug.Log($"Login exitoso. Usuario: {username}");

        if (PlayerStatsManager.Instance != null)
            PlayerStatsManager.Instance.CargarStats();

        if (PlayerCustomization.Instance != null)
            PlayerCustomization.Instance.CargarColor();

        onLoginSuccess?.Invoke();
    }

    public void Register()
    {
        LimpiarError();

        string username = usernameRegister != null ? usernameRegister.text.Trim() : "";
        string email = emailRegister != null ? emailRegister.text.Trim() : "";
        string password = passwordRegister != null ? passwordRegister.text : "";

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            MostrarError("Uno o más campos están vacíos");
            return;
        }
        if (password.Length < 6)
        {
            MostrarError("La contraseña debe tener mínimo 6 caracteres");
            return;
        }

        if (registerButton != null) registerButton.interactable = false;
        SetRegisterFeedback("Registrando...");

        PlayFabClientAPI.RegisterPlayFabUser(new RegisterPlayFabUserRequest
        {
            Email = email,
            Password = password,
            Username = username,
            RequireBothUsernameAndEmail = true,
            DisplayName = username
        },
        result =>
        {
            SetRegisterFeedback($"¡Registro exitoso! Bienvenido, {result.Username}");
            Debug.Log("Registro exitoso: " + result.Username);
            if (usernameRegister != null) usernameRegister.text = "";
            if (emailRegister != null) emailRegister.text = "";
            if (passwordRegister != null) passwordRegister.text = "";
            UpdateRegisterButtonState();
        },
        error =>
        {
            MostrarError("Error al registrarse: " + error.ErrorMessage);
            Debug.LogError("Error registro: " + error.ErrorMessage);
            UpdateRegisterButtonState();
        });
    }

    private void MostrarError(string mensaje)
    {
        Debug.LogError(mensaje);
        if (messageError != null)
        {
            messageError.text = mensaje;
            messageError.color = Color.red;
        }
        else
        {
            if (loginFeedback != null) loginFeedback.text = mensaje;
            if (registerFeedback != null) registerFeedback.text = mensaje;
        }
    }

    private void LimpiarError()
    {
        if (messageError != null) messageError.text = "";
    }

    private void SetLoginFeedback(string message)
    {
        if (loginFeedback != null)
        {
            loginFeedback.text = message;
            loginFeedback.transform.parent.gameObject.SetActive(true);
        }
        else Debug.Log(message);
    }

    private void SetRegisterFeedback(string message)
    {
        if (registerFeedback != null)
        {
            registerFeedback.text = message;
            registerFeedback.transform.parent.gameObject.SetActive(true);
        }
        else Debug.Log(message);
    }
}