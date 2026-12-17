using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VesselExplorer.Core;
using VesselExplorer.Data;
using VesselExplorer.Simulation;

namespace VesselExplorer.Medical
{
    /// <summary>
    /// Attaches a medical entity (id from Data/Medical/entities.json) to a scene
    /// object: hover highlight, select events, inspect support. Implements the
    /// extension interfaces reserved for Phase 3 (assets.md §7).
    /// </summary>
    public class MedicalObject : MonoBehaviour, IMedicalEntity, IInspectable, IInteractable
    {
        [SerializeField] string _entityId;

        public MedicalEntityDatabase Database { get; set; } // wired by VesselEnvironment
        public event Action<MedicalObject> Selected;

        public string EntityId => _entityId;
        public MedicalEntityData Data { get; private set; }

        Renderer _renderer;
        MaterialPropertyBlock _highlight;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly Color HighlightColor = new Color(0.25f, 0.55f, 1.0f) * 0.9f;
        static readonly Color PulseColor = new Color(1.0f, 0.62f, 0.15f) * 0.9f;

        void Awake()
        {
            _renderer = GetComponentInChildren<Renderer>();
            // Reuse an existing interactable (e.g. XRGrabInteractable on the LDL
            // sample) instead of stacking a second one on the same object.
            var interactable = GetComponent<XRBaseInteractable>();
            if (interactable == null) interactable = gameObject.AddComponent<XRSimpleInteractable>();
            interactable.hoverEntered.AddListener(_ => SetHighlight(true));
            interactable.hoverExited.AddListener(_ => SetHighlight(false));
            interactable.selectEntered.AddListener(_ => OnPrimaryInteract());
        }

        void Start()
        {
            if (Data == null && Database != null && Database.TryGetEntity(_entityId, out var data))
                Data = data;
        }

        /// <summary>Bind entity data explicitly (used by VesselEnvironment wiring).</summary>
        public void Bind(MedicalEntityData data, MedicalEntityDatabase database)
        {
            Data = data;
            Database = database;
        }

        /// <summary>Builder helper: set the serialized entity id.</summary>
        public void SetEntityId(string id) => _entityId = id;

        public void OnPrimaryInteract()
        {
            Debug.Log($"[Medical] selected: '{_entityId}' @ {name} ({transform.position})");
            Selected?.Invoke(this);
            EventBus.Publish(new MedicalObjectSelected
            {
                EntityId = _entityId,
                Position = transform.position,
            });
        }

        public void ShowInfo() => OnPrimaryInteract();
        public void HideInfo() { /* InfoBubble decides when to hide */ }

        void SetHighlight(bool on) => SetHighlightColor(on ? HighlightColor : null);

        /// <summary>Relation highlight (KnowledgePanel): pulse related objects.</summary>
        public void SetPulse(bool on) => SetHighlightColor(on ? PulseColor : null);

        void SetHighlightColor(Color? color)
        {
            if (_renderer == null || _renderer.sharedMaterial == null) return;
            // CPK and plaque use several materials. Override the entire renderer.
            if (_entityId == "pcsk9" || _entityId == "plaque" || _entityId == "endothelium")
            {
                _highlight ??= new MaterialPropertyBlock();
                _renderer.GetPropertyBlock(_highlight);
                _highlight.SetColor(EmissionColor, color ?? Color.black);
                _renderer.SetPropertyBlock(color.HasValue ? _highlight : null);
                return;
            }
            var mat = _renderer.material; // instanced per object, few objects only
            mat.EnableKeyword("_EMISSION");
            mat.SetColor(EmissionColor, color ?? Color.black);
        }
    }

    public struct MedicalObjectSelected
    {
        public string EntityId;
        public Vector3 Position;
    }
}
