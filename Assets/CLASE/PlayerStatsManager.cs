using PlayFab;
using PlayFab.ClientModels;
using System.Collections.Generic;
using UnityEngine;

public class PlayerStatsManager : MonoBehaviour
{
    public static PlayerStatsManager Instance;

    public int Victorias { get; private set; }
    public int PartidasJugadas { get; private set; }

    void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); }
        else { Destroy(gameObject); return; }
    }

    public void CargarStats()
    {
        PlayFabClientAPI.GetPlayerStatistics(new GetPlayerStatisticsRequest(),
        result =>
        {
            foreach (var stat in result.Statistics)
            {
                if (stat.StatisticName == "Victorias") Victorias = stat.Value;
                if (stat.StatisticName == "PartidasJugadas") PartidasJugadas = stat.Value;
            }
        },
        error => Debug.LogError("Error cargando stats: " + error.ErrorMessage));
    }

    public void RegistrarVictoria()
    {
        Victorias++;
        GuardarStats();
    }

    public void RegistrarPartidaJugada()
    {
        PartidasJugadas++;
        GuardarStats();
    }

    private void GuardarStats()
    {
        PlayFabClientAPI.UpdatePlayerStatistics(new UpdatePlayerStatisticsRequest
        {
            Statistics = new List<StatisticUpdate>
            {
                new StatisticUpdate { StatisticName = "Victorias", Value = Victorias },
                new StatisticUpdate { StatisticName = "PartidasJugadas", Value = PartidasJugadas }
            }
        },
        result => Debug.Log("Stats guardadas"),
        error => Debug.LogError("Error guardando stats: " + error.ErrorMessage));
    }
}
