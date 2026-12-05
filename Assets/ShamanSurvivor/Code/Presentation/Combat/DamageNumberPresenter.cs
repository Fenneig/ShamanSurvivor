using System;
using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
using Unity.Entities;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ShamanSurvivor.Presentation
{
    public sealed class DamageNumberPresenter : MonoBehaviour
    {
        [SerializeField] private DamageNumberView _prefab;
        [SerializeField] private bool _showNumbers = true;
        [SerializeField, Min(0)] private int _prewarmCount = 64;
        [SerializeField, Min(1)] private int _maxVisible = 256;
        [SerializeField] private float _verticalOffset = 0.5f;
        [SerializeField] private float _zOffset = -0.35f;
        [SerializeField, Min(0f)] private float _horizontalSpread = 0.2f;

        [Header("Fountain Motion")]
        [SerializeField] private bool _fountainMode;
        [SerializeField, Range(0f, 89f)] private float _fountainHalfAngle = 65f;
        [SerializeField, Min(0f)] private float _fountainMinSpeed = 2.8f;
        [SerializeField, Min(0f)] private float _fountainMaxSpeed = 4f;
        [SerializeField, Min(0f)] private float _fountainGravity = 5.5f;

        [Serializable]
        private struct ElementColor
        {
            public DamageElement Element;
            public Color Color;
        }

        [Header("Damage Colors")]
        [SerializeField] private bool _useElementColors = true;
        [SerializeField] private Color _defaultColor = Color.white;
        [SerializeField] private Color _fireColor = new(1f, 0.42f, 0.23f);
        [SerializeField] private Color _waterColor = new(0.30f, 0.76f, 1f);
        [SerializeField] private Color _earthColor = new(0.88f, 0.72f, 0.40f);
        [SerializeField] private Color _lightningColor = new(0.71f, 0.481f, 1f);
        [SerializeField] private ElementColor[] _elementOverrides = Array.Empty<ElementColor>();
        
        private readonly Dictionary<DamageElement, string> _elementNames = new();
        private readonly Stack<DamageNumberView> _free = new();
        private readonly List<DamageNumberView> _active = new();
        
        private World _world;
        private EntityManager _em;
        private EntityQuery _eventQuery, _flowQuery;
        private Entity _queueEntity;
        
        public void SetElementColorsEnabled(bool value) => _useElementColors = value;

        private Color GetDamageColor(DamageElement element)
        {
            if (!_useElementColors) return _defaultColor;
            if (_elementOverrides != null)
                foreach (var entry in _elementOverrides)
                    if (entry.Element == element) return entry.Color;
            if (!_elementNames.TryGetValue(element, out string name))
            {
                name = element.ToString().ToLowerInvariant();
                _elementNames[element] = name;
            }
            switch (name)
            {
                case "fire": case "lava": return _fireColor;
                case "water": case "ice": return _waterColor;
                case "earth": return _earthColor;
                case "lightning": case "electric": case "electricity": return _lightningColor;
                default: return _defaultColor;
            }
        }

        private void Awake()
        {
            if (_prefab == null)
            {
                Debug.LogError("[DamageNumberPresenter] Prefab is not assigned.", this);
                enabled = false;
                return;
            }
            
            for (int i = 0; i < Mathf.Min(_prewarmCount, _maxVisible); i++)
                _free.Push(CreateView());
        }

        private DamageNumberView CreateView()
        {
            var view = Instantiate(_prefab, transform);
            view.Hide();
            return view;
        }

        public void SetNumbersEnabled(bool value)
        {
            _showNumbers = value;
            if (!value) ReleaseAll();
        }

        public void SetFountainMode(bool value) => _fountainMode = value;

        private Vector2 GetFountainVelocity()
        {
            float angle = Random.Range(-_fountainHalfAngle, _fountainHalfAngle) * Mathf.Deg2Rad;
            float minSpeed = Mathf.Max(0f, _fountainMinSpeed);
            float speed = Random.Range(minSpeed, Mathf.Max(minSpeed, _fountainMaxSpeed));
            return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * speed;
        }

        private void LateUpdate()
        {
            if (!TryInitialize())
                return;
            
            if (_flowQuery.CalculateEntityCount() != 1)
            {
                ReleaseAll();
                Drain(false);
                return;
            }
            
            bool playing = _em.GetComponentData<GameFlowState>(_flowQuery.GetSingletonEntity()).Phase == GamePhase.Playing;
           
            if (!_showNumbers) 
                ReleaseAll();
            
            if (playing && _showNumbers)
            {
                for (int i = _active.Count - 1; i >= 0; i--)
                {
                    if (!_active[i].Tick(Time.deltaTime)) continue;
                    var view = _active[i];
                    view.Hide();
                    _free.Push(view);
                    int last = _active.Count - 1;
                    _active[i] = _active[last];
                    _active.RemoveAt(last);
                }
            }

            Drain(_showNumbers);
        }

        private void Drain(bool display)
        {
            if (_eventQuery.CalculateEntityCount() != 1)
            {
                if (_queueEntity != Entity.Null) ReleaseAll();
                _queueEntity = Entity.Null;
                return;
            }
            
            Entity queue = _eventQuery.GetSingletonEntity();
            
            if (queue != _queueEntity)
            {
                ReleaseAll();
                _queueEntity = queue;
            }
            
            var events = _em.GetBuffer<DamageNumberVisualEvent>(queue);
            
            if (display)
            {
                for (int i = 0; i < events.Length && _active.Count < _maxVisible; i++)
                {
                    var e = events[i];
                    var position = new Vector3(e.Position.x, e.Position.y + _verticalOffset, e.Position.z + _zOffset);
                    position.x += Random.Range(-_horizontalSpread, _horizontalSpread);
                    var view = _free.Count > 0 ? _free.Pop() : CreateView();
                    Color tint = GetDamageColor(e.Element);
                    if (_fountainMode)
                        view.Show(position, e.Amount, 0f, true, GetFountainVelocity(), _fountainGravity, tint);
                    else
                        view.Show(position, e.Amount, Random.Range(-_horizontalSpread, _horizontalSpread), tint: tint);
                    _active.Add(view);
                }
            }

            events.Clear();
        }

        private bool TryInitialize()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                ReleaseAll();
                DisposeQueries();
                return false;
            }
            if (_world == world) return true;
            ReleaseAll();
            DisposeQueries();
            _world = world;
            _em = world.EntityManager;
            _eventQuery = _em.CreateEntityQuery(ComponentType.ReadOnly<PresentationEventQueueTag>(), ComponentType.ReadWrite<DamageNumberVisualEvent>());
            _flowQuery = _em.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            return true;
        }

        private void ReleaseAll()
        {
            foreach (var view in _active)
            {
                view.Hide();
                _free.Push(view);
            }
            _active.Clear();
        }

        private void DisposeQueries()
        {
            if (_world != null && _world.IsCreated)
            {
                _eventQuery.Dispose();
                _flowQuery.Dispose();
            }
            _world = null;
            _queueEntity = Entity.Null;
        }

        private void OnDisable() => ReleaseAll();
        private void OnDestroy() => DisposeQueries();
    }
}
