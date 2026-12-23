#if UNITY_STANDALONE_WIN
using System;
using UnityEngine;
using DormFire.Desktop;

namespace DormFire.NingboTech
{
    // Opt-in street-side start for the Windows shortcut. The usual 606 and XR
    // spawns are unchanged. Run before DesktopSpawn.Start creates the player.
    static class KaiwuEntrance
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Enter()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-kaiwuEntrance") < 0 ||
                !GameObject.Find("NingboTech")) return;
            float height = GameObject.Find("Commons/Porch") ? -.44f : -.07f;
            var spawn = UnityEngine.Object.FindFirstObjectByType<DesktopSpawn>();
            if (spawn && spawn.enabled)
                spawn.transform.SetPositionAndRotation(new Vector3(39f, height, -20f), Quaternion.LookRotation(Vector3.left));
        }
    }
}
#endif
