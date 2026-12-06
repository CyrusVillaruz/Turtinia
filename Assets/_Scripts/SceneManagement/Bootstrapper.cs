using Turtinia.Utility;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Turtinia.SceneManagement
{
    public class Bootstrapper : PersistentSingleton<Bootstrapper>
    {
        [RuntimeInitializeOnLoadMethod]
        private static async void Init()
        {
            Debug.Log("Bootstrapper...");
            await SceneManager.LoadSceneAsync("Bootstrapper", LoadSceneMode.Single);
        }
    }
}