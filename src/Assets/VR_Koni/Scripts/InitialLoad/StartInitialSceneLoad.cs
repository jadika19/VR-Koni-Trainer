using UnityEngine;
using UnityEngine.SceneManagement;

public class StartInitialSceneLoad : MonoBehaviour
{
    private void Awake()
    {
        SceneManager.LoadScene("VR_Koni_UICombined", LoadSceneMode.Single);
    }
}
