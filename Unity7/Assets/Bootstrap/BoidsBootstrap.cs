using Unity.Entities;
using UnityEngine.SceneManagement;

namespace BoidsBootstrap
{
    // ECS 版のシーン（Assets/ECS/ と Assets/ECSForAll/ の下）で Play したときだけ、既定の World にシステムを入れる。
    // ほかの版のシーンでは、システムを持たず PlayerLoop にも入らない空の World だけにして、
    // Entities のシステムが計測に入らないようにする。
    public class BoidsBootstrap : ICustomBootstrap
    {
        private const string EcsScenePrefix = "Assets/ECS";

        public bool Initialize(string defaultWorldName)
        {
            if (SceneManager.GetActiveScene().path.StartsWith(EcsScenePrefix))
            {
                // false を返すと、既定の World が作られる。
                return false;
            }

            // true を返すときは、DefaultGameObjectInjectionWorld を設定しておく必要がある。
            World.DefaultGameObjectInjectionWorld ??= new World(defaultWorldName);
            return true;
        }
    }
}
