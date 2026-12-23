using UnityEngine;

namespace DormFire.Desktop
{
    [DisallowMultipleComponent]
    public sealed class DesktopSpawn : MonoBehaviour
    {
        public DesktopPlayer playerPrefab;
        public GameObject previewCamera;

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        void Start()
        {
            if (playerPrefab == null)
            {
                Debug.LogError("DesktopSpawn requires a player prefab.", this);
                return;
            }

            if (previewCamera != null)
                previewCamera.SetActive(false);

            Instantiate(playerPrefab, transform.position, transform.rotation);
        }
#endif
    }
}
