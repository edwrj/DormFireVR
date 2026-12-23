using DormFire.Desktop;
using UnityEngine;

namespace DormFire.VR
{
    [RequireComponent(typeof(DesktopSpawn))]
    public sealed class VRSpawn : MonoBehaviour
    {
        public VRPlayer playerPrefab;
#if UNITY_EDITOR
        [Tooltip("Enable only with an XR simulator. Leave off for desktop Play Mode.")]
        public bool simulateInEditor;
#endif

        void Awake()
        {
#if UNITY_EDITOR
            if (!simulateInEditor) return;
#elif !UNITY_ANDROID
            return;
#endif
#if UNITY_ANDROID || UNITY_EDITOR
            var desktop = GetComponent<DesktopSpawn>();
            desktop.enabled = false; // DesktopSpawn creates its player in Start.
            if (desktop.previewCamera) desktop.previewCamera.SetActive(false);
            Instantiate(playerPrefab, transform.position, transform.rotation);
#endif
        }
    }
}
