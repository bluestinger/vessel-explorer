using UnityEngine;
using VesselExplorer.Data;
using VesselExplorer.Medical;

namespace VesselExplorer.Simulation
{
    /// <summary>
    /// Blood flow visualization: Particle System mesh particles. Final speed is
    /// the product of three factors (demo.md 场景3):
    /// 状态速度(normal/diseased JSON) × 滑杆 × (1 + 运动增益).
    /// </summary>
    public class BloodFlowController : MonoBehaviour
    {
        public ParticleSystem rbcSystem;
        public ParticleSystem ldlSystem;
        /// <summary>斑块局部紊流发射器(病变状态启用, assets.md §4 局部流动变化)。</summary>
        public ParticleSystem[] turbulenceSystems;

        public bool Paused { get; private set; }
        public bool IsReversed { get; private set; }
        public float EffectiveSpeed { get; private set; } = 1f;

        float _stateSpeed = 1f;
        float _sliderFactor = 1f;
        float _exerciseGain = 1f;
        VesselContainment _vessel;
        ParticleSystem.Particle[] _particles;
        readonly System.Collections.Generic.List<(ParticleSystem system, float radius)> _streams = new();

        void Start()
        {
            _vessel = GetComponentInParent<VesselContainment>();
            if (_vessel == null) return;
            int capacity = 0;
            Register(rbcSystem);
            Register(ldlSystem);
            if (turbulenceSystems != null)
                foreach (var stream in turbulenceSystems) Register(stream);
            _particles = new ParticleSystem.Particle[capacity];

            void Register(ParticleSystem system)
            {
                if (system == null) return;
                capacity = Mathf.Max(capacity, system.main.maxParticles);
                _streams.Add((system, ParticleRadius(system)));
            }
        }

        static float ParticleRadius(ParticleSystem system)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            var mesh = renderer != null && renderer.renderMode == ParticleSystemRenderMode.Mesh ? renderer.mesh : null;
            var extents = mesh != null ? mesh.bounds.extents : Vector3.one * .5f;
            var main = system.main;
            float size = main.startSize3D ? Mathf.Max(main.startSizeX.constantMax, main.startSizeY.constantMax)
                : main.startSize.constantMax;
            return Mathf.Max(extents.x, extents.y) * size;
        }

        void LateUpdate()
        {
            if (_vessel == null || _particles == null) return;
            var bounds = _vessel.Bounds;
            if (bounds.Length <= 0f) return;
            foreach (var stream in _streams) KeepInside(stream.system, stream.radius, bounds);
        }

        void KeepInside(ParticleSystem system, float radius, LumenBounds bounds)
        {
            if (system == null || !system.gameObject.activeInHierarchy) return;
            int count = system.GetParticles(_particles);
            if (count == 0) return;
            var origin = _vessel.transform.position;
            // Blood cells use world space. Turbulence is local to each plaque.
            bool local = system.main.simulationSpace == ParticleSystemSimulationSpace.Local;
            var toWorld = local ? system.transform.localToWorldMatrix : Matrix4x4.identity;
            var toLocal = local ? system.transform.worldToLocalMatrix : Matrix4x4.identity;
            bool changed = false;
            for (int i = 0; i < count; i++)
            {
                ref var particle = ref _particles[i];
                var position = (local ? toWorld.MultiplyPoint3x4(particle.position) : particle.position) - origin;
                if (!local && ((particle.velocity.z > 0f && position.z >= bounds.Length - radius) ||
                    (particle.velocity.z < 0f && position.z <= radius)))
                {
                    particle.remainingLifetime = -1f;
                    changed = true;
                    continue;
                }
                var inside = bounds.ClampSphere(position, radius);
                if (inside == position) continue;
                particle.position = local ? toLocal.MultiplyPoint3x4(inside + origin) : inside + origin;
                changed = true;
            }
            if (changed) system.SetParticles(_particles, count);
        }

        public void ApplyState(VesselStateData state)
        {
            if (state == null) return;
            _stateSpeed = Mathf.Max(0.05f, state.bloodFlowSpeed);
            SetDensity(state.particleDensity);
            SetTurbulence(state.showPlaque);
            Recompute();
        }

        /// <summary>实验A 滑杆: flow multiplier 0.2–3.</summary>
        public void SetSliderFactor(float factor)
        {
            _sliderFactor = Mathf.Clamp(factor, 0.2f, 3f);
            Recompute();
        }

        /// <summary>实验B: exercise gain (already includes flowGain); stored raw.</summary>
        public void SetExerciseGain(float gain)
        {
            _exerciseGain = 1f + Mathf.Max(0f, gain);
            Recompute();
        }

        public void SetDirection(bool reversed)
        {
            IsReversed = reversed;
            if (rbcSystem != null)
            {
                // LDLFlow is a child of the RBC emitter. Mirror both inlets together.
                if (_vessel != null)
                    rbcSystem.transform.position = _vessel.transform.position + Vector3.forward * (reversed ? _vessel.Bounds.Length : 0f);
                rbcSystem.transform.localRotation = Quaternion.Euler(0f, reversed ? 180f : 0f, 0f);
            }
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            if (rbcSystem != null)
            {
                if (paused) rbcSystem.Pause(); else rbcSystem.Play();
            }
            if (ldlSystem != null)
            {
                if (paused) ldlSystem.Pause(); else ldlSystem.Play();
            }
        }

        void SetDensity(float density)
        {
            var d = Mathf.Max(0.05f, density);
            if (rbcSystem != null) { var emission = rbcSystem.emission; emission.rateOverTimeMultiplier = d; }
            if (ldlSystem != null) { var emission = ldlSystem.emission; emission.rateOverTimeMultiplier = d; }
        }

        void SetTurbulence(bool turbulent)
        {
            if (rbcSystem != null) { var noise = rbcSystem.noise; noise.strengthMultiplier = turbulent ? 0.35f : 0.08f; }
            if (ldlSystem != null) { var noise = ldlSystem.noise; noise.strengthMultiplier = turbulent ? 0.4f : 0.1f; }
            // 斑块局部紊流: 只在病变状态显示, 速度跟随全局三因子合成。
            if (turbulenceSystems != null)
                foreach (var ps in turbulenceSystems)
                {
                    if (ps == null) continue;
                    ps.gameObject.SetActive(turbulent);
                    var main = ps.main;
                    main.simulationSpeed = Mathf.Max(0.05f, EffectiveSpeed);
                }
        }

        void Recompute()
        {
            EffectiveSpeed = _stateSpeed * _sliderFactor * _exerciseGain;
            var speed = Mathf.Max(0.05f, EffectiveSpeed);
            if (rbcSystem != null) { var main = rbcSystem.main; main.simulationSpeed = speed; }
            if (ldlSystem != null) { var main = ldlSystem.main; main.simulationSpeed = speed; }
            if (turbulenceSystems != null)
                foreach (var ps in turbulenceSystems)
                    if (ps != null)
                    {
                        var main = ps.main;
                        main.simulationSpeed = speed;
                    }
        }
    }
}
