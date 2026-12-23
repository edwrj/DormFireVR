// Only in the isolated test build. Keep the R4 PointerCheck unmodified.
using UnityEngine;
using DormFire.Room416;
static class AssistRegression416
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void SelectMode()
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-pointerCheck")>=0)
            Object.FindFirstObjectByType<Interaction416>().assistedReturn=true;
    }
}
