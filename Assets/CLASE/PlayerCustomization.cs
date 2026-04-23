using PlayFab;
using PlayFab.ClientModels;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerCustomization : MonoBehaviour
{
    public static PlayerCustomization Instance;

    public Color ColorActual { get; private set; } = Color.white;

    private readonly Color[] _colores = new Color[]
    {
        Color.white,
        new Color(1f, 0.92f, 0.016f),
        new Color(1f, 0.5f, 0f),
        new Color(0.6f, 0.2f, 1f)
    };

    private readonly string[] _nombresColor = new string[] { "Blanco", "Amarillo", "Naranja", "Morado" };
    private readonly string[] _hexColor = new string[] { "FFFFFF", "EAEA04", "FF8000", "9933FF" };

    [Header("UI")]
    [SerializeField] private Button[] botonesColor;
    [SerializeField] private TextMeshProUGUI textoPreview;

    void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); }
        else { Destroy(gameObject); return; }
    }

    void Start()
    {
        for (int i = 0; i < botonesColor.Length && i < _colores.Length; i++)
        {
            int index = i;
            botonesColor[i].onClick.AddListener(() => SeleccionarColor(index));
            botonesColor[i].GetComponent<Image>().color = _colores[i];
        }
    }

    public void CargarColor()
    {
        PlayFabClientAPI.GetUserData(new GetUserDataRequest { Keys = new List<string> { "ColorNombre" } },
        result =>
        {
            if (result.Data != null && result.Data.ContainsKey("ColorNombre"))
            {
                string guardado = result.Data["ColorNombre"].Value;
                for (int i = 0; i < _hexColor.Length; i++)
                {
                    if (_hexColor[i] == guardado)
                    {
                        ColorActual = _colores[i];
                        ActualizarPreview(i);
                        return;
                    }
                }
            }
        },
        error => Debug.LogError("Error cargando color: " + error.ErrorMessage));
    }

    public void SeleccionarColor(int index)
    {
        ColorActual = _colores[index];
        ActualizarPreview(index);

        PlayFabClientAPI.UpdateUserData(new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string> { { "ColorNombre", _hexColor[index] } }
        },
        result => Debug.Log("Color guardado"),
        error => Debug.LogError("Error guardando color: " + error.ErrorMessage));
    }

    private void ActualizarPreview(int index)
    {
        if (textoPreview != null)
        {
            textoPreview.text = $"<color=#{_hexColor[index]}>{PlayFabManager.Instance?.UsernameActual ?? "Jugador"}</color>";
        }
    }

    public string ObtenerNombreConColor(string nombre)
    {
        string hex = ColorUtility.ToHtmlStringRGB(ColorActual);
        return $"<color=#{hex}>{nombre}</color>";
    }
}
