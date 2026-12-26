using System;
using System.Linq;
using UnityEngine;

namespace DigAndWonder
{
    public sealed class AutoBattleDriver : MonoBehaviour
    {
        [SerializeField] private CombatBalanceDefinition balance;
        [SerializeField] private float periodicSaveSeconds = 5f;

        public IdleCombatSimulation Simulation { get; private set; }
        public event Action<CombatEvent> CombatEventRaised;
        public string LastSaveError { get; private set; }
        public bool IsSaveBlocked => !string.IsNullOrEmpty(LastSaveError);
        public bool IsReady => !startupBlocked && !IsSaveBlocked && balance != null && saveRepository != null;
        public GameSaveData Profile => Simulation != null ? Simulation.Profile : loadedProfile;
        public CharacterDefinition EquippedCharacterDefinition => Profile != null && characterCatalog.TryGetValue(Profile.EquippedCharacterId, out CharacterDefinition definition)
            ? definition : null;
        public CharacterLevelState CurrentCharacterLevel => EquippedCharacterDefinition != null
            ? CharacterProgression.GetLevel(CharacterProgression.Find(Profile, Profile.EquippedCharacterId), characterExperienceRules[Profile.EquippedCharacterId])
            : default;

        public EconomyRules Economy { get; private set; }
        public int CurrentAttackMaximum => Economy?.Upgrade(UpgradeKind.Attack).MaximumLevel ?? 0;
        public int CurrentHealthMaximum => Economy?.Upgrade(UpgradeKind.Health).MaximumLevel ?? 0;
        public DrillStats CurrentStats => Profile != null && Economy != null && characterExperienceRules.ContainsKey(Profile.EquippedCharacterId)
            ? EconomyProgression.Stats(Profile, Economy, Profile.EquippedCharacterId, characterExperienceRules[Profile.EquippedCharacterId],
                balance.drillAttackDamage, balance.playerBaseHealth, EquippedCharacter) : default;
        public float CurrentAttackDamage => CurrentStats.AttackDamage;
        public CharacterCombatData[] CharacterCatalog { get; private set; } = Array.Empty<CharacterCombatData>();
        public CharacterCombatData EquippedCharacter => Profile == null ? null : CharacterCatalog.FirstOrDefault(x => x.Id == Profile.EquippedCharacterId);

        private AtomicSaveRepository saveRepository;
        private GameSaveData loadedProfile;
        private float accumulator;
        private float saveTimer;
        private bool startupBlocked;
        private bool saveRequested;
        private bool applicationPaused;
        private bool menuPaused;
        private const string AutoAttackKey = "dw.autoAttack";
        /// <summary>Broca escolhida durante uma tentativa; entra em campo na próxima. Não é salva.</summary>
        public string QueuedCharacterId { get; private set; }
        private readonly System.Collections.Generic.Dictionary<string, CharacterDefinition> characterCatalog =
            new System.Collections.Generic.Dictionary<string, CharacterDefinition>(StringComparer.Ordinal);
        private readonly System.Collections.Generic.Dictionary<string, CharacterExperienceRules> characterExperienceRules =
            new System.Collections.Generic.Dictionary<string, CharacterExperienceRules>(StringComparer.Ordinal);
        // Lida a cada atualização do HUD: recalculada só após compra, nível, desbloqueio ou troca.
        private string bestCharacterCache;
        private GameSaveData bestCharacterProfile;

        /// <summary>Força estimada com as melhorias atuais; broca não possuída conta no nível 0.</summary>
        public double EstimatedPower(string characterId)
        {
            CharacterCombatData character = CharacterCatalog.FirstOrDefault(x => x.Id == characterId);
            if (character == null || Profile == null || Economy == null || balance == null) return 0;
            return GameplayHudModel.EstimatedPower(Profile, Economy, character, balance.drillAttackDamage,
                balance.playerBaseHealth, balance.drillAttackHitCount, balance.drillAttackInterval);
        }

        /// <summary>Maior força entre as possuídas; empate mantém a equipada.</summary>
        public string BestCharacterId
        {
            get
            {
                GameSaveData profile = Profile;
                if (profile == null || Economy == null) return null;
                if (bestCharacterCache != null && bestCharacterProfile == profile) return bestCharacterCache;
                string best = profile.EquippedCharacterId;
                double power = EstimatedPower(best);
                foreach (CharacterCombatData character in CharacterCatalog)
                {
                    if (CharacterProgression.Find(profile, character.Id) == null) continue;
                    double candidate = EstimatedPower(character.Id);
                    if (candidate > power) { best = character.Id; power = candidate; }
                }
                bestCharacterProfile = profile;
                return bestCharacterCache = best;
            }
        }

