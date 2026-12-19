using UnityEngine;

namespace JustRow.Banner
{
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class BannerFraming : MonoBehaviour
    {
        [Min(.1f)] public float halfHeight = 1.31f;
        [Min(.1f)] public float bannerAspect = 3f;

        void OnPreCull()
        {
            var cam = GetComponent<Camera>();
            var size = halfHeight * Mathf.Max(1f, bannerAspect / Mathf.Max(.01f, cam.aspect));
            if (!Mathf.Approximately(cam.orthographicSize, size)) cam.orthographicSize = size;
        }
    }
}
