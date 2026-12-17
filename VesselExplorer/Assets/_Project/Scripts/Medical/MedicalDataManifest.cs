using UnityEngine;

namespace VesselExplorer.Medical
{
    /// <summary>
    /// Editor-wired ScriptableObject referencing the Data/ JSON files, so the
    /// runtime can read them both in the Editor and from an APK (TextAssets).
    /// </summary>
    [CreateAssetMenu(fileName = "MedicalDataManifest", menuName = "Vessel Explorer/Medical Data Manifest")]
    public class MedicalDataManifest : ScriptableObject
    {
        [Header("Data/Medical")]
        public TextAsset entities;
        public TextAsset concepts;
        public TextAsset relationships;

        [Header("Data/Scenes")]
        public TextAsset sceneDefinition;

        [Header("Data/Simulation")]
        public TextAsset normalState;
        public TextAsset diseasedState;
        public TextAsset physioModel;

        [Header("Data/Quests")]
        public TextAsset questChain;
        public TextAsset tutorLines;
        public TextAsset challenge;
    }
}