        public bool HasBetterCharacter
        {
            get
            {
                string best = BestCharacterId;
                return best != null && best != Profile.EquippedCharacterId && best != QueuedCharacterId;
            }
        }

        /// <summary>Abandona a tentativa em curso, sem recompensa nem derrota, e treina uma fase vencida.</summary>
        public bool TrySwitchToTraining(int stage)
        {
            if (!IsReady || applicationPaused || Profile == null || stage < 1 || stage > Profile.HighestClearedStage) return false;
            Profile.ActiveRun = null;
            if (!EconomyProgression.TrySelectTrainingStage(Profile, stage)) return false;
            RestartRun();
            return IsReady && Simulation != null && Simulation.IsActive;
        }

        /// <summary>Volta à campanha. Se ela já está em curso e não há troca agendada, a luta continua como está.</summary>
        public bool TrySwitchToCampaign()
        {
            if (!IsReady || applicationPaused || Profile == null || Profile.HighestClearedStage >= Economy.MaximumStage) return false;
            if (Simulation != null && Simulation.IsActive && !Simulation.Run.IsTraining && QueuedCharacterId == null) return true;
            Profile.ActiveRun = null;
            Profile.CampaignStage = Profile.HighestClearedStage + 1;
            RestartRun();
            return IsReady && Simulation != null && Simulation.IsActive;
        }

        private void Awake()
        {
            if (balance == null) balance = Resources.Load<CombatBalanceDefinition>("Data/CombatBalance");
            if (balance == null)
            {
                Debug.LogError("CombatBalanceDefinition não encontrado em Resources/Data.", this);
                startupBlocked = true;
                enabled = false;
                return;
            }

            try
            {
                EconomyDefinition economy = Resources.Load<EconomyDefinition>("Data/Economy");
                if (economy == null) throw new InvalidOperationException("Tabela de economia não encontrada.");
                Economy = economy.ToRuntime();
                foreach (CharacterDefinition definition in Resources.LoadAll<CharacterDefinition>("Data/Characters"))
                {
                    if (definition == null || !definition.implemented) continue;
                    if (string.IsNullOrWhiteSpace(definition.id) || definition.experience == null)
                        throw new InvalidOperationException("Personagem sem ID ou curva de XP.");
                    characterExperienceRules.Add(definition.id, definition.experience.ToRuntime());
                    characterCatalog.Add(definition.id, definition);
                }
                CharacterCatalog = characterCatalog.Values.Select(x => x.ToRuntime(Economy)).OrderBy(x => x.UnlockStage).ToArray();
                if (CharacterCatalog.Length != Economy.CharacterRoster.Length)
                    throw new InvalidOperationException("Uma broca da tabela está sem ScriptableObject implementado.");
                if (!characterCatalog.ContainsKey(CharacterProgression.StarterCharacterId))
                    throw new InvalidOperationException("A personagem inicial não foi importada.");
            }
            catch (Exception exception)
            {
                startupBlocked = true;
                Debug.LogError("Catálogo de personagens inválido. Progresso preservado. " + exception.Message, this);
                return;
            }

            string saveDirectory=Application.persistentDataPath;
#if UNITY_EDITOR
            string reviewDirectory=Environment.GetEnvironmentVariable("DW_UI_REVIEW_SAVE");
            if(!string.IsNullOrWhiteSpace(reviewDirectory))saveDirectory=reviewDirectory;
#endif
#if DW_PLAYTEST
            saveDirectory=PlaytestRemote.SaveDirectory;
#endif
            saveRepository = new AtomicSaveRepository(saveDirectory);
            bool recovered;
            bool hasValidSave = saveRepository.TryLoad(out GameSaveData profile, out recovered);
            if (!hasValidSave && saveRepository.HasAnySaveFile)
            {
                Debug.LogError("Há arquivos de progresso, mas nenhum passou pela validação. O jogo não iniciará um perfil vazio por cima deles.", this);
                startupBlocked = true;
                enabled = false;
                return;
            }

            if (!hasValidSave)
            {
                loadedProfile = CreateProfile();
#if DW_PLAYTEST
                PlaytestRemote.Seed(loadedProfile, Economy, characterExperienceRules[loadedProfile.EquippedCharacterId], CombatConfigurationFactory.Create(balance).Stages);
#endif
                return;
            }

            if (recovered) Debug.LogWarning("Save recuperado do backup validado.", this);

            loadedProfile = profile;
            if (!characterCatalog.ContainsKey(profile.EquippedCharacterId))
            {
                startupBlocked = true;
                Debug.LogError("Personagem equipada ausente nesta versão. O save foi preservado.", this);
                return;
            }
            if (profile.ActiveRun != null || profile.Gold > 0 || profile.Keys > 0 || profile.Chests > 0 || profile.Crystals > 0 || profile.HighestClearedStage > 0 ||
                profile.AttackLevel > 0 || profile.HealthLevel > 0 || profile.UnlockedStageId != "prado_cristalino")
                CreateSimulation(profile);
        }

