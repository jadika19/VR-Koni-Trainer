using UnityEngine;
using UnityEngine.SceneManagement;

public class StartInitialSceneLoad : MonoBehaviour
{
    private void Start()
    {
        SceneManager.LoadScene("VR_Koni_Main", LoadSceneMode.Single);
        SceneManager.LoadScene("VR_Koni_OperationRoom", LoadSceneMode.Additive);
    }
}
