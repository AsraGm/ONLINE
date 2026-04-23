using Fusion;
using UnityEngine;

public class Health : NetworkBehaviour
{
    [SerializeField] private int maxHealth = 100;
    [Networked] public int CurrentHealth { get; set; }

    private ScoreManager scoreManager;
    private bool _estaMuriendo = false; // Evita que OnDeath se llame dos veces

    public override void Spawned()
    {
        CurrentHealth = maxHealth;
        _estaMuriendo = false;
        scoreManager = FindFirstObjectByType<ScoreManager>();
        Debug.Log($"[HEALTH] {gameObject.name} spawned con {maxHealth} HP. ScoreManager: {scoreManager != null}");
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void Rpc_TakeDamage(int damage, PlayerRef shooter)
    {
        // Si ya está muriendo ignoramos daño adicional
        if (_estaMuriendo) return;

        CurrentHealth -= damage;
        Debug.Log($"[HEALTH] {name} recibió {damage} daño de {shooter.PlayerId}. Vida: {CurrentHealth}");

        if (CurrentHealth <= 0)
        {
            CurrentHealth = 0;
            _estaMuriendo = true;
            OnDeath(shooter);
        }
    }

    private void OnDeath(PlayerRef asesino)
    {
        Debug.Log($"[HEALTH] {gameObject.name} murió. Asesino: {asesino.PlayerId}");

        // Solo el StateAuthority ejecuta la lógica de muerte
        if (!Object.HasStateAuthority) return;

        // 1. Damos el punto ANTES de despawnear
        if (gameObject.CompareTag("Enemigo") && asesino != PlayerRef.None)
        {
            if (scoreManager == null)
                scoreManager = FindFirstObjectByType<ScoreManager>();

            if (scoreManager != null)
            {
                // Llamamos directo en vez de RPC porque ya estamos en StateAuthority
                scoreManager.AgregarPuntajeDirecto(asesino);
                Debug.Log($"[HEALTH] Punto agregado a jugador {asesino.PlayerId}");
            }
            else
            {
                Debug.LogWarning("[HEALTH] ScoreManager no encontrado, no se pudo agregar punto.");
            }
        }

        // 2. Despawneamos en el siguiente frame para que todo se procese limpio
        StartCoroutine(DespawnSiguienteFrame());
    }

    private System.Collections.IEnumerator DespawnSiguienteFrame()
    {
        yield return null; // Esperamos un frame

        // Verificamos que el objeto siga vivo antes de despawnear
        if (Object != null && Object.IsValid && Object.HasStateAuthority)
        {
            Runner.Despawn(Object);
        }
    }
}