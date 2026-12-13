using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using FindCucumber.Core;
using FindCucumber.Data;
using FindCucumber.UI;

namespace FindCucumber.Gameplay
{
    public class LevelController : MonoBehaviour
    {
        public static LevelController Instance { get; private set; }

        [Header("Scene References")]
        public CameraController2D cameraController;
        public ColorizeBackgroundController backgroundController;
        public HintController hintController;
        public GameplayHUD hud;
        public CardSelectionPopup cardSelectionPopup;
        public SettingsPopup settingsPopup;
        public VictoryPopup victoryPopup;
        public ExtraHintPopup extraHintPopup;
        public ToastBanner toastBanner;
        public TutorialController tutorialController;

        public LevelDefinition CurrentLevel { get; private set; }
        public List<string> ActiveSlotItemIds { get; private set; } = new List<string> { null, null, null };
        public int SelectedHintSlotIndex { get; private set; } = -1;

        public float HintCooldownRemaining =>
            _progress == null ? GameManager.HintCooldownSeconds : Mathf.Max(0f, GameManager.HintCooldownSeconds - _progress.levelElapsedSeconds);

        public bool IsHintCooldownDone => HintCooldownRemaining <= 0.01f;

        public int FreeHintsRemainingOnLevel =>
            _progress == null ? GameManager.FreeHintsPerLevel : Mathf.Max(0, GameManager.FreeHintsPerLevel - _progress.hintsUsedOnLevel);

        private readonly List<HiddenItemView> _allItems = new List<HiddenItemView>();
        private readonly Dictionary<string, ItemDefinition> _itemDefsById = new Dictionary<string, ItemDefinition>();
        private readonly Queue<float> _recentMissTimes = new Queue<float>();

        private LevelProgressData _progress;
        private Transform _itemsContainer;
        private int _pendingCardSlotIndex = -1;
        private float _dizzyUntilTime;
        private float _idleTime;
        private bool _isLevelFinished;
        private int _lastDisplayedCooldownSec = -1;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (GameManager.Instance == null)
            {
                Debug.LogError("[LevelController] GameManager missing! Open MainMenu scene or run Find Cucumber > 1. Build & Setup Entire Game.");
                return;
            }

            CurrentLevel = GameManager.Instance.CurrentLevel;
            if (CurrentLevel == null && GameManager.Instance.levels.Count > 0)
            {
                CurrentLevel = GameManager.Instance.levels[0];
            }

            if (CurrentLevel == null)
            {
                Debug.LogError("[LevelController] No LevelDefinition assigned.");
                return;
            }

            InitializeLevel();
        }

        private void OnDestroy()
        {
            if (cameraController != null)
            {
                cameraController.OnSceneTapped -= HandleSceneTapped;
            }
            LocalizationService.OnLanguageChanged -= RefreshHud;
        }

        private void Update()
        {
            if (_isLevelFinished || _progress == null) return;

            if (!cameraController.InputBlocked)
            {
                // Track elapsed gameplay time for the 60-second hint unlock cooldown
                if (_progress.levelElapsedSeconds < GameManager.HintCooldownSeconds + 1f)
                {
                    _progress.levelElapsedSeconds += Time.deltaTime;
                    int secLeft = Mathf.CeilToInt(HintCooldownRemaining);
                    if (secLeft != _lastDisplayedCooldownSec)
                    {
                        _lastDisplayedCooldownSec = secLeft;
                        hud?.RefreshHintState();
                    }
                }

                _idleTime += Time.deltaTime;
                if (hud != null)
                {
                    hud.SetHintButtonPulsing(IsHintCooldownDone && FreeHintsRemainingOnLevel > 0 && _idleTime >= 45f);
                }
            }
        }

        private void InitializeLevel()
        {
            _progress = SaveService.GetOrCreateLevelProgress(CurrentLevel.levelId);
            _isLevelFinished = false;
            _idleTime = 0f;
            _lastDisplayedCooldownSec = -1;

            if (AudioService.Instance != null)
            {
                AudioService.Instance.PlayMusic(CurrentLevel.musicClip);
            }

            backgroundController.Initialize(CurrentLevel.backgroundSprite, GameManager.Instance.backgroundColorizeMaterial);
            cameraController.ConfigureBounds(backgroundController.WorldBounds, CurrentLevel.maxZoom);
            cameraController.OnSceneTapped += HandleSceneTapped;
            LocalizationService.OnLanguageChanged += RefreshHud;

            hintController.Initialize(GameManager.Instance.uiHintRing);

            _itemsContainer = new GameObject("HiddenItems").transform;
            _allItems.Clear();
            _itemDefsById.Clear();

            foreach (var placement in CurrentLevel.placements)
            {
                if (placement == null || placement.item == null) continue;

                var itemGo = new GameObject($"Item_{placement.instanceId}");
                itemGo.transform.SetParent(_itemsContainer, false);
                var view = itemGo.AddComponent<HiddenItemView>();
                Vector3 worldPos = backgroundController.NormalizedToWorld(placement.normalizedPosition);
                view.Initialize(placement, worldPos, GameManager.Instance.itemColorizeMaterial);

                _allItems.Add(view);
                if (!_itemDefsById.ContainsKey(placement.item.id))
                {
                    _itemDefsById[placement.item.id] = placement.item;
                }

                if (_progress.foundInstanceIds.Contains(placement.instanceId))
                {
                    view.MarkFound(animate: false);
                    backgroundController.RevealAtNormalizedPoint(placement.normalizedPosition, 0.11f, animate: false);
                }
            }
            backgroundController.FlushMaskNow();

            InitializeActiveSlots();

            hud.Bind(this);
            cardSelectionPopup.HideImmediate();
            settingsPopup.HideImmediate();
            victoryPopup.HideImmediate();
            if (extraHintPopup != null) extraHintPopup.HideImmediate();

            RefreshHud();

            if (AreAllRegularItemsFound())
            {
                _isLevelFinished = true;
                backgroundController.PlayFullColorWave(0.1f);
            }

            if (CurrentLevel.levelIndex == 0 && !SaveService.Data.tutorialCompleted && tutorialController != null && !_isLevelFinished)
            {
                tutorialController.StartTutorial(this);
            }
        }

        private void InitializeActiveSlots()
        {
            ActiveSlotItemIds = new List<string> { null, null, null };
            var allRegularTypes = GetAllRegularItemTypeIds();

            bool hasSavedSlots = _progress.activeSlotItemIds != null && _progress.activeSlotItemIds.Count == 3 &&
                                 _progress.activeSlotItemIds.Any(id => !string.IsNullOrEmpty(id));

            if (hasSavedSlots)
            {
                for (int i = 0; i < 3; i++)
                {
                    string id = _progress.activeSlotItemIds[i];
                    if (!string.IsNullOrEmpty(id) && allRegularTypes.Contains(id) && GetRemainingCountForType(id) > 0)
                    {
                        ActiveSlotItemIds[i] = id;
                    }
                    else
                    {
                        ActiveSlotItemIds[i] = null;
                    }
                }
            }
            else
            {
                var available = allRegularTypes.Where(id => GetRemainingCountForType(id) > 0).ToList();
                Shuffle(available);
                for (int i = 0; i < 3 && i < available.Count; i++)
                {
                    ActiveSlotItemIds[i] = available[i];
                }
                SyncActiveSlotsToSave();
            }

            var unstarted = GetUnstartedPoolTypeIds();
            Shuffle(unstarted);
            int uIdx = 0;
            for (int i = 0; i < 3; i++)
            {
                if (string.IsNullOrEmpty(ActiveSlotItemIds[i]) && uIdx < unstarted.Count)
                {
                    ActiveSlotItemIds[i] = unstarted[uIdx++];
                }
            }
            SyncActiveSlotsToSave();
        }

        private void SyncActiveSlotsToSave()
        {
            _progress.activeSlotItemIds = new List<string>(ActiveSlotItemIds);
            SaveService.Save();
        }

        private List<string> GetAllRegularItemTypeIds()
        {
            return _allItems
                .Where(v => !v.IsCucumberKey)
                .Select(v => v.ItemId)
                .Distinct()
                .ToList();
        }

        private List<string> GetUnstartedPoolTypeIds()
        {
            return GetAllRegularItemTypeIds()
                .Where(id => !ActiveSlotItemIds.Contains(id) && GetRemainingCountForType(id) > 0)
                .ToList();
        }

        public int GetTotalCountForType(string itemId) => _allItems.Count(v => v.ItemId == itemId);
        public int GetFoundCountForType(string itemId) => _allItems.Count(v => v.ItemId == itemId && v.IsFound);
        public int GetRemainingCountForType(string itemId) => _allItems.Count(v => v.ItemId == itemId && !v.IsFound);

        public ItemDefinition GetItemDefinition(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && _itemDefsById.TryGetValue(itemId, out var def) ? def : null;
        }

        public int GetTotalRegularItems() => _allItems.Count(v => !v.IsCucumberKey);
        public int GetFoundRegularItems() => _allItems.Count(v => !v.IsCucumberKey && v.IsFound);
        public bool IsCucumberFoundOnLevel() => _progress != null && _progress.cucumberFound;

        private bool AreAllRegularItemsFound()
        {
            return _allItems.Where(v => !v.IsCucumberKey).All(v => v.IsFound);
        }

        public HiddenItemView GetFirstActiveUnfoundItem()
        {
            foreach (string id in ActiveSlotItemIds)
            {
                if (string.IsNullOrEmpty(id)) continue;
                var found = _allItems.FirstOrDefault(v => v.ItemId == id && !v.IsFound);
                if (found != null) return found;
            }
            return null;
        }

