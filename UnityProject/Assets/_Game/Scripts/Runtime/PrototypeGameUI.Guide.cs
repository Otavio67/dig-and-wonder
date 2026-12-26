using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigAndWonder
{
    /// <summary>
    /// Orientação do HUD: mensagens temporárias, compra recomendada, treino, passagem de fase, avisos e cenário.
    /// Só apresentação; regras de combate, economia e save ficam fora daqui.
    /// </summary>
    public sealed partial class PrototypeGameUI
    {
        private const float GuideStatusSeconds = 2.2f, GuideStatusHintSeconds = 5f;
        private const float GuideStripHeight = 52f;
        private static readonly Color DarkCoral = new Color(.62f, .15f, .11f);
        private RectTransform guideStatusPlate;
        private bool guideStatusTall = true;
        private CanvasGroup guideStatusGroup;
        private float guideStatusRemaining, guideStatusAlpha;
        private bool guideStatusSticky;
        private string guideStatusText = "";
        private string guidePhaseHint = "";
        private int guideRunState = -1;

        private IdleCombatSimulation guideRenderedSim;

        private Image[] guideEnemyPlates;
        private int[] guideEnemyOrder;
        private bool guideBossWarning;

        private RectTransform guideBestBuyButton;
        private readonly System.Collections.Generic.Dictionary<UpgradeKind, GameObject> guideBestMarks =
            new System.Collections.Generic.Dictionary<UpgradeKind, GameObject>();
        private bool guideHasBest;
        private UpgradeKind guideBest;
        private long guideBestSignature = -1;
        private float guideScrollFrom, guideScrollTo, guideScrollTime = -1f;

        private float guideTrainingConfirm;
        private RectTransform guideCampaignButton;

        private float guideSceneryN, guideSceneryVelocity, guideSceneryDrift;
        private float guideShakePixels, guideShakeDuration, guideShakeRemaining;

        private CanvasGroup guideVeil;
        private int guideVeilPhase;
        private float guideVeilTime;

        private float guideAlbumOpenedAt;
        private bool guideAlbumAuto, guideAlbumFromSettings;
        private TextMeshProUGUI guideAlbumCloseLabel;
        private readonly Image[] guideDiscoveryIcons = new Image[2];

        private Image guidePortrait;
        private GameObject guideWorkshopDot, guideStoreDot;

        // ---------------- Ganchos do contrato ----------------

        private void OpenAlbumFromSettings()
        {
            CloseTopMenu();
            OpenAlbum();
            guideAlbumFromSettings = true;
        }

        /// <summary>Tremor horizontal e decrescente apenas do cenário; HUD e texto não se movem.</summary>
        private void PlaySceneryShake(float pixels, float seconds)
        {
            if (seconds <= 0f) return;
            guideShakePixels = pixels;
            guideShakeDuration = guideShakeRemaining = seconds;
        }

        // ---------------- Mensagens temporárias ----------------

        private void BuildStatusArea()
        {
            RectTransform group = Region("Status group", combatRoot, 0, 0, 1, 1);
            guideStatusGroup = group.gameObject.AddComponent<CanvasGroup>();
            guideStatusGroup.interactable = false;
            guideStatusGroup.blocksRaycasts = false;
            // Abaixo da barra do chefe e acima das unidades: não cobre o chão nem os pés.
            guideStatusPlate = MakeArtPanel("Status plate", group, new Color(.02f, .06f, .08f, .62f), "hud_panel", .16f, .740f, .84f, .784f);
            statusLabel = MakeLabel("Status", group, "", 26, Cream,
                new Vector2(0.18f, 0.760f), new Vector2(0.82f, 0.783f), TextAlignmentOptions.Center);
            combatLog = MakeLabel("Combat log", group, "", 20, Cream,
                new Vector2(0.18f, 0.741f), new Vector2(0.82f, 0.760f), TextAlignmentOptions.Center);
            statusLabel.outlineWidth = combatLog.outlineWidth = .2f;
            statusLabel.outlineColor = combatLog.outlineColor = Ink;
            guideStatusGroup.alpha = 0f;
        }

        /// <summary>Mensagem curta; <paramref name="seconds"/> menor ou igual a zero fixa (erro de salvamento e espera).</summary>
        private void ShowStatus(string title, string detail = "", float seconds = GuideStatusSeconds)
        {
            if (statusLabel == null) return;
            // O erro de salvamento não é encoberto por avisos comuns.
            if (driver != null && driver.IsSaveBlocked && seconds > 0f) return;
            statusLabel.text = title ?? "";
            combatLog.text = detail ?? "";
            guideStatusText = statusLabel.text;
            guideStatusSticky = seconds <= 0f;
            guideStatusRemaining = seconds;
        }

        private void ClearStatus()
        {
            if (statusLabel == null) return;
            statusLabel.text = combatLog.text = guideStatusText = "";
            guideStatusSticky = false;
            guideStatusRemaining = guideStatusAlpha = 0f;
            guideStatusGroup.alpha = 0f;
        }

        /// <summary>Duas linhas com detalhe; sem ele, título centralizado em placa de uma linha.</summary>
        private void LayoutStatus()
        {
            bool tall = !string.IsNullOrEmpty(combatLog.text);
            if (tall == guideStatusTall) return;
            guideStatusTall = tall;
            guideStatusPlate.anchorMin = new Vector2(.16f, tall ? .740f : .749f);
            guideStatusPlate.anchorMax = new Vector2(.84f, tall ? .784f : .775f);
            statusLabel.rectTransform.anchorMin = new Vector2(.18f, tall ? .760f : .7505f);
            statusLabel.rectTransform.anchorMax = new Vector2(.82f, tall ? .783f : .7735f);
        }

        private void UpdateStatus()
        {
            if (guideStatusGroup == null) return;
            LayoutStatus();
            // Texto escrito direto no rótulo segue a mesma validade curta.
            if (statusLabel.text != guideStatusText)
            {
                guideStatusText = statusLabel.text;
                guideStatusSticky = false;
                guideStatusRemaining = GuideStatusSeconds;
            }
            float step = Time.unscaledDeltaTime;
            if (!guideStatusSticky) guideStatusRemaining = Mathf.Max(0f, guideStatusRemaining - step);
            // O cartão de broca nova ocupa a mesma altura da placa.
            bool covered = bannerBusy || finaleStep == FinaleStep.Card;
            bool visible = (guideStatusSticky || guideStatusRemaining > 0f && !covered) &&
                (!string.IsNullOrEmpty(statusLabel.text) || !string.IsNullOrEmpty(combatLog.text));
            guideStatusAlpha = Mathf.Clamp01(guideStatusAlpha + (visible ? step / .12f : -step / .2f));
            // A faixa de momento tem prioridade: a placa some na hora, sem cruzar com ela.
            guideStatusGroup.alpha = covered && !guideStatusSticky ? 0f : guideStatusAlpha;
        }

        /// <summary>Mensagens de vitória, derrota e salvamento: uma vez por mudança de estado.</summary>
        private void RefreshRunState(IdleCombatSimulation sim)
        {
            int state = driver.IsSaveBlocked ? 3 : sim.Run.IsPlayerDefeated ? 1 : sim.Run.IsStageCleared ? 2 : 0;
            if (state == guideRunState) return;
            bool recovered = guideRunState == 3;
            guideRunState = state;
            if (state == 3) ShowStatus(driver.LastSaveError, "", 0f);
            else if (recovered)
            {
                guideStatusSticky = false;
                ShowStatus("PROGRESSO SALVO — COMBATE RETOMADO");
            }
            else if (state == 1 && currentTab == "MINA") ShowStatus(GameplayHudModel.DefeatAdvice(sim), "", GuideStatusHintSeconds);
            else if (state == 1) guideRunState = -1;
            else if (state == 2)
            {
                if (driver.CanContinueCampaign)
                    ShowStatus(string.IsNullOrEmpty(lastCharacterReward) ? "Fase concluída!" : lastCharacterReward + " LIBERADA!", "Próxima fase...");
                else ShowStatus(sim.Run.IsTraining ? "TREINO CONCLUÍDO!" : "CAMPANHA CONCLUÍDA!",
                    sim.Run.IsTraining ? "Progresso da campanha preservado." : "Confira seu álbum e suas brocas.", GuideStatusHintSeconds);
            }
        }

        // ---------------- Aviso de ataque ----------------

        private void BuildEnemyPlate(int slot, float left)
        {
            if (guideEnemyPlates == null) { guideEnemyPlates = new Image[5]; guideEnemyOrder = new int[5]; }
            // Placa lisa, sem moldura: o tamanho acompanha o texto.
            RectTransform plate = MakePanel("Enemy warning plate " + slot, worldPanel, Ink,
                new Vector2(left, .57f), new Vector2(left, .57f), Vector2.zero, Vector2.zero);
            guideEnemyPlates[slot] = plate.GetComponent<Image>();
            guideEnemyPlates[slot].raycastTarget = false;
            plate.gameObject.SetActive(false);
        }

        private void ApplyEnemyWarning(int slot, bool windingUp)
        {
            TextMeshProUGUI label = enemyHealth[slot];
            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.fontSize = windingUp ? 24 : 20;
            label.color = Cream;
            guideEnemyPlates[slot].color = windingUp ? DarkCoral : Ink;
        }

        /// <summary>Depois de posicionar todos: separa rótulos vizinhos em duas alturas e acomoda as placas.</summary>
        private void LayoutEnemyWarnings()
        {
            for (int i = 0; i < enemyIds.Length; i++)
            {
                bool shown = enemyIds[i] != 0 && enemyHealth[i].gameObject.activeSelf && !string.IsNullOrEmpty(enemyHealth[i].text);
                guideEnemyPlates[i].gameObject.SetActive(shown);
                if (!shown) continue;
                RectTransform label = enemyHealth[i].rectTransform;
                if ((guideEnemyOrder[i] & 1) == 1)
                {
                    float center = (label.anchorMin.x + label.anchorMax.x) * .5f;
                    float width = label.anchorMax.x - label.anchorMin.x;
                    for (int j = 0; j < enemyIds.Length; j++)
                    {
                        if (j == i || enemyIds[j] == 0 || !enemyHealth[j].gameObject.activeSelf || string.IsNullOrEmpty(enemyHealth[j].text)) continue;
                        RectTransform other = enemyHealth[j].rectTransform;
                        if (Mathf.Abs((other.anchorMin.x + other.anchorMax.x) * .5f - center) >= width) continue;
                        label.anchorMin = new Vector2(label.anchorMin.x, label.anchorMin.y + .035f);
                        label.anchorMax = new Vector2(label.anchorMax.x, label.anchorMax.y + .035f);
                        break;
                    }
                }
                RectTransform plate = guideEnemyPlates[i].rectTransform;
                plate.anchorMin = plate.anchorMax = new Vector2((label.anchorMin.x + label.anchorMax.x) * .5f, (label.anchorMin.y + label.anchorMax.y) * .5f);
                plate.sizeDelta = new Vector2(enemyHealth[i].preferredWidth + 28f, 34f);
                plate.anchoredPosition = label.anchoredPosition;
            }
        }

        private void UpdateBossWarning()
        {
            if (!guideBossWarning || bossBarFill == null) return;
            // Alternância suave com período de 0,5 s.
            bossBarFill.color = Color.Lerp(Coral, Cream, .5f - .5f * Mathf.Cos(Time.time * 4f * Mathf.PI));
        }

        // ---------------- Compra recomendada ----------------

        private void DecorateUpgradeRow(UpgradeKind kind, RectTransform row)
        {
            RectTransform mark = Region("Best buy mark", row, 0, 0, 1, 1);
            BestBuyEdge(mark, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero);
            BestBuyEdge(mark, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 4));
            BestBuyEdge(mark, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(4, 0));
            BestBuyEdge(mark, new Vector2(1, 0), Vector2.one, new Vector2(-4, 0), Vector2.zero);
            RectTransform tag = MakePanel("Best buy tag", mark, Gold, new Vector2(.475f, .66f), new Vector2(.658f, .92f), Vector2.zero, Vector2.zero);
            tag.GetComponent<Image>().raycastTarget = false;
            TextMeshProUGUI label = MakeLabel("Best buy text", tag, "MELHOR COMPRA", 18, Ink, new Vector2(.03f, .05f), new Vector2(.97f, .95f), TextAlignmentOptions.Center);
            if (startFont != null) label.font = startFont;
            label.outlineWidth = 0f;
            mark.gameObject.SetActive(false);
            guideBestMarks[kind] = mark.gameObject;
        }

        private void BestBuyEdge(RectTransform parent, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
            => MakePanel("Best buy edge", parent, Gold, min, max, offsetMin, offsetMax).GetComponent<Image>().raycastTarget = false;

        private void BuildBestBuyButton()
        {
            // Faixa no rodapé da lista; a área rolável encolhe enquanto ela existe.
            guideBestBuyButton = MakeButton("Show best buy", menuPanel, "VER MELHOR COMPRA", 24, 0f, .02f, .962f, .02f, ScrollToBestBuy, new Color(.05f, .12f, .17f, 1f));
            guideBestBuyButton.GetComponentInChildren<TextMeshProUGUI>().color = Gold;
            guideBestBuyButton.offsetMax = new Vector2(0f, GuideStripHeight);
            guideBestBuyButton.gameObject.SetActive(false);
        }

        private float UpgradeHiddenHeight() => upgradeScroll.content.rect.height - upgradeScroll.viewport.rect.height;

        private float UpgradeScrolled() => (1f - upgradeScroll.verticalNormalizedPosition) * Mathf.Max(0f, UpgradeHiddenHeight());

        private void SetUpgradeScrolled(float pixels)
        {
            float hidden = UpgradeHiddenHeight();
            if (hidden > 0f) upgradeScroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(pixels / hidden);
        }

        private void SetBestBuyStrip(bool show)
        {
            if (guideBestBuyButton.gameObject.activeSelf == show) return;
            float scrolled = UpgradeScrolled();
            guideBestBuyButton.gameObject.SetActive(show);
            upgradeScroll.viewport.offsetMin = new Vector2(0f, show ? GuideStripHeight : 0f);
            // A lista fica na mesma posição, em pixels, com a área maior ou menor.
            SetUpgradeScrolled(scrolled);
        }

        /// <summary>Só recalcula quando ouro, níveis ou nível da broca mudam.</summary>
        private void RefreshBestBuy(IdleCombatSimulation sim)
        {
            long signature = sim.Profile.Gold;
            foreach (UpgradeKind kind in GameplayHudModel.UpgradeOrder) signature = signature * 131 + EconomyProgression.Level(sim.Profile, kind);
            signature = signature * 131 + driver.CurrentCharacterLevel.Level;
            if (signature == guideBestSignature) return;
            guideBestSignature = signature;
            guideHasBest = GameplayHudModel.TryRecommendUpgrade(sim.Profile, driver.Economy, out guideBest);
            foreach (System.Collections.Generic.KeyValuePair<UpgradeKind, GameObject> item in guideBestMarks)
            {
                bool best = guideHasBest && item.Key == guideBest;
                item.Value.SetActive(best);
                // O título cede espaço à etiqueta na linha recomendada.
                RectTransform title = (RectTransform)item.Value.transform.parent.Find("Upgrade title");
                if (title != null) title.anchorMax = new Vector2(best ? .468f : .655f, .90f);
            }
        }

        /// <summary>Posição da linha recomendada dentro do conteúdo rolável (linhas de 160 com espaço de 8).</summary>
        private float BestBuyRowTop() => Array.IndexOf(GameplayHudModel.UpgradeOrder, guideBest) * 168f;

        private void UpdateBestBuyButton()
        {
            if (guideBestBuyButton == null || upgradeScroll == null) return;
            if (guideScrollTime >= 0f)
            {
                guideScrollTime += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(guideScrollTime / .2f);
                SetUpgradeScrolled(guideScrollFrom + (guideScrollTo - guideScrollFrom) * t * (2f - t));
                if (t >= 1f) guideScrollTime = -1f;
            }
            bool show = false;
            if (guideHasBest && upgradeRowsRoot.gameObject.activeSelf)
            {
                // Mede pela área inteira, para a própria faixa não mudar a decisão.
                float full = upgradeScroll.viewport.rect.height + (guideBestBuyButton.gameObject.activeSelf ? GuideStripHeight : 0f);
                float scrolled = UpgradeScrolled();
                float middle = BestBuyRowTop() + 80f;
                show = upgradeScroll.content.rect.height - full > 1f && (BestBuyRowTop() + 12f < scrolled || middle > scrolled + full);
            }
            SetBestBuyStrip(show);
        }

        private void ScrollToBestBuy()
        {
            if (!guideHasBest || UpgradeHiddenHeight() <= 0f) return;
            upgradeScroll.StopMovement();
            guideScrollFrom = UpgradeScrolled();
            guideScrollTo = Mathf.Min(BestBuyRowTop(), UpgradeHiddenHeight());
            guideScrollTime = 0f;
        }

        // ---------------- Treino ----------------

        private void OnTrainingPressed()
        {
            if (driver.Profile == null || driver.Profile.HighestClearedStage < 1) return;
            if (driver.Simulation != null && driver.Simulation.IsActive && guideTrainingConfirm <= 0f)
            {
                guideTrainingConfirm = 3f;
                SetTrainingButtonText("SAIR DA FASE E TREINAR?");
                return;
            }
            ResetTrainingConfirm();
            if (driver.TrySwitchToTraining(trainingStage)) { currentTab = "MINA"; EnterGame(false); }
            else ShowStatus("NÃO FOI POSSÍVEL INICIAR O TREINO");
        }

        private void ReturnToCampaignFromTraining()
        {
            if (driver.TrySwitchToCampaign()) { currentTab = "MINA"; EnterGame(false); }
            else ShowStatus("NÃO FOI POSSÍVEL VOLTAR À CAMPANHA");
        }

        private void SetTrainingButtonText(string text)
        {
            TextMeshProUGUI label = trainingButton.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = text;
        }

        private void ResetTrainingConfirm()
        {
            guideTrainingConfirm = 0f;
            SetTrainingButtonText("INICIAR TREINO");
        }

        private void UpdateTrainingConfirm()
        {
            if (guideTrainingConfirm <= 0f) return;
            guideTrainingConfirm -= Time.unscaledDeltaTime;
            if (guideTrainingConfirm <= 0f || currentTab != "MODOS") ResetTrainingConfirm();
        }

        /// <summary>Seta de fase: um passo por toque e repetição ao segurar.</summary>
        private RectTransform MakeTrainingArrow(string name, string text, float left, float right, int direction)
        {
            UiPressFeedback hold = null;
            RectTransform arrow = MakeButton(name, trainingPicker, text, 40, left, 0, right, 1,
                () => { if (hold == null || !hold.HeldRepeat) ChangeTraining(direction); }, Steel);
            hold = arrow.gameObject.AddComponent<UiPressFeedback>();
            hold.HoldRepeat = () => ChangeTraining(direction);
            return arrow;
        }

        private void BuildCampaignButton(RectTransform missionPanel)
        {
            guideCampaignButton = MakeArtActionButton("Back to campaign", missionPanel, "CAMPANHA", 24, 0.71f, 0.08f, 0.975f, 0.92f,
                ReturnToCampaignFromTraining, "hud_panel");
            guideCampaignButton.GetComponent<Image>().color = new Color(.13f, .49f, .42f);
            guideCampaignButton.gameObject.SetActive(false);
        }

        // ---------------- Cenário ----------------

        private void ResetScenery()
        {
            guideSceneryN = driver.Simulation == null ? 0f : SceneryStart(driver.Simulation.Run.CampaignStage);
            guideSceneryVelocity = guideSceneryDrift = 0f;
            guideShakeRemaining = 0f;
        }

        private static float SceneryStart(int stage) => ((stage - 1) % 5) / 4f * .45f;

        private void AdvanceScenery()
        {
            IdleCombatSimulation sim = driver.Simulation;
            bool bossStage = sim.Run.CampaignStage % 10 == 0;
            float progress = bossStage ? (sim.Run.BossSpawned || sim.Run.WavesSpawned > 0 ? .35f : 0f)
                : sim.StageWaveCount > 0 ? Mathf.Clamp01((float)sim.Run.WavesSpawned / sim.StageWaveCount) : 0f;
            float target = SceneryStart(sim.Run.CampaignStage) + .5f * progress;
            guideSceneryN = Mathf.SmoothDamp(guideSceneryN, target, ref guideSceneryVelocity, 1.4f, float.PositiveInfinity, Time.deltaTime);
            if (!bossStage) guideSceneryDrift = Mathf.Clamp01(guideSceneryDrift + .004f * Time.deltaTime);
        }

        private void ApplyScenery()
        {
            if (sceneryTiles[0] == null || worldPanel == null) return;
            RectTransform tile = sceneryTiles[0].rectTransform;
            float slack = Mathf.Max(0f, (tile.rect.width * 1.06f - worldPanel.rect.width) * .5f - 4f);
            float x = slack * (1f - 2f * Mathf.Clamp01(guideSceneryN + guideSceneryDrift));
            if (guideShakeRemaining > 0f)
            {
                guideShakeRemaining = Mathf.Max(0f, guideShakeRemaining - Time.deltaTime);
                x += Mathf.Sin(guideShakeRemaining * 70f) * guideShakePixels * (guideShakeRemaining / guideShakeDuration);
                x = Mathf.Clamp(x, -slack, slack);
            }
            tile.anchoredPosition = new Vector2(x, 0);
        }

        private static Color ChapterTint(int chapter)
        {
            switch (chapter)
            {
                case 4: return new Color(1f, .86f, .70f);
                case 5: return new Color(.80f, 1f, .92f);
                case 6: return new Color(.80f, .88f, 1f);
                case 7: return new Color(.72f, .80f, 1f);
                case 8: return new Color(1f, .82f, .78f);
                case 9: return new Color(1f, .84f, .74f);
                case 10: return new Color(1f, .74f, .84f);
                default: return Color.white;
            }
        }

        // ---------------- Passagem de fase ----------------

        private void BuildVeil()
        {
            RectTransform veil = MakePanel("Stage veil", worldPanel, Ink, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            veil.GetComponent<Image>().raycastTarget = false;
            guideVeil = veil.gameObject.AddComponent<CanvasGroup>();
            guideVeil.blocksRaycasts = false;
            guideVeil.interactable = false;
            veil.gameObject.SetActive(false);
        }

        private void ResetVeil()
        {
            guideVeilPhase = 0;
            guideVeilTime = 0f;
            if (guideVeil != null) guideVeil.gameObject.SetActive(false);
        }

        private void BeginStageTransition()
        {
            if (guideVeilPhase != 0) return;
            guideVeilPhase = 1;
            guideVeilTime = 0f;
            guideVeil.alpha = 0f;
            guideVeil.gameObject.SetActive(true);
            guideVeil.transform.SetAsLastSibling();
        }

        private void UpdateStageTransition()
        {
            if (guideVeilPhase == 0) return;
            guideVeilTime += Time.deltaTime;
            if (guideVeilPhase == 1)
            {
                guideVeil.alpha = Mathf.Clamp01(guideVeilTime / .18f);
                if (guideVeilTime < .18f) return;
                if (currentTab == "MINA" && !helpPanel.gameObject.activeSelf && !topModal.gameObject.activeSelf && driver.TryContinueCampaign())
                {
                    string reward = lastCharacterReward;
                    EnterGame(false);
                    ShowStatus(string.IsNullOrEmpty(reward) ? "Nova fase — a mineração continua!" : reward + " LIBERADA! CONFIRA A OFICINA.",
                        guidePhaseHint, guidePhaseHint.Length > 0 ? GuideStatusHintSeconds : GuideStatusSeconds);
                    guideVeil.gameObject.SetActive(true);
                    guideVeil.transform.SetAsLastSibling();
                    guideVeil.alpha = 1f;
                }
                // Se a troca não aconteceu, o véu reabre e o avanço é tentado de novo depois.
                nextStageTimer = 0f;
                guideVeilPhase = 2;
                guideVeilTime = 0f;
                return;
            }
            guideVeil.alpha = 1f - Mathf.Clamp01(guideVeilTime / .24f);
            if (guideVeilTime >= .24f) ResetVeil();
        }

        // ---------------- Álbum ----------------

        private void StartAlbumCountdown(bool automatic)
        {
            guideAlbumFromSettings = false;
            guideAlbumAuto = automatic;
            guideAlbumOpenedAt = Time.unscaledTime;
            if (guideAlbumCloseLabel != null) guideAlbumCloseLabel.text = automatic ? "CONTINUAR (8)" : "CONTINUAR";
        }

        private void UpdateAlbumCountdown()
        {
            if (!guideAlbumAuto || !albumPanel.gameObject.activeSelf) return;
            // Qualquer toque reinicia a espera.
            float left = 8f - (Time.unscaledTime - Mathf.Max(guideAlbumOpenedAt, UiPressFeedback.LastPressTime));
            if (left <= 0f) { CloseAlbum(); return; }
            guideAlbumCloseLabel.text = "CONTINUAR (" + Mathf.CeilToInt(left) + ")";
        }

        private void CloseAlbum()
        {
            guideAlbumAuto = false;
            albumPanel.gameObject.SetActive(false);
            SelectTab("MINA");
            if (!guideAlbumFromSettings) return;
            guideAlbumFromSettings = false;
            OpenTopMenu("configuracoes");
        }

        // ---------------- Avisos nas abas ----------------

        private GameObject MakeTabDot(string tab)
        {
            if (!tabButtonImages.TryGetValue(tab, out Image face)) return null;
            Image dot = MakeIconSprite(face.transform, SpriteFor("power_round"), 1f, 1f, 1f, 1f, Gold);
            RectTransform rect = dot.rectTransform;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-10f, -8f);
            rect.sizeDelta = new Vector2(22f, 22f);
            dot.gameObject.SetActive(false);
            return dot.gameObject;
        }

        private void RefreshTabDots()
        {
            if (guideWorkshopDot != null) guideWorkshopDot.SetActive(driver.HasBetterCharacter);
            if (guideStoreDot != null) guideStoreDot.SetActive(driver.Profile.Chests > 0 && driver.Profile.Keys > 0);
        }
    }
}
