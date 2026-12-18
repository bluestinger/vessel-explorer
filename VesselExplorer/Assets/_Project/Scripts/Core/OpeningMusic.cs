using UnityEngine;
using UnityEngine.SceneManagement;

namespace VesselExplorer.Core
{
    /// <summary>One non-spatial player across the title screen and lab.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class OpeningMusic : MonoBehaviour
    {
        AudioSource _source;
        float _target;

        void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.loop = true;
            _source.volume = 0f;
            AudioListener.volume = SaveStore.Volume;
        }

        void OnEnable() => SceneManager.sceneLoaded += OnScene;
        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnScene;
            _source.Stop();
        }

        void OnScene(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive) return;
            bool title = scene.name == SceneNames.Bootstrap;
            if (title && Camera.main != null && !Camera.main.TryGetComponent<AudioListener>(out _))
                Camera.main.gameObject.AddComponent<AudioListener>();
            _target = title ? 0.30f : scene.name == SceneNames.MedicalLab ? 0.19f : 0f;
            if (_target == 0f || _source.isPlaying) return;
            _source.clip = Resources.Load<AudioClip>("VesselOverture");
            if (_source.clip != null) _source.Play();
        }

        void Update()
        {
            if (_source.volume == _target && (_target > 0f || _source.clip == null)) return;
            _source.volume = Mathf.MoveTowards(_source.volume, _target,
                (_target == 0f ? 0.72f : 0.32f) * Time.unscaledDeltaTime);
            if (_source.volume > 0f || _target > 0f) return;
            _source.Stop();
            _source.clip = null;
        }
    }
}