        public void SelectSlotForHint(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= 3) return;
            SelectedHintSlotIndex = (SelectedHintSlotIndex == slotIndex) ? -1 : slotIndex;
            AudioService.Instance?.PlayUiClick();
            RefreshHud();
        }

        private bool HandleSceneTapped(Vector2 screenPos)
        {
            if (_isLevelFinished || cameraController.InputBlocked) return false;
            if (Time.unscaledTime < _dizzyUntilTime) return false;

            Vector3 worldPoint = cameraController.Camera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 10f));
            worldPoint.z = 0f;

            float tapBufferRadius = Mathf.Clamp(cameraController.Camera.orthographicSize * 0.075f, 0.22f, 0.65f);

            HiddenItemView bestHit = null;
            float bestScore = float.MaxValue;

            foreach (var item in _allItems)
            {
                if (item.IsFound) continue;

                // Only items in the 3 active bottom slots OR the special Key Cucumber are clickable!
                bool isClickable = item.IsCucumberKey || ActiveSlotItemIds.Contains(item.ItemId);
                if (!isClickable) continue;

                var col = item.GetComponent<CircleCollider2D>();
                float itemWorldRadius = col != null ? col.radius * item.transform.lossyScale.x : 0.45f;
                float hitRadius = Mathf.Max(itemWorldRadius, tapBufferRadius);
                float dist = Vector2.Distance(worldPoint, item.transform.position);

                if (dist <= hitRadius)
                {
                    float score = dist - item.SortingOrder * 0.008f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestHit = item;
                    }
                }
            }

            if (bestHit != null)
            {
                OnItemFound(bestHit);
                return true;
            }
            else
            {
                OnMissTap();
                return false;
            }
        }

        private void OnItemFound(HiddenItemView item)
        {
            _idleTime = 0f;
            _recentMissTimes.Clear();

            item.MarkFound(animate: true, sparkleSprite: GameManager.Instance.iconStar);
            hintController.NotifyItemFound(item);

            Vector2 uv = backgroundController.WorldToNormalizedUV(item.transform.position);
            float splashRadius = item.IsCucumberKey ? 0.16f : 0.105f;
            backgroundController.RevealAtNormalizedPoint(uv, splashRadius, animate: true);

            if (!_progress.foundInstanceIds.Contains(item.InstanceId))
            {
                _progress.foundInstanceIds.Add(item.InstanceId);
            }

            tutorialController?.NotifyItemFound();

            if (item.IsCucumberKey)
            {
                _progress.cucumberFound = true;
                AudioService.Instance?.PlayCucumberUnlock();

                if (!string.IsNullOrEmpty(CurrentLevel.unlockTargetLevelId))
                {
                    SaveService.UnlockLevel(CurrentLevel.unlockTargetLevelId);
                    toastBanner.Show(LocalizationService.Get("cucumber_unlocked_toast"), 3.4f, isGold: true);
                }
                else
                {
                    toastBanner.Show(LocalizationService.Get("cucumber_found_final_toast"), 3.4f, isGold: true);
                }

                SaveService.Save();
                RefreshHud();
                return;
            }

            string typeId = item.ItemId;
            int remaining = GetRemainingCountForType(typeId);

            if (remaining > 0)
            {
                AudioService.Instance?.PlayItemFound();
                SaveService.Save();
                RefreshHud();
            }
            else
            {
                AudioService.Instance?.PlayCategoryComplete();
                if (!_progress.completedItemIds.Contains(typeId))
                {
                    _progress.completedItemIds.Add(typeId);
                }

                int slotIdx = ActiveSlotItemIds.IndexOf(typeId);
                if (slotIdx >= 0)
                {
                    ActiveSlotItemIds[slotIdx] = null;
                }
                if (SelectedHintSlotIndex == slotIdx)
                {
                    SelectedHintSlotIndex = -1;
                }

                SyncActiveSlotsToSave();
                RefreshHud();

                var def = GetItemDefinition(typeId);
                if (def != null)
                {
                    toastBanner.Show(LocalizationService.GetFormatted("category_done_toast", def.GetLocalizedName()), 1.9f);
                }

                var pool = GetUnstartedPoolTypeIds();
                if (pool.Count > 0 && slotIdx >= 0)
                {
                    _pendingCardSlotIndex = slotIdx;
                    Shuffle(pool);
                    var choices = pool.Take(3).Select(GetItemDefinition).Where(d => d != null).ToList();
                    StartCoroutine(OpenCardSelectionDelayed(choices, 0.50f));
                }
                else if (AreAllRegularItemsFound())
                {
                    StartCoroutine(TriggerLevelCompleteRoutine());
                }
            }
        }

        private IEnumerator OpenCardSelectionDelayed(List<ItemDefinition> choices, float delay)
        {
            cameraController.InputBlocked = true;
            yield return new WaitForSeconds(delay);
            cardSelectionPopup.Show(choices, OnCardChosen);
        }

        private void OnCardChosen(ItemDefinition chosen)
        {
            AudioService.Instance?.PlayCardSelect();

            if (_pendingCardSlotIndex >= 0 && _pendingCardSlotIndex < 3 && chosen != null)
            {
                ActiveSlotItemIds[_pendingCardSlotIndex] = chosen.id;
            }
            _pendingCardSlotIndex = -1;

            SyncActiveSlotsToSave();
            cardSelectionPopup.HideImmediate();
            cameraController.InputBlocked = false;
            RefreshHud();
        }

        private IEnumerator TriggerLevelCompleteRoutine()
        {
            _isLevelFinished = true;
            cameraController.InputBlocked = true;
            hintController.ClearHint();

            _progress.levelCompleted = true;
            SaveService.AddCoins(GameManager.LevelCompleteRewardCoins);

            if (!string.IsNullOrEmpty(CurrentLevel.unlockTargetLevelId))
            {
                SaveService.UnlockLevel(CurrentLevel.unlockTargetLevelId);
            }
            SaveService.Save();
            RefreshHud();

            AudioService.Instance?.PlayLevelComplete();
            cameraController.ZoomOutToOverview(0.8f);
            backgroundController.PlayFullColorWave(1.5f);

            yield return new WaitForSeconds(1.55f);

            victoryPopup.Show(GameManager.LevelCompleteRewardCoins);
        }

        private void OnMissTap()
        {
            AudioService.Instance?.PlayMiss();

            float now = Time.unscaledTime;
            _recentMissTimes.Enqueue(now);
            while (_recentMissTimes.Count > 0 && now - _recentMissTimes.Peek() > 3.0f)
            {
                _recentMissTimes.Dequeue();
            }

            if (_recentMissTimes.Count >= 8)
            {
                _recentMissTimes.Clear();
                _dizzyUntilTime = now + 1.5f;
                toastBanner.Show(LocalizationService.Get("spam_dizzy_toast"), 1.6f);
            }
        }

        public void OnHintButtonPressed()
        {
            if (_isLevelFinished || cameraController.InputBlocked) return;

            // Rule 6a: Hints unlock only after 1 minute from level start
            if (!IsHintCooldownDone)
            {
                AudioService.Instance?.PlayMiss();
                int secLeft = Mathf.CeilToInt(HintCooldownRemaining);
                toastBanner.Show(LocalizationService.GetFormatted("hint_cooldown_toast", secLeft), 2.0f);
                return;
            }

            // Rule 6b: Max 3 free hints per level
            if (FreeHintsRemainingOnLevel > 0)
            {
                if (ExecuteHintHighlight())
                {
                    _progress.hintsUsedOnLevel++;
                    SaveService.Save();
                    RefreshHud();
                }
                return;
            }

            // Rule 6c: After 3 free hints -> offer Buy for 50 coins or Watch Ad (unavailable stub)
            AudioService.Instance?.PlayUiClick();
            cameraController.InputBlocked = true;
            if (extraHintPopup != null)
            {
                extraHintPopup.Show(
                    onBuyWithCoins: () =>
                    {
                        if (SaveService.TrySpendCoins(GameManager.ExtraHintCostCoins))
                        {
                            AudioService.Instance?.PlayCoin();
                            extraHintPopup.HideImmediate();
                            cameraController.InputBlocked = false;
                            ExecuteHintHighlight();
                            RefreshHud();
                        }
                        else
                        {
                            AudioService.Instance?.PlayMiss();
                            toastBanner.Show(LocalizationService.GetFormatted("not_enough_coins", GameManager.ExtraHintCostCoins), 2.2f);
                        }
                    },
                    onWatchAdStub: () =>
                    {
                        AudioService.Instance?.PlayMiss();
                        toastBanner.Show(LocalizationService.Get("ad_not_available"), 2.2f);
                    },
                    onCancel: () =>
                    {
                        cameraController.InputBlocked = false;
                    });
            }
        }

        private bool ExecuteHintHighlight()
        {
            HiddenItemView target = null;

            if (SelectedHintSlotIndex >= 0 && SelectedHintSlotIndex < 3)
            {
                string preferredId = ActiveSlotItemIds[SelectedHintSlotIndex];
                if (!string.IsNullOrEmpty(preferredId))
                {
                    target = _allItems.FirstOrDefault(v => v.ItemId == preferredId && !v.IsFound);
                }
            }

            if (target == null)
            {
                var activeCandidates = _allItems
                    .Where(v => !v.IsFound && !v.IsCucumberKey && ActiveSlotItemIds.Contains(v.ItemId))
                    .ToList();

                if (activeCandidates.Count > 0)
                {
                    target = activeCandidates[Random.Range(0, activeCandidates.Count)];
                }
            }

            if (target == null) return false;

            _idleTime = 0f;
            AudioService.Instance?.PlayHint();
            hintController.ShowHintFor(target, cameraController);
            toastBanner.Show(LocalizationService.Get("hint_used_toast"), 2.2f);
            tutorialController?.NotifyHintUsed();
            return true;
        }

        public void OpenSettings()
        {
            AudioService.Instance?.PlayUiClick();
            cameraController.InputBlocked = true;
            settingsPopup.Show(inGameplay: true, onClosed: () =>
            {
                if (!cardSelectionPopup.IsVisible && !victoryPopup.IsVisible && (extraHintPopup == null || !extraHintPopup.IsVisible))
                {
                    cameraController.InputBlocked = false;
                }
            });
        }

        public void RestartCurrentLevel()
        {
            AudioService.Instance?.PlayUiClick();
            GameManager.Instance.LoadLevel(GameManager.Instance.CurrentLevelIndex, resetProgress: true);
        }

        public void RefreshHud()
        {
            if (hud != null)
            {
                hud.Refresh();
            }
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
