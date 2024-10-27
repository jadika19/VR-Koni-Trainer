using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VR_Koni
{
    public static class SceneHelper
    {
        public static IEnumerator LoadScene(string loadScene, LoadSceneMode mode = LoadSceneMode.Additive)
        {
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(loadScene, mode);
            while (asyncLoad is { isDone: false })
            {
                yield return null;
            }
        }

        public static IEnumerator UnloadScene(string unloadScene)
        {
            if (!SceneManager.GetSceneByName(unloadScene).isLoaded) yield break;

            AsyncOperation asyncUnload = SceneManager.UnloadSceneAsync(unloadScene);
            while (asyncUnload is { isDone: false })
            {
                yield return null;
            }
        }

        public static IEnumerator ReloadScene(string reloadScene)
        {
            yield return UnloadScene(reloadScene);
            yield return LoadScene(reloadScene);
        }
    }
}
