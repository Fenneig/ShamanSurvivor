using System;
using System.Collections.Generic;
using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class LevelUpScreenPresenter : MonoBehaviour
    {
        private const int NO_SELECTION = -1;
        private const string OPEN_EVOLUTION_LABEL = "Эволюция";
        private const string BACK_TO_CARDS_LABEL = "Назад к улучшениям";

        private enum ScreenMode
        {
            Cards,
            Evolution
        }

        [Header("UI")]
        [SerializeField] private LevelUpScreenView _view;
        [Header("Data")]
        [SerializeField] private LevelUpCardCatalog _levelUpCardCatalog;

        private World _evolutionWorld;
        private EntityQuery _evolutionPlayerQuery;
        private EntityQuery _evolutionCatalogQuery;

        private EntityManager _entityManager;
        private EntityQuery _progressionQuery;
        private Entity _progressionEntity = Entity.Null;
        private uint _lastRevision;
        private bool _visible;
        private bool _choicePending;
        private ScreenMode _mode = ScreenMode.Cards;

        private readonly List<AbilityId> _availableEvolutions = new();
        private readonly List<string> _evolutionOptionNames = new();

        private void Start()
        {
            if (_view == null)
            {
                Debug.LogError("[LevelUpScreenPresenter] Assign LevelUpScreenView.", this);
                enabled = false;
                return;
            }

            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                enabled = false;
                return;
            }

            _entityManager = world.EntityManager;
            _progressionQuery = _entityManager.CreateEntityQuery(
                ComponentType.ReadOnly<GameFlowState>(),
                ComponentType.ReadWrite<LevelUpState>(),
                ComponentType.ReadOnly<LevelUpOption>()
                );

            _view.ModeButtonClicked += OnModeButtonClicked;
            _view.EvolutionOptionClicked += OnEvolutionOptionClicked;
            _view.Hide();
        }

        private void OnDestroy()
        {
            if (_view == null)
                return;

            _view.ModeButtonClicked -= OnModeButtonClicked;
            _view.EvolutionOptionClicked -= OnEvolutionOptionClicked;
        }

        private void Update()
        {
            if (_progressionEntity != Entity.Null &&
                !_entityManager.Exists(_progressionEntity))
            {
                _progressionEntity = Entity.Null;
            }

            if (_progressionEntity == Entity.Null)
            {
                if (_progressionQuery.CalculateEntityCount() != 1)
                    return;

                _progressionEntity = _progressionQuery.GetSingletonEntity();
            }

            GameFlowState flow = _entityManager.GetComponentData<GameFlowState>(_progressionEntity);

            if (flow.Phase != GamePhase.LevelUp)
            {
                Hide();
                return;
            }

            LevelUpState levelUp = _entityManager.GetComponentData<LevelUpState>(_progressionEntity);

            if (!_visible || levelUp.Revision != _lastRevision)
                Refresh(levelUp.Revision);
        }

        private void Refresh(uint revision)
        {
            DynamicBuffer<LevelUpOption> options =
                _entityManager.GetBuffer<LevelUpOption>(_progressionEntity, true);

            _visible = true;
            _lastRevision = revision;
            _choicePending = true;
            _mode = ScreenMode.Cards;

            _view.ShowCardsMode();
            _view.SetModeButton(false, false, OPEN_EVOLUTION_LABEL);

            for (int i = 0; i < _view.CardCount; i++)
            {
                LevelUpCardView card = _view.GetCard(i);
                if (i >= options.Length)
                {
                    card.Hide();
                    continue;
                }

                LevelUpOption option = options[i];
                switch (option.Type)
                {
                    case LevelUpOptionType.AbilityUpgrade:
                        card.BindAbility(i, option, _levelUpCardCatalog, SelectOption);
                        break;
                    case LevelUpOptionType.GlobalPassive:
                        card.BindPassive(i, option, _levelUpCardCatalog, SelectOption);
                        break;
                    case LevelUpOptionType.UnlockAbility:
                        card.BindUnlockAbility(i, option, _levelUpCardCatalog, SelectOption);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                card.SetInteractable(true);
            }

            RefreshEvolutionUI();
        }

        private void SelectOption(int index)
        {
            if (_mode != ScreenMode.Cards || !CanSubmitSelection())
                return;

            DynamicBuffer<LevelUpOption> options = _entityManager.GetBuffer<LevelUpOption>(_progressionEntity, true);

            if (index < 0 || index >= options.Length)
                return;

            LevelUpState levelUp = _entityManager.GetComponentData<LevelUpState>(_progressionEntity);

            levelUp.SelectedIndex = index;
            _entityManager.SetComponentData(_progressionEntity, levelUp);

            _choicePending = false;
            _view.SetCardsInteractable(false);
            _view.SetModeButton(false, false, OPEN_EVOLUTION_LABEL);
        }

        private bool CanSubmitSelection()
        {
            if (!_visible || !_choicePending ||
                _progressionEntity == Entity.Null ||
                !_entityManager.Exists(_progressionEntity))
                return false;

            GameFlowState flow = _entityManager.GetComponentData<GameFlowState>(_progressionEntity);
            LevelUpState levelUp = _entityManager.GetComponentData<LevelUpState>(_progressionEntity);

            return flow.Phase == GamePhase.LevelUp && levelUp.SelectedIndex == NO_SELECTION && levelUp.Revision == _lastRevision;
        }

        private void OnModeButtonClicked()
        {
            if (!CanSubmitSelection())
                return;

            if (_mode == ScreenMode.Cards)
                OpenEvolutionSelection();
            else
                BackToCards();
        }

        private void OpenEvolutionSelection()
        {
            if (_mode != ScreenMode.Cards || !CanSubmitSelection() || _availableEvolutions.Count == 0)
                return;

            if (!TryGetEvolutionContext(out EntityManager em, out Entity player, out Entity catalog) || !CanAffordEvolution(em, player, catalog))
            {
                RefreshEvolutionUI();
                return;
            }

            _mode = ScreenMode.Evolution;
            UpdateEvolutionOptionNames();
            _view.SetEvolutionOptions(_evolutionOptionNames);
            _view.ShowEvolutionMode();
            _view.SetModeButton(true, true, BACK_TO_CARDS_LABEL);
        }

        private void BackToCards()
        {
            if (_mode == ScreenMode.Evolution && CanSubmitSelection())
                ShowCardsMode();
        }

        private void ShowCardsMode()
        {
            _mode = ScreenMode.Cards;
            _view.ShowCardsMode();
            RefreshEvolutionUI();
        }

        private bool TryGetEvolutionContext(out EntityManager entityManager, out Entity player, out Entity catalog)
        {
            entityManager = default;
            player = Entity.Null;
            catalog = Entity.Null;

            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
                return false;

            if (_evolutionWorld != world)
            {
                _evolutionWorld = world;
                EntityManager em = world.EntityManager;

                _evolutionPlayerQuery = em.CreateEntityQuery(
                    ComponentType.ReadOnly<PlayerTag>(), 
                    ComponentType.ReadOnly<AbilityState>(), 
                    ComponentType.ReadOnly<EvolvedAbility>()
                    );

                _evolutionCatalogQuery = em.CreateEntityQuery(
                    ComponentType.ReadOnly<AbilityCatalogTag>(), 
                    ComponentType.ReadOnly<AbilityEvolutionDefinition>()
                    );
            }

            entityManager = world.EntityManager;
            if (_evolutionPlayerQuery.CalculateEntityCount() != 1 || _evolutionCatalogQuery.CalculateEntityCount() != 1)
                return false;

            player = _evolutionPlayerQuery.GetSingletonEntity();
            catalog = _evolutionCatalogQuery.GetSingletonEntity();
            return true;
        }

        private void RefreshEvolutionUI()
        {
            _availableEvolutions.Clear();

            bool available = false;
            bool canAfford = false;

            if (TryGetEvolutionContext(out EntityManager em, out Entity player, out Entity catalog) && em.HasComponent<EvolutionEconomyComponents.EvolutionSettings>(catalog))
            {
                EvolutionEconomyComponents.EvolutionSettings settings = em.GetComponentData<EvolutionEconomyComponents.EvolutionSettings>(catalog);

                if (settings.Enabled)
                {
                    DynamicBuffer<AbilityState> abilities = em.GetBuffer<AbilityState>(player, true);
                    DynamicBuffer<EvolvedAbility> evolved = em.GetBuffer<EvolvedAbility>(player, true);
                    DynamicBuffer<AbilityEvolutionDefinition> definitions = em.GetBuffer<AbilityEvolutionDefinition>(catalog, true);

                    AbilityEvolutionUtility.CollectAvailable(
                        abilities, definitions, evolved, _availableEvolutions);

                    available = _availableEvolutions.Count > 0;
                    canAfford = CanAffordEvolution(em, player, catalog);
                }
            }

            if (_mode == ScreenMode.Evolution)
                _view.SetModeButton(true, CanSubmitSelection(), BACK_TO_CARDS_LABEL);
            else
                _view.SetModeButton(available, available && canAfford && _choicePending, OPEN_EVOLUTION_LABEL);
        }

        private static bool CanAffordEvolution(EntityManager em, Entity player, Entity catalog)
        {
            if (!em.HasComponent<EvolutionEconomyComponents.EvolutionSettings>(catalog))
                return false;

            EvolutionEconomyComponents.EvolutionSettings settings = em.GetComponentData<EvolutionEconomyComponents.EvolutionSettings>(catalog);

            if (!settings.Enabled)
                return false;

            if (!settings.RequireCurrency)
                return true;

            if (!em.HasComponent<EvolutionEconomyComponents.EvolutionCurrency>(player))
                return false;

            int cost = Mathf.Max(0, settings.CurrencyCost);
            EvolutionEconomyComponents.EvolutionCurrency currency = em.GetComponentData<EvolutionEconomyComponents.EvolutionCurrency>(player);

            return currency.Amount >= cost;
        }

        private static bool TryApplyEvolution(EntityManager em, Entity player, Entity catalog, AbilityId ability)
        {
            if (!CanAffordEvolution(em, player, catalog))
                return false;

            EvolutionEconomyComponents.EvolutionSettings settings = em.GetComponentData<EvolutionEconomyComponents.EvolutionSettings>(catalog);

            DynamicBuffer<AbilityState> abilities = em.GetBuffer<AbilityState>(player, true);
            DynamicBuffer<AbilityEvolutionDefinition> definitions = em.GetBuffer<AbilityEvolutionDefinition>(catalog, true);
            DynamicBuffer<EvolvedAbility> evolved = em.GetBuffer<EvolvedAbility>(player);

            if (!AbilityEvolutionUtility.TryEvolve(ability, abilities, definitions, evolved))
                return false;

            if (settings.RequireCurrency)
            {
                EvolutionEconomyComponents.EvolutionCurrency currency = em.GetComponentData<EvolutionEconomyComponents.EvolutionCurrency>(player);
                currency.Amount -= Mathf.Max(0, settings.CurrencyCost);
                em.SetComponentData(player, currency);
            }

            return true;
        }

        private void OnEvolutionOptionClicked(int index)
        {
            if (_mode != ScreenMode.Evolution || !CanSubmitSelection())
                return;

            if (index < 0 || index >= _availableEvolutions.Count)
                return;

            AbilityId ability = _availableEvolutions[index];

            if (!TryGetEvolutionContext(out EntityManager em, out Entity player, out Entity catalog))
            {
                ShowCardsMode();
                return;
            }

            if (!TryApplyEvolution(em, player, catalog, ability))
            {
                RefreshEvolutionUI();

                if (_availableEvolutions.Count == 0 || !CanAffordEvolution(em, player, catalog))
                {
                    ShowCardsMode();
                }
                else
                {
                    UpdateEvolutionOptionNames();
                    _view.SetEvolutionOptions(_evolutionOptionNames);
                    _view.ShowEvolutionMode();
                    _view.SetModeButton(true, true, BACK_TO_CARDS_LABEL);
                }

                return;
            }
            
            ShowCardsMode();
        }

        private void UpdateEvolutionOptionNames()
        {
            _evolutionOptionNames.Clear();
            foreach (var evolutionAbility in _availableEvolutions)
                _evolutionOptionNames.Add(evolutionAbility.ToString());
        }

        private void Hide()
        {
            if (!_visible)
                return;

            _visible = false;
            _choicePending = false;
            _mode = ScreenMode.Cards;
            _view.Hide();
        }
    }
}
