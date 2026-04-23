using Fusion;
using System.Collections;
using UnityEngine;

/// <summary>
/// Adjunta este script al prefab del jugador (junto a PlayerCustomization).
/// Cada cliente envía su propio nombre desde su Spawned(), eliminando la
/// necesidad de que el servidor adivine qué username tiene cada cliente.
/// </summary>
public class PlayerNombre : NetworkBehaviour
{
    public override void Spawned()
    {
        // Solo el dueño del objeto envía su nombre
        if (!HasInputAuthority) return;

        StartCoroutine(EnviarNombreConDelay());
    }

    private IEnumerator EnviarNombreConDelay()
    {
        // Esperamos a que RegistrarJugador() se haya procesado en el servidor
        // 0.5 s es suficiente para la mayoría de conexiones; ajusta si hay lag
        yield return new WaitForSeconds(0.5f);

        ScoreManager sm = FindFirstObjectByType<ScoreManager>();
        if (sm == null)
        {
            Debug.LogWarning("[PLAYER_NOMBRE] ScoreManager no encontrado.");
            yield break;
        }

        string nombre = (PlayFabManager.Instance != null &&
                         !string.IsNullOrEmpty(PlayFabManager.Instance.UsernameActual))
            ? PlayFabManager.Instance.UsernameActual
            : $"P{Object.InputAuthority.PlayerId}";

        Debug.Log($"[PLAYER_NOMBRE] Enviando nombre '{nombre}' para jugador {Object.InputAuthority.PlayerId}");
        sm.Rpc_EnviarNombre(Object.InputAuthority, nombre);
    }
}