        public void StartNewGame()
        {
            if (!IsReady) return;
            if (Simulation != null && Simulation.IsActive) return;
            RestartRun();
        }

        private void RestartRun()
        {
            if (Simulation != null) loadedProfile = Simulation.Profile;
            if (loadedProfile == null) loadedProfile = CreateProfile();
            loadedProfile.ActiveRun = null;
            if (QueuedCharacterId != null)
            {
                CharacterProgression.TryEquip(loadedProfile, QueuedCharacterId);
                QueuedCharacterId = null;
            }
            CreateSimulation(loadedProfile);
            SaveNow();
        }

        public bool TryStartNewGame()
        {
            if (!IsReady) return false;
            StartNewGame();
            return IsReady && Simulation != null;
        }

        public bool CanContinueCampaign => Simulation != null &&
            EconomyProgression.CanContinueCampaign(Profile, Simulation.Run, Economy);

        public bool TryContinueCampaign()
        {
            if (!IsReady || applicationPaused || menuPaused || !CanContinueCampaign) return false;
            // Confirmar a vitória no disco antes de substituir a tentativa por outra fase.
            SaveNow();
            if (IsSaveBlocked) return false;
            StartNewGame();
            return IsReady && Simulation != null && Simulation.IsActive;
        }

        private static GameSaveData CreateProfile() => new GameSaveData { LootRandomState = (uint)DateTime.UtcNow.Ticks };

        public bool TryStartTraining(int stage = 0)
        {
            if (!IsReady || applicationPaused || Simulation != null && Simulation.IsActive || Profile == null ||
                !EconomyProgression.TrySelectTrainingStage(Profile, stage)) return false;
            StartNewGame();
            return IsReady && Simulation != null && Simulation.IsActive;
        }

        public bool TryReturnToCampaign()
        {
            if (!IsReady || applicationPaused || Profile == null || Simulation != null && Simulation.IsActive ||
                Profile.HighestClearedStage >= Economy.MaximumStage) return false;
            Profile.CampaignStage = Profile.HighestClearedStage + 1;
            StartNewGame();
            return IsReady && Simulation != null && Simulation.IsActive;
        }

        private void CreateSimulation(GameSaveData profile)
        {
            int characterCount = profile.Characters.Count;
            if (Simulation != null) Simulation.EventRaised -= OnSimulationEvent;
            string stageId = profile.ActiveRun != null ? profile.ActiveRun.StageId : profile.UnlockedStageId;
            uint seed = (uint)DateTime.UtcNow.Ticks;
            try
            {
                CombatConfiguration config = CombatConfigurationFactory.Create(balance);
                Simulation = new IdleCombatSimulation(config, profile, stageId, seed);
            }
            catch (Exception exception)
            {
                startupBlocked = true;
                Debug.LogError("O perfil não é compatível com o conteúdo atual. Progresso preservado. " + exception.Message, this);
                return;
            }
            Simulation.EventRaised += OnSimulationEvent;
            bestCharacterCache = null;
            // A escolha do jogador vale para toda tentativa nova ou retomada, inclusive após reabrir o app.
            Simulation.AutoAttackEnabled = PlayerPrefs.GetFloat(AutoAttackKey, 1f) > 0f;
            accumulator = 0f;
            saveTimer = 0f;
            if (profile.Characters.Count != characterCount) SaveNow();
        }

        private void Update()
        {
            if (Profile == null || applicationPaused) return;
            saveTimer += Time.unscaledDeltaTime;
            if (IsSaveBlocked)
            {
                // Uma falha de disco pausa a tentativa; a próxima escrita tenta preservar o mesmo estado.
                if (saveTimer >= periodicSaveSeconds) SaveNow();
                return;
            }
            if (Simulation == null || menuPaused) return;
            if (!Simulation.IsActive) { ApplyQueuedCharacter(); return; }
            accumulator += Time.deltaTime;
            float maxCatchUp = balance.maximumFrameCatchUp;
            if (accumulator > maxCatchUp) accumulator = maxCatchUp;
            while (accumulator >= balance.simulationStep && Simulation.IsActive)
            {
                Simulation.Step(balance.simulationStep);
                accumulator -= balance.simulationStep;
            }

            // Eventos podem ocorrer no meio de um golpe. Só persistimos depois do passo completo.
            if (saveRequested || saveTimer >= periodicSaveSeconds) SaveNow();
            if (!Simulation.IsActive) ApplyQueuedCharacter();
        }

