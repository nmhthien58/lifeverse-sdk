using UnityEngine;

namespace LifeVerseHub
{
    /// <summary>Đối tượng ẩn, giữ nguyên khi đổi scene, để SDK tự gửi sự kiện theo thời gian.</summary>
    [AddComponentMenu("")]
    internal sealed class LifeVerseRunner : MonoBehaviour
    {
        private static LifeVerseRunner instance;

        internal static void Create()
        {
            if (instance != null) return;
            instance = new GameObject("LifeVerse") { hideFlags = HideFlags.HideInHierarchy }.AddComponent<LifeVerseRunner>();
            DontDestroyOnLoad(instance.gameObject);
        }

        private void Update() => LifeVerse.Tick(Time.realtimeSinceStartupAsDouble);

        private void OnApplicationQuit() => LifeVerse.Shutdown();
    }
}
