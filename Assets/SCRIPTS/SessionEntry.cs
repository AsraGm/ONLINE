using UnityEngine;
using TMPro;
using UnityEngine.UI;
using Fusion;

public class SessionEntry : MonoBehaviour
{
    [SerializeField] private TMP_Text sessionName;
    [SerializeField] private TMP_Text playerCount;
    [SerializeField] private Button joinButton;

    public void SetInfo(SessionInfo sessionInfo)
    {
        sessionName.text = sessionInfo.Name;

        int maxJugadores = 4;
        if (sessionInfo.Properties.TryGetValue("MaxPlayers", out var maxProp))
        {
            maxJugadores = maxProp;
        }

        playerCount.text = sessionInfo.PlayerCount.ToString() + "/" + maxJugadores.ToString();

        if (sessionInfo.PlayerCount >= maxJugadores)
        {
            joinButton.interactable = false;
        }
    }

    public void JoinSession()
    {
        PhotonManager._PhotonManager.JoinSession(sessionName.text);
    }
}