using UnityEngine;

namespace VesselExplorer.Core
{
    /// <summary>
    /// Named audio clips wired by the scene builders (data-driven like
    /// MedicalDataManifest). SFX are looked up by logical name; tutor voice
    /// clips use the "tutor_&lt;lineKey&gt;" naming convention.
    /// </summary>
    [CreateAssetMenu(menuName = "Vessel Explorer/Audio Catalog")]
    public class AudioCatalog : ScriptableObject
    {
        [System.Serializable]
        public struct NamedClip
        {
            public string name;
            public AudioClip clip;
        }

        [Tooltip("select/grab/correct/wrong/quest_done/challenge_complete/teleport/swallow/heartbeat/tutor_*")]
        public NamedClip[] clips = System.Array.Empty<NamedClip>();
        public AudioClip labAmbience;
        public AudioClip vesselAmbience;

        public AudioClip Get(string name)
        {
            foreach (var c in clips)
                if (c.name == name && c.clip != null) return c.clip;
            return null;
        }
    }
}