        // Com a tentativa encerrada, a escolha agendada vai logo para o save; a tentativa encerrada não muda.
        private void ApplyQueuedCharacter()
        {
            if (QueuedCharacterId == null || IsSaveBlocked) return;
            string id = QueuedCharacterId;
            if (!CharacterProgression.TryEquip(Profile, id)) return;
            QueuedCharacterId = null;
            SaveNow();
            CombatEventRaised?.Invoke(new CombatEvent(CombatEventType.CharacterEquipped, text: id));
        }

        private void OnSimulationEvent(CombatEvent combatEvent)
        {
            if (combatEvent.Type == CombatEventType.CharacterLeveledUp ||
                combatEvent.Type == CombatEventType.CharacterUnlocked ||
                combatEvent.Type == CombatEventType.UpgradePurchased)
                bestCharacterCache = null;
            CombatEventRaised?.Invoke(combatEvent);
            if (combatEvent.Type == CombatEventType.EnemyDefeated ||
                combatEvent.Type == CombatEventType.CharacterExperienceAwarded ||
                combatEvent.Type == CombatEventType.CharacterLeveledUp ||
                combatEvent.Type == CombatEventType.CharacterUnlocked ||
                combatEvent.Type == CombatEventType.UpgradePurchased ||
                combatEvent.Type == CombatEventType.BossSpawned ||
                combatEvent.Type == CombatEventType.StageCleared ||
                combatEvent.Type == CombatEventType.PlayerDefeated)
                saveRequested = true;
        }

        private void OnApplicationPause(bool paused)
        {
            applicationPaused = paused;
            accumulator = 0f;
            if (paused) SaveNow();
        }

        private void OnApplicationQuit() => SaveNow();

        private void OnDestroy()
        {
            if (Simulation != null) Simulation.EventRaised -= OnSimulationEvent;
        }

        private void SaveNow()
        {
            bestCharacterCache = null; // toda compra, desbloqueio ou troca passa por aqui
            if (startupBlocked || saveRepository == null || Profile == null) return;
            try
            {
                if (Simulation != null && Simulation.IsActive) Simulation.Profile.ActiveRun = Simulation.CaptureRun();
                saveRepository.Save(Profile);
                LastSaveError = null;
                saveRequested = false;
            }
            catch (Exception exception)
            {
                if (!IsSaveBlocked) Debug.LogError("Não foi possível salvar o progresso. O combate foi pausado. " + exception.Message, this);
                LastSaveError = "NÃO FOI POSSÍVEL SALVAR — COMBATE PAUSADO. TENTANDO NOVAMENTE.";
                accumulator = 0f;
            }
            saveTimer = 0f;
        }

        public int GetUpgradeCost(UpgradeKind kind) => Economy.Upgrade(kind).Cost(EconomyProgression.Level(Profile, kind));
        public int GetAttackUpgradeCost() => GetUpgradeCost(UpgradeKind.Attack);
        public int GetHealthUpgradeCost() => GetUpgradeCost(UpgradeKind.Health);
        public void SetMenuPaused(bool paused)
        {
            menuPaused = paused;
            accumulator = 0f;
            if (paused) SaveNow();
        }

        /// <summary>Luta correndo na tela: sem pausa, menu ou tentativa encerrada.</summary>
        public bool IsFighting => IsReady && !applicationPaused && !menuPaused && Simulation != null && Simulation.IsActive;

        public void SetAutoAttackEnabled(bool enabled)
        {
            if (Simulation != null) Simulation.AutoAttackEnabled = enabled;
            PlayerPrefs.SetFloat(AutoAttackKey, enabled ? 1f : 0f);
            PlayerPrefs.Save();
        }

        public bool TryActivateSpecial()
            => IsReady && !applicationPaused && !menuPaused && Simulation != null && Simulation.TryActivateSpecial();

        public bool TryManualBasicAttack()
            => IsReady && !applicationPaused && !menuPaused && Simulation != null && Simulation.TryManualBasicAttack();

        public bool TryPurchaseUpgrade(UpgradeKind kind)
        {
            if (Simulation == null || !Simulation.IsActive || IsSaveBlocked || applicationPaused) return false;
            bool purchased = Simulation.TryPurchaseUpgrade(kind);
            if (purchased) SaveNow();
            return purchased;
        }

