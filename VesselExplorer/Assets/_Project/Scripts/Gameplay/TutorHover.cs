using UnityEngine;

namespace VesselExplorer.Gameplay
{
    /// <summary>悬浮动画: NPC 轻微上下漂浮。</summary>
    public class TutorHover : MonoBehaviour
    {
        public float amplitude = 0.06f;
        public float speed = 1.2f;
        Vector3 _base;
        void Start() => _base = transform.localPosition;
        void Update() =>
            transform.localPosition = _base + Vector3.up * (Mathf.Sin(Time.time * speed * Mathf.PI * 2f) * amplitude);
    }
}
