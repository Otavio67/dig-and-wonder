using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DigAndWonder
{
    /// <summary>
    /// Sequência da vitória: morte do inimigo, faixa, cartão da broca nova e fim da campanha.
    /// Só apresentação; o único efeito no jogo é equipar quando o jogador toca em EQUIPAR AGORA.
    /// </summary>
    public sealed partial class PrototypeGameUI
    {
        private enum FinaleStep { None, Death, Banner, Card, Ending }

        private const float FinaleCommonLimit = 1.8f, FinaleWatchdog = 20f, FinaleCardSeconds = 10f;
        private FinaleStep finaleStep;
        private BannerRequest finaleBanner;
        private float finaleWait, finaleElapsed, finaleCardLeft;
        private bool finaleBossStage, finaleEndingDue;
        private string finaleUnlockId;
        private RectTransform finaleCard, finaleScreen;
        private TextMeshProUGUI finaleLaterLabel;

        private string FinaleSeenKey => "dw.finaleSeen." + localPlayerId;

        /// <summary>Guarda a faixa da vitória; ela só aparece depois de a morte do inimigo ser vista.</summary>
        private void RequestCelebration(BannerRequest victory)
        {
            var run = driver.Simulation.Run;
            finaleBanner = victory;
            finaleBossStage = run.CampaignStage % 10 == 0;
            finaleEndingDue = !run.IsTraining && run.CampaignStage == driver.Economy.MaximumStage && !PlayerPrefs.HasKey(FinaleSeenKey);
            finaleWait = finaleBossStage ? 1.3f : .7f;
            finaleElapsed = 0f;
            finaleStep = FinaleStep.Death;
        }

        /// <summary>True enquanto uma comemoração segura o avanço.</summary>
        private bool UpdateCelebrations()
        {
            if (finaleStep == FinaleStep.None || driver.IsSaveBlocked) return false;
            // Fora da mina (outra aba ou menu aberto) tudo espera, inclusive as contagens.
            if (finaleStep != FinaleStep.Ending && (currentTab != "MINA" || topModal.gameObject.activeSelf ||
                helpPanel.gameObject.activeSelf || albumPanel.gameObject.activeSelf)) return true;
            finaleElapsed += Time.unscaledDeltaTime;
            if (finaleStep != FinaleStep.Ending && finaleElapsed > FinaleWatchdog)
            {
                ResetCelebrations();
                return false;
            }
            switch (finaleStep)
            {
                case FinaleStep.Death:
                    finaleWait -= Time.deltaTime;
                    if (finaleWait > 0f) return true;
                    EnqueueBanner(finaleBanner);
                    finaleStep = FinaleStep.Banner;
                    return true;
                case FinaleStep.Banner:
                    // Fase comum: a faixa termina sozinha sem segurar o avanço além do limite.
                    if (finaleUnlockId == null && !finaleEndingDue && !finaleBossStage && pendingDiscovery == 0 && finaleElapsed >= FinaleCommonLimit)
                    {
                        finaleStep = FinaleStep.None;
                        return false;
                    }
                    if (bannerBusy) return true;
                    if (finaleUnlockId != null && OpenUnlockCard()) return true;
                    finaleUnlockId = null;
                    if (finaleEndingDue) { OpenEnding(); return true; }
                    finaleStep = FinaleStep.None;
                    return false;
                case FinaleStep.Card:
                    finaleCardLeft -= Time.unscaledDeltaTime;
                    if (finaleCardLeft <= 0f) CloseUnlockCard();
                    else finaleLaterLabel.text = "DEPOIS (" + Mathf.CeilToInt(finaleCardLeft) + ")";
                    return true;
                default:
                    return true;
            }
        }

        private void ResetCelebrations()
        {
            finaleStep = FinaleStep.None;
            finaleUnlockId = null;
            finaleEndingDue = false;
            if (finaleCard != null) { finaleCard.gameObject.SetActive(false); Destroy(finaleCard.gameObject); finaleCard = null; }
            if (finaleScreen != null) { finaleScreen.gameObject.SetActive(false); Destroy(finaleScreen.gameObject); finaleScreen = null; }
            ClearBanners();
        }

        private static string FinalePower(double value)
            => value < 10000 ? value.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) : GameplayHudModel.Number(value);

        private RectTransform FinaleButton(Transform parent, string text, int size, float x0, float y0, float x1, float y1, UnityAction action, bool green)
        {
            RectTransform button = MakeArtActionButton(text, parent, text, size, x0, y0, x1, y1, action, green ? "skin_action" : "skin_tab");
            Image face = button.GetComponent<Image>();
            if (uiAssetSprites.ContainsKey(green ? "skin_action" : "skin_tab")) { face.type = Image.Type.Sliced; face.preserveAspect = false; }
            var label = (RectTransform)button.GetComponentInChildren<TextMeshProUGUI>().transform;
            label.anchorMin = new Vector2(.11f, .14f);
            label.anchorMax = new Vector2(.89f, .86f);
            return button;
        }

        private TextMeshProUGUI FinaleTitle(Transform parent, string text, int size, Color color, float x0, float y0, float x1, float y1)
        {
            TextMeshProUGUI label = MakeLabel("Finale title", parent, text, size, color, new Vector2(x0, y0), new Vector2(x1, y1), TextAlignmentOptions.Center);
            if (startFont != null) label.font = startFont;
            label.outlineWidth = .12f;
            label.outlineColor = Ink;
            return label;
        }

        private bool OpenUnlockCard()
        {
            string id = finaleUnlockId;
            CharacterCombatData drill = System.Array.Find(driver.CharacterCatalog, item => item.Id == id);
            if (drill == null || id == driver.Profile.EquippedCharacterId) return false;
            double power = driver.EstimatedPower(id);
            double difference = power - driver.EstimatedPower(driver.Profile.EquippedCharacterId);
            bool stronger = difference >= 0;

            finaleCard = MakeArtPanel("New drill card", worldPanel, new Color(.03f, .07f, .11f, .96f), "hud_panel", .06f, .12f, .94f, .72f);
            finaleCard.GetComponent<Image>().raycastTarget = true;
            Outline edge = finaleCard.gameObject.AddComponent<Outline>();
            edge.effectColor = Cyan;
            edge.effectDistance = new Vector2(4f, -4f);
            FinaleTitle(finaleCard, "NOVA BROCA!", 40, Cyan, .10f, .85f, .90f, .96f);
            Image art = MakeIconSprite(finaleCard, FindResourceSprite("Art/Drill/drill_pioneira", "idle_00"), .28f, .50f, .72f, .85f,
                new Color(drill.TintR, drill.TintG, drill.TintB));
            art.rectTransform.anchoredPosition = new Vector2(0f, -220f);
            art.rectTransform.DOAnchorPos(Vector2.zero, .28f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(art.gameObject);
            FinaleTitle(finaleCard, drill.DisplayName.ToUpperInvariant(), 44, Gold, .08f, .39f, .92f, .50f);
            MakeLabel("Drill power", finaleCard, "FORÇA " + FinalePower(power), 34, Cream, new Vector2(.08f, .31f), new Vector2(.92f, .39f), TextAlignmentOptions.Center);
            string note = stronger ? "+" + FinalePower(difference) + " sobre a broca atual" : "-" + FinalePower(-difference) + " que a atual. Fica mais forte com XP";
            MakeLabel("Drill difference", finaleCard, note, 26, stronger ? Mint : Cream, new Vector2(.07f, .22f), new Vector2(.93f, .30f), TextAlignmentOptions.Center);
            FinaleButton(finaleCard, "EQUIPAR AGORA", 28, .05f, .04f, .56f, .20f, () =>
            {
                if (!driver.TryEquipCharacter(id)) return;
                ApplyCharacterColors();
                CloseUnlockCard();
            }, stronger);
            finaleCardLeft = FinaleCardSeconds;
            RectTransform later = FinaleButton(finaleCard, "DEPOIS (10)", 28, .59f, .04f, .95f, .20f, CloseUnlockCard, !stronger);
            finaleLaterLabel = later.GetComponentInChildren<TextMeshProUGUI>();
            UiTypography.Normalize(finaleCard, hudFont, labelFont);
            UiPressFeedback.AttachAll(finaleCard);
            finaleCard.SetAsLastSibling();
            finaleCard.localScale = new Vector3(.92f, .92f, 1f);
            finaleCard.DOScale(1f, .2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(finaleCard.gameObject);
            finaleStep = FinaleStep.Card;
            return true;
        }

        private void CloseUnlockCard()
        {
            if (finaleCard != null) { finaleCard.gameObject.SetActive(false); Destroy(finaleCard.gameObject); finaleCard = null; }
            finaleUnlockId = null;
            if (finaleStep == FinaleStep.Card) finaleStep = FinaleStep.Banner;
        }

        private void OpenEnding()
        {
            finaleStep = FinaleStep.Ending;
            finaleEndingDue = false;
            PlayerPrefs.SetInt(FinaleSeenKey, 1);
            PlayerPrefs.Save();

            finaleScreen = MakeArtPanel("Campaign ending", combatRoot, Color.white, "menu_background", 0f, 0f, 1f, 1f);
            finaleScreen.GetComponent<Image>().raycastTarget = true;
            MakeArtPanel("Ending plaque", finaleScreen, Color.white, "stage_plate", .05f, .82f, .95f, .93f);
            TextMeshProUGUI title = FinaleTitle(finaleScreen, "CAMPANHA CONCLUÍDA!", 52, Gold, .14f, .84f, .86f, .91f);

            var owned = System.Array.FindAll(driver.CharacterCatalog, item => CharacterProgression.Find(driver.Profile, item.Id) != null);
            MakeArtPanel("Ending fleet plate", finaleScreen, new Color(.03f, .08f, .11f, .86f), "hud_panel", .03f, .53f, .97f, .81f);
            int perRow = owned.Length > 5 ? (owned.Length + 1) / 2 : Mathf.Max(1, owned.Length);
            int rows = owned.Length > perRow ? 2 : 1;
            float width = .90f / perRow, height = rows == 2 ? .135f : .22f;
            Sprite portrait = FindResourceSprite("Art/Drill/drill_pioneira", "idle_00");
            for (int i = 0; i < owned.Length; i++)
            {
                int column = i % perRow, row = i / perRow;
                // Cada fileira é centralizada; o quadro passa um pouco da célula para o ícone ficar maior.
                int inRow = Mathf.Min(perRow, owned.Length - row * perRow);
                float x = .5f + (column - inRow * .5f) * width, top = (rows == 2 ? .805f : .78f) - row * height;
                Image drill = MakeIconSprite(finaleScreen, portrait, x - width * .12f, top - height * 1.06f, x + width * 1.12f, top + height * .06f,
                    new Color(owned[i].TintR, owned[i].TintG, owned[i].TintB));
                drill.transform.localScale = Vector3.zero;
                drill.transform.DOScale(1f, .24f).SetDelay(i * .08f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(drill.gameObject);
            }

            GameSaveData profile = driver.Profile;
            string[] names = { "FASES VENCIDAS", "DESCOBERTAS", "BROCAS", "NÍVEL DA BROCA" };
            string[] values =
            {
                profile.HighestClearedStage.ToString(),
                profile.DiscoveryStages.Count + " / " + DiscoveryCatalog.Entries.Count,
                owned.Length.ToString(),
                driver.CurrentCharacterLevel.Level.ToString()
            };
            for (int i = 0; i < 4; i++)
            {
                float y = .45f - i * .075f;
                RectTransform stat = MakeArtPanel("Ending stat " + i, finaleScreen, new Color(.03f, .08f, .11f, .90f), "hud_panel", .10f, y, .90f, y + .065f);
                MakeLabel("Stat name", stat, names[i], 28, Gold, new Vector2(.08f, .15f), new Vector2(.66f, .85f), TextAlignmentOptions.Left);
                MakeLabel("Stat value", stat, values[i], 36, Cream, new Vector2(.66f, .12f), new Vector2(.92f, .88f), TextAlignmentOptions.Right);
            }

            FinaleButton(finaleScreen, "TREINAR", 28, .05f, .07f, .34f, .15f, () =>
            {
                CloseEnding();
                if (driver.TryStartTraining()) EnterGame(false);
            }, true);
            FinaleButton(finaleScreen, "VER ÁLBUM", 28, .355f, .07f, .645f, .15f, () => { CloseEnding(); OpenAlbum(); }, false);
            FinaleButton(finaleScreen, "FECHAR", 28, .66f, .07f, .95f, .15f, CloseEnding, false);
            UiTypography.Normalize(finaleScreen, hudFont, labelFont);
            // Depois da normalização, para o título poder encolher até caber dentro da moldura.
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.fontSizeMin = 24f;
            UiPressFeedback.AttachAll(finaleScreen);
            finaleScreen.SetAsLastSibling();
        }

        private void CloseEnding()
        {
            if (finaleScreen != null) { finaleScreen.gameObject.SetActive(false); Destroy(finaleScreen.gameObject); finaleScreen = null; }
            finaleStep = FinaleStep.None;
        }
    }
}
