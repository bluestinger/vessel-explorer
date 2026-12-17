using UnityEngine;

namespace VesselExplorer.Medical
{
    /// <summary>实验 B 心跳视觉: pulses a low-poly heart at the current HR (bpm).</summary>
    public class HeartbeatVisual : MonoBehaviour
    {
        public float baseAmplitude = 0.22f;
        Transform _heart;
        Vector3 _baseScale;
        float _bpm = 60f;
        float _phase;

        void Start()
        {
            _heart = transform;
            _baseScale = _heart.localScale;
        }

        public void SetHeartRate(float bpm) => _bpm = Mathf.Max(30f, bpm);

        void Update()
        {
            _phase += Time.deltaTime * _bpm / 60f;
            var beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(_phase * Mathf.PI * 2f)), 3f);
            _heart.localScale = _baseScale * (1f + baseAmplitude * beat);
        }
    }
}
