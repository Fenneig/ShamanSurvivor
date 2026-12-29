using System.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShamanSurvivor.Presentation
{
    public sealed class RunRestart : MonoBehaviour
    {
        private static bool _restarting;

        public void Restart()
        {
            if (_restarting) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex < 0)
            {
                Debug.LogError("Add game scene to Build Profiles before restarting.");
                return;
            }

            _restarting = true;
            var runner = new GameObject("Run restart").AddComponent<RunRestart>();
            DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(runner.Reload(scene));
        }

        private IEnumerator Reload(Scene scene)
        {
            int index = scene.buildIndex;
            Scene staging = SceneManager.CreateScene("RunRestart_Staging");
            SceneManager.SetActiveScene(staging);

            World oldWorld = World.DefaultGameObjectInjectionWorld;
            StopWorldUpdates(oldWorld);

            yield return SceneManager.UnloadSceneAsync(scene);
            DisposeWorld(oldWorld);

            DefaultWorldInitialization.Initialize("Default World", false);
            yield return SceneManager.LoadSceneAsync(index, LoadSceneMode.Additive);

            Scene loaded = SceneManager.GetSceneByBuildIndex(index);
            SceneManager.SetActiveScene(loaded);
            TransferWorldObjects(staging, loaded);
            yield return SceneManager.UnloadSceneAsync(staging);

            _restarting = false;
            Destroy(gameObject);
        }

        private static void StopWorldUpdates(World world)
        {
            if (world != null && world.IsCreated)
                ScriptBehaviourUpdateOrder.RemoveWorldFromCurrentPlayerLoop(world);
        }

        private static void DisposeWorld(World world)
        {
            if (world != null && world.IsCreated)
                world.Dispose();
            World.DefaultGameObjectInjectionWorld = null;
        }

        private static void TransferWorldObjects(Scene source, Scene destination)
        {
            foreach (GameObject root in source.GetRootGameObjects())
                SceneManager.MoveGameObjectToScene(root, destination);
        }
    }
}
