using UnityEngine;
using UnityEngine.SceneManagement;

public class SCENE : MonoBehaviour
{
    public void JUEGO()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Juego");
    }
}
