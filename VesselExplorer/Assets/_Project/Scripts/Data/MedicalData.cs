using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace VesselExplorer.Data
{
    // ---------------------------------------------------------------- models

    [Serializable]
    public class MedicalEntityVisual
    {
        public string prefab;
        public float scale = 1f;
        public string color;
    }

    [Serializable]
    public class MedicalEntityKnowledge
    {
        public string description;
        public string[] relatedConcepts = Array.Empty<string>();
        public string reviewStatus = "draft";
        public string evidenceLevel = "待医学专家审核";
    }

    /// <summary>One medical entity row from Data/Medical/entities.json (demo.md 5.5 shape).</summary>
    [Serializable]
    public class MedicalEntityData
    {
        public string id;
        public string name;
        public string category;
        public MedicalEntityVisual visual;
        public MedicalEntityKnowledge knowledge;
        public string[] interactions = Array.Empty<string>();
    }

    [Serializable]
    public class ConceptData
    {
        public string id;
        public string name;
        public string description;
        public string reviewStatus = "draft";
    }

    [Serializable]
    public class RelationshipData
    {
        public string from;
        public string relation;
        public string to;
    }

    /// <summary>Vessel demo state (assets.md §4). Demo visual parameters only —
    /// NOT validated hemodynamics; medical review pending (demo.md 8.2).</summary>
    [Serializable]
    public class VesselStateData
    {
        public string id;
        public float stenosisRatio;
        public float plaqueSize;
        public float plaqueHeight;
        public float bloodFlowSpeed = 1f;
        public float particleDensity = 1f;
        public bool showPlaque;
    }

    [Serializable]
    class EntityList { public List<MedicalEntityData> entities; }

    /// <summary>Coefficients for the Phase 4 teaching models (physio_model.json).
    /// Demo values only — NOT validated physiology (demo.md 8.2).</summary>
    [Serializable]
    public class PhysioModelParams
    {
        public float restingHeartRate = 60f;
        public float heartRateRange = 100f;
        public float flowGain = 0.8f;
        public float tauFlowGain = 0.6f;
        public float tauLumenGain = 1.2f;
        public string note;

        public static PhysioModelParams FromJson(string json) =>
            string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<PhysioModelParams>(json);
    }
    [Serializable]
    class ConceptList { public List<ConceptData> concepts; }
    [Serializable]
    class RelationshipList { public List<RelationshipData> relationships; }

    // ------------------------------------------------------------ interfaces

    public interface IMedicalEntity
    {
        string EntityId { get; }
        MedicalEntityData Data { get; }
    }

    public interface IInspectable
    {
        void ShowInfo();
        void HideInfo();
    }

    public interface IInteractable
    {
        void OnPrimaryInteract();
    }

    public interface IEntityDataProvider
    {
        bool TryGetEntity(string id, out MedicalEntityData data);
        bool TryGetConcept(string id, out ConceptData data);
        IReadOnlyList<RelationshipData> Relationships { get; }
    }

    // -------------------------------------------------------------- database

    /// <summary>
    /// Loads medical knowledge from the Data/Medical JSON TextAssets wired in a
    /// MedicalDataManifest. Data-driven per demo.md 5.5; nothing hardcoded.
    /// </summary>
    public class MedicalEntityDatabase : IEntityDataProvider
    {
        readonly Dictionary<string, MedicalEntityData> _entities =
            new Dictionary<string, MedicalEntityData>();
        readonly Dictionary<string, ConceptData> _concepts =
            new Dictionary<string, ConceptData>();
        public IReadOnlyList<RelationshipData> Relationships { get; }

        public MedicalEntityDatabase(TextAsset entitiesAsset, TextAsset conceptsAsset, TextAsset relationshipsAsset)
        {
            if (entitiesAsset != null)
                foreach (var e in JsonConvert.DeserializeObject<EntityList>(entitiesAsset.text).entities)
                    _entities[e.id] = e;
            if (conceptsAsset != null)
                foreach (var c in JsonConvert.DeserializeObject<ConceptList>(conceptsAsset.text).concepts)
                    _concepts[c.id] = c;
            Relationships = relationshipsAsset != null
                ? JsonConvert.DeserializeObject<RelationshipList>(relationshipsAsset.text).relationships
                : new List<RelationshipData>();
        }

        public bool TryGetEntity(string id, out MedicalEntityData data)
        {
            data = null;
            return id != null && _entities.TryGetValue(id, out data);
        }

        public bool TryGetConcept(string id, out ConceptData data)
        {
            data = null;
            return id != null && _concepts.TryGetValue(id, out data);
        }
    }
}