        public bool TryPurchaseUpgradeAtBase(UpgradeKind kind)
        {
            if (!IsReady || applicationPaused || Profile == null) return false;
            bool purchased = Simulation != null ? Simulation.TryPurchaseUpgradeAtBase(kind) :
                EconomyProgression.TryBuyUpgrade(Profile, Economy, characterExperienceRules[Profile.EquippedCharacterId], kind);
            if (purchased) SaveNow();
            return purchased;
        }

        public bool TryPurchasePower(string id)
        {
            if (!IsReady || applicationPaused || Profile == null) return false;
            bool bought = EconomyProgression.TryBuyPower(Profile, Economy, characterExperienceRules[Profile.EquippedCharacterId], id);
            if (bought) CommitEconomyChange("Poder melhorado");
            return bought;
        }

        public bool TryOpenChest(out ChestOpening opening)
        {
            opening = default;
            if (!IsReady || applicationPaused || Profile == null) return false;
            if (!EconomyProgression.TryOpenChest(Profile, Economy, out opening)) return false;
            CommitEconomyChange("Baú aberto"); return true;
        }

        public bool TryPurchaseCrystalChest(out ChestOpening opening)
        {
            opening = default;
            if (!IsReady || applicationPaused || Profile == null) return false;
            int cost = Economy.GoldPackCrystalCost;
            if (Profile.Crystals < cost) return false;
            var rewardProfile = new GameSaveData { Chests=1, Keys=1, LootRandomState=Profile.LootRandomState };
            EconomyProgression.RecordChestStage(rewardProfile, Math.Max(1,Profile.HighestClearedStage),1);
            if (!EconomyProgression.TryOpenChest(rewardProfile,Economy,out opening)) return false;
            if (opening.Gold > int.MaxValue-Profile.Gold || opening.Crystals > int.MaxValue-(Profile.Crystals-cost)) return false;
            Profile.Crystals = Profile.Crystals-cost+opening.Crystals;
            Profile.Gold += opening.Gold;
            Profile.LootRandomState = rewardProfile.LootRandomState;
            CommitEconomyChange("Caixa de suprimentos aberta");
            return true;
        }

        public bool TryPurchaseKey()
        {
            if (!IsReady || applicationPaused || Profile == null || !EconomyProgression.TryBuyKey(Profile, Economy)) return false;
            CommitEconomyChange("Chave comprada"); return true;
        }

        public bool TryPurchaseGoldPack()
        {
            if (!IsReady || applicationPaused || Profile == null || !EconomyProgression.TryBuyGoldPack(Profile, Economy)) return false;
            CommitEconomyChange("Reserva de ouro comprada"); return true;
        }

        private void CommitEconomyChange(string description)
        {
            SaveNow();
            CombatEventRaised?.Invoke(new CombatEvent(CombatEventType.EconomyChanged, text: description));
        }

        /// <summary>Ponto de entrada para futuras recompensas; só aceita personagens registradas e implementadas.</summary>
        public bool TryUnlockCharacter(string characterId)
        {
            if (!IsReady || applicationPaused || string.IsNullOrWhiteSpace(characterId) || !characterCatalog.ContainsKey(characterId)) return false;
            CharacterCombatData definition = CharacterCatalog.First(x => x.Id == characterId);
            if (definition.UnlockStage > Profile.HighestClearedStage) return false;
            bool unlocked = CharacterProgression.TryUnlock(Profile, characterId);
            if (unlocked) SaveNow();
            return unlocked;
        }

        /// <summary>Durante uma tentativa ativa, agenda a troca para a próxima fase ou reinício.</summary>
        public bool TryQueueCharacter(string characterId)
        {
            if (!IsReady || applicationPaused || Simulation == null || !Simulation.IsActive ||
                CharacterProgression.Find(Profile, characterId) == null) return false;
            QueuedCharacterId = characterId == Profile.EquippedCharacterId ? null : characterId;
            return true;
        }

        public bool TryEquipCharacter(string characterId)
        {
            if (!IsReady || applicationPaused || string.IsNullOrWhiteSpace(characterId) || !characterCatalog.ContainsKey(characterId)) return false;
            bool equipped = CharacterProgression.TryEquip(Profile, characterId);
            if (equipped)
            {
                QueuedCharacterId = null;
                SaveNow();
                CombatEventRaised?.Invoke(new CombatEvent(CombatEventType.CharacterEquipped, text: characterId));
            }
            return equipped;
        }
    }
}
