using System;
using System.Collections.Generic;
using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Button = UnityEngine.UI.Button;
using Image = UnityEngine.UI.Image;
using AspectRatioFitter = UnityEngine.UI.AspectRatioFitter;

namespace DigAndWonder
{
    /// <summary>
    /// Apresentação da personagem na oficina. Consulta dados e encaminha compras ao driver;
    /// não controla o combate nem cria atributos, XP ou equipamentos no perfil.
    /// </summary>
    public sealed partial class CharacterWorkshopView : MonoBehaviour
    {
        private static readonly Color Petroleum = new Color(27f / 255, 38f / 255, 59f / 255);
        private static readonly Color Teal = new Color(30f / 255, 111f / 255, 92f / 255);
        private static readonly Color Gold = new Color(1f, 183f / 255, 3f / 255);
        private static readonly Color Cyan = new Color(0f, 245f / 255, 212f / 255);
        private static readonly Color Coral = new Color(1f, 89f / 255, 94f / 255);
        private static readonly Color Cream = new Color(1f, 248f / 255, 231f / 255);
        private static readonly Color Steel = new Color(0.33f, 0.44f, 0.51f);
        private static readonly Color Dim = new Color(0.66f, 0.74f, 0.76f);
        private static readonly Color Mint = new Color(0.36f, 0.86f, 0.68f);
        private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");

        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private readonly List<TMP_FontAsset> ownedFonts = new List<TMP_FontAsset>();
        private readonly RectTransform[] panes = new RectTransform[5];
        private readonly Image[] tabFaces = new Image[5];
        private readonly RectTransform[] tabVisuals = new RectTransform[5];
        private AutoBattleDriver driver;
        private CombatBalanceDefinition balance;
        private RectTransform root;
        private TMP_FontAsset titleFont;
        private TMP_FontAsset bodyFont;
        private TextMeshProUGUI wallet;
        private TextMeshProUGUI crystalWallet;
        private readonly Image[] powerIcons = new Image[2];
        private static readonly string[] PowerIcons = { "attack", "core", "shield", "bolt" };
        private TextMeshProUGUI experienceLabel;
        private TextMeshProUGUI characterName;
        private TextMeshProUGUI attackValue;
        private TextMeshProUGUI healthValue;
        private PriceTag attackPrice;
        private PriceTag healthPrice;
        private TextMeshProUGUI status;
        private TextMeshProUGUI lockSummary;
        private Image experienceFill;
        private Image attackFace;
        private Image healthFace;
        private Image attackIcon, healthIcon;
        private TextMeshProUGUI sectionTitle;
        private readonly Image[] treasureFaces = new Image[3];
        private Button attackButton;
        private Button healthButton;
        private int selectedTab;
        private bool initialized;
        private bool dirty;
        private bool lastReady;
        private int upgradePage;
        private int powerPage;
        private readonly TextMeshProUGUI[] powerValues = new TextMeshProUGUI[2];
        private readonly PriceTag[] powerPrices = new PriceTag[2];
        private readonly Button[] powerButtons = new Button[2];
        private readonly Image[] powerFaces = new Image[2];
        private readonly Button[] treasureButtons = new Button[3];
        private readonly TextMeshProUGUI[] treasurePrices = new TextMeshProUGUI[3];
        private TextMeshProUGUI upgradePageLabel, powerPageLabel, treasureSummary;
        private TextMeshProUGUI moduleValue;
        private readonly Image[] passiveFaces = new Image[3];
        private readonly Image[] passiveLocks = new Image[3];
        private Image showcaseImage;
        private TextMeshProUGUI showcaseFallback;
        private DrillSpriteSheetPlayer2D showcaseFrames;
        private Image garageImage;
        private int garageIndex;
        private TextMeshProUGUI garagePage, garageDetails, garageDescription, garagePrice;
        private Image garageFace;
        private Button garageEquip;
        private const float MessageSeconds = 3f;
        private const float CoinSize = 30f;
        private float statusUntil;
        private bool statusShowsSaveError;

        /// <summary>Botão de compra em duas linhas: ação em cima, moeda e preço embaixo.</summary>
        private sealed class PriceTag
        {
            public TextMeshProUGUI Title, Price;
            public Image Coin;
        }

        public void Initialize(RectTransform parent, AutoBattleDriver battleDriver, Action returnToHub)
        {
            if (initialized) return;
            initialized = true;
            root = parent;
            driver = battleDriver;
            balance = Resources.Load<CombatBalanceDefinition>("Data/CombatBalance");
            titleFont = LoadFont("TitanOne-Regular", 0.17f);
            bodyFont = LoadFont("DWRounded-ExtraBold", 0.055f);
            root.GetComponent<Image>().color = Petroleum;
            UiTypography.DisableSyntheticBold(titleFont);
            UiTypography.DisableSyntheticBold(bodyFont);
            BuildBackdrop();
            Build(returnToHub);
            UiTypography.Normalize(root, bodyFont, null);
            FitLabels();
            UiPressFeedback.AttachAll(root);
            driver.CombatEventRaised += OnCombatEvent;
            Refresh();
        }

        // A normalização sobe o tamanho mínimo; textos dentro de arte precisam poder encolher um pouco mais.
        private void FitLabels()
        {
            foreach (PriceTag tag in new[] { attackPrice, healthPrice, powerPrices[0], powerPrices[1] })
            {
                tag.Title.fontSizeMin = 20f;
                tag.Price.fontSizeMin = 20f;
            }
            foreach (TextMeshProUGUI label in treasurePrices) label.fontSizeMin = 20f;
            garagePrice.fontSizeMin = 20f;
            garageDetails.fontSizeMin = 18f;
            garageDescription.fontSizeMin = 18f;
            characterName.fontSizeMin = 18f;
        }

        private static void MaxSize(TextMeshProUGUI label, float size)
        {
            label.fontSize = size;
            label.fontSizeMax = size;
        }

        private PriceTag BuildPriceTag(Image face, TextMeshProUGUI title)
        {
            MaxSize(title, 22f);
            var tag = new PriceTag { Title = title, Coin = Icon(face.transform, "coin", 0.5f, 0.36f, 0.5f, 0.36f) };
            tag.Coin.rectTransform.sizeDelta = new Vector2(CoinSize, CoinSize);
            tag.Price = Label(face.transform, "", 28, Gold, 0.12f, 0.22f, 0.88f, 0.50f, true);
            tag.Price.textWrappingMode = TextWrappingModes.NoWrap;
            tag.Price.margin = new Vector4(CoinSize + 6f, 0f, 0f, 0f);
            return tag;
        }

        private static void SetPrice(PriceTag tag, string title, int? cost)
        {
            tag.Title.text = title;
            tag.Title.rectTransform.anchorMin = new Vector2(0.12f, cost.HasValue ? 0.50f : 0.22f);
            tag.Title.rectTransform.anchorMax = new Vector2(0.88f, cost.HasValue ? 0.76f : 0.78f);
            tag.Coin.gameObject.SetActive(cost.HasValue);
            tag.Price.gameObject.SetActive(cost.HasValue);
            if (!cost.HasValue) return;
            tag.Price.text = GameplayHudModel.Number(cost.Value);
            // Moeda encostada no número; o conjunto fica centrado no botão.
            tag.Price.ForceMeshUpdate(true);
            tag.Coin.rectTransform.anchoredPosition = new Vector2(-tag.Price.GetRenderedValues(true).x * 0.5f, 0f);
        }

        private TMP_FontAsset LoadFont(string name, float outline)
        {
            Font source = Resources.Load<Font>("Fonts/Workshop/" + name);
            if (source == null) return null; // TMP conserva sua fonte padrão se a importação estiver pendente.
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 64, 8, GlyphRenderMode.SDFAA, 1024, 1024);
            if (font == null) return null;
            font.material.SetFloat("_OutlineWidth", outline);
            font.material.SetColor("_OutlineColor", new Color(0.035f, 0.06f, 0.085f));
            font.material.EnableKeyword("OUTLINE_ON");
            if (outline > 0.1f)
            {
                font.material.EnableKeyword("UNDERLAY_ON");
                font.material.SetColor("_UnderlayColor", new Color(0.025f, 0.04f, 0.06f));
                font.material.SetFloat("_UnderlayOffsetY", -0.3f);
                font.material.SetFloat("_UnderlaySoftness", 0f);
            }
            font.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 ÁÀÂÃÉÊÍÓÔÕÚÜÇáàâãéêíóôõúüç.,:/+%!?—•-()");
            ownedFonts.Add(font);
            return font;
        }

        private void Build(Action returnToHub)
        {
            // Todas as regiões usam a área segura já calculada pelo bootstrap (1080 x 1920 de referência).
            // Placa de título e botão de fechar iguais aos dos menus ilustrados (loja, perfil).
            RectTransform header = Region("Workshop sign", root, 0.04f, 0.922f, 0.82f, 0.988f);
            Image headerArt = header.gameObject.AddComponent<Image>();
            headerArt.sprite = StagePlate();
            headerArt.raycastTarget = false;
            if (headerArt.sprite == null) { headerArt.sprite = SpriteFor("plate"); headerArt.type = Image.Type.Sliced; headerArt.color = Steel; }
            sectionTitle = Label(header, "OFICINA", 56, Gold, 0.14f, 0.16f, 0.86f, 0.86f, true);
            ButtonAt(root, "Close workshop", "", Coral, 0.845f, 0.918f, 0.975f, 0.99f, returnToHub,
                out TextMeshProUGUI ignoredCloseLabel, out Image closeFace);
            Icon(closeFace.transform, "close", 0.3f, 0.3f, 0.7f, 0.7f);
            characterName = Label(root, "BROCA PIONEIRA", 32, Cream, 0.045f, 0.877f, 0.63f, 0.910f, true, TextAlignmentOptions.Left);
            characterName.textWrappingMode = TextWrappingModes.NoWrap;
            // Carteira em duas pílulas com ícone dedicado (moeda e cristal), sem palavras "ouro/cristais".
            RectTransform goldPill = Plate("Gold pill", root, Steel, 0.64f, 0.876f, 0.80f, 0.912f);
            Icon(goldPill, "coin", 0.03f, 0.08f, 0.30f, 0.92f);
            wallet = Label(goldPill, "0", 26, Gold, 0.32f, 0.08f, 0.94f, 0.92f, true, TextAlignmentOptions.Center);
            RectTransform crystalPill = Plate("Crystal pill", root, Steel, 0.81f, 0.876f, 0.96f, 0.912f);
            Icon(crystalPill, "crystal", 0.03f, 0.08f, 0.30f, 0.92f);
            crystalWallet = Label(crystalPill, "0", 26, Cyan, 0.32f, 0.08f, 0.94f, 0.92f, true, TextAlignmentOptions.Center);

            BuildShowcase();
            RectTransform experienceTrack = Plate("Character XP track", root, Teal, 0.04f, 0.561f, 0.96f, 0.602f);
            RectTransform track = Plate("Energy tube", experienceTrack, Petroleum, 0.04f, 0.25f, 0.96f, 0.78f);
            experienceFill = Plate("Experience fill", track, Cyan, 0f, 0f, 0f, 1f).GetComponent<Image>();
            experienceLabel = Label(experienceTrack, "NÍVEL 0", 30, Cream, 0.07f, 0.03f, 0.93f, 0.98f, true);

            BuildModules();
            for (int i = 0; i < panes.Length; i++)
                panes[i] = Region("Workshop tab " + i, root, 0.04f, 0.218f, 0.96f, 0.464f);
            BuildUpgradeRows();
            BuildPowerRows();
            BuildTreasury();
            BuildGarage();
            BuildArsenalGrid();
            lockSummary = Label(root, "Novas melhorias em preparação", 22, Dim, 0.05f, 0.193f, 0.95f, 0.217f, false);
            // Faixa escura atrás da mensagem de status: legível sobre o fundo ilustrado.
            Plate("Status plate", root, Steel, 0.04f, 0.116f, 0.62f, 0.192f);
            status = Label(root, "", 26, Cream,
                0.04f, 0.116f, 0.62f, 0.192f, false, TextAlignmentOptions.Left);
            status.rectTransform.offsetMin = new Vector2(24f, 8f);
            status.rectTransform.offsetMax = new Vector2(-24f, -8f);
            ButtonAt(root, "Return from workshop", "VOLTAR", Cyan, 0.64f, 0.116f, 0.96f, 0.191f, returnToHub,
                out TextMeshProUGUI ignoredBackLabel, out Image ignoredBackFace);
            BuildNavigation();
        }

        private void BuildShowcase()
        {
            RectTransform chamber = Plate("Character showcase", root, new Color(.10f, .21f, .27f), 0.035f, 0.607f, 0.965f, 0.875f);
            Label(chamber, "SISTEMAS DA BROCA", 21, Dim, .25f, .88f, .75f, .98f, false);
            // O pedestal e a broca são independentes; não se anima a posição lógica da unidade.
            Icon(chamber, "pedestal", 0.195f, 0.025f, 0.805f, 0.36f);
            TextMeshProUGUI fallback = Label(chamber, "PIONEIRA", 22, Cyan, 0.29f, 0.28f, 0.71f, 0.79f, true);
            showcaseFallback = fallback;
            RectTransform drill = Region("Drill Visual", fallback.transform, -0.19f, -0.2f, 1.19f, 1.2f);
            showcaseImage = drill.gameObject.AddComponent<Image>();
            showcaseFrames = drill.gameObject.AddComponent<DrillSpriteSheetPlayer2D>();
            // Idle discreto. O pedestal permanece fixo para transmitir contato com o chão.
            drill.gameObject.AddComponent<ProceduralAnimator2D>();
            Slot(chamber, "BROCA", "hud_drill", 0.015f, 0.53f, 0.22f, 0.97f,
                "BROCA: o dano vem da melhoria ATAQUE e da broca escolhida em BROCAS.");
            Slot(chamber, "CHASSI", "chassis", 0.015f, 0.06f, 0.22f, 0.50f,
                "CHASSI: sua vida vem da melhoria Blindagem. Troca de peças ainda não existe.");
            Slot(chamber, "MOTOR", "motor", 0.78f, 0.53f, 0.985f, 0.97f,
                "MOTOR: sua velocidade vem da melhoria CADÊNCIA. Troca de motor ainda não existe.");
            Slot(chamber, "NÚCLEO", "core", 0.78f, 0.06f, 0.985f, 0.50f,
                "NÚCLEO: o golpe especial vem da melhoria ESPECIAL. Troca de núcleo ainda não existe.");
        }

        private void Slot(RectTransform parent, string title, string icon, float x0, float y0, float x1, float y1, string message)
        {
            RectTransform region = Region(title + " slot", parent, x0, y0, x1, y1);
            Label(region, title, 26, Cream, 0f, 0.78f, 1f, 1f, true);
            Image frame = Icon(region, "slot", 0.04f, 0.04f, 0.96f, 0.79f);
            frame.color = new Color(.44f, .64f, .65f);
            Icon(region, icon, 0.09f, 0.11f, 0.91f, 0.74f);
            Icon(region, "lock", 0.75f, 0.05f, 0.94f, 0.24f);
            frame.raycastTarget = true;
            Button button = region.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            button.onClick.AddListener(() => SetStatus(message));
        }

        private void BuildModules()
        {
            RectTransform cartridge = Plate("Combat cartridge", root, Steel, 0.04f, 0.473f, 0.96f, 0.553f);
            Label(cartridge, "MÓDULO DE COMBATE", 22, Cream, 0.035f, 0.7f, 0.56f, 0.96f, true, TextAlignmentOptions.Left);
            Label(cartridge, "PASSIVOS", 22, Cream, 0.62f, 0.7f, 0.965f, 0.96f, true);
            RectTransform module = Plate("Pioneer module", cartridge, Teal, 0.025f, 0.10f, 0.16f, 0.68f);
            Icon(module, "special", 0.12f, 0.07f, 0.88f, 0.93f);
            string specialText = balance != null && balance.specialAbility != null
                ? balance.specialAbility.hitCount + " impactos\n" + Number(balance.specialAbility.damage) + " de dano base"
                : "Pioneira\nDados indisponíveis";
            moduleValue = Label(cartridge, specialText, 28, Cream, 0.18f, 0.12f, 0.58f, 0.69f, false, TextAlignmentOptions.Left);
            string[] passiveIcons = { "shield", "repair", "bolt" };
            for (int i = 0; i < passiveIcons.Length; i++)
            {
                float left = 0.63f + i * 0.112f;
                RectTransform passive = Plate("Locked passive " + i, cartridge, Petroleum, left, 0.1f, left + 0.1f, 0.68f);
                Image art = Icon(passive, passiveIcons[i], 0.05f, 0.05f, 0.95f, 0.95f);
                art.color = Dim;
                passiveFaces[i] = art;
                passiveLocks[i] = Icon(passive, "lock", 0.53f, -0.02f, 1.02f, 0.47f);
            }
        }

        private void BuildUpgradeRows()
        {
            BuildPager(panes[4], () => { upgradePage = (upgradePage + 3) % 4; Refresh(); },
                () => { upgradePage = (upgradePage + 1) % 4; Refresh(); }, false, out upgradePageLabel);
            RectTransform attack = Plate("Attack row", panes[4], Steel, 0f, 0.37f, 1f, 0.73f);
            attackIcon = Icon(attack, "attack", 0.025f, 0.13f, 0.17f, 0.87f);
            attackValue = Label(attack, "ATQ", 27, Cream, 0.19f, 0.04f, 0.57f, 0.96f, false, TextAlignmentOptions.Left);
            attackButton = ButtonAt(attack, "Upgrade attack", "TURBINAR", Gold, 0.60f, 0.14f, 0.97f, 0.86f,
                () => Purchase(VisibleUpgrade(0).Kind, attackValue), out TextMeshProUGUI attackTitle, out attackFace);
            attackPrice = BuildPriceTag(attackFace, attackTitle);
            RectTransform health = Plate("Health row", panes[4], Steel, 0f, 0.005f, 1f, 0.365f);
            healthIcon = Icon(health, "health", 0.025f, 0.13f, 0.17f, 0.87f);
            healthValue = Label(health, "VIDA", 27, Cream, 0.19f, 0.04f, 0.57f, 0.96f, false, TextAlignmentOptions.Left);
            healthButton = ButtonAt(health, "Upgrade health", "TURBINAR", Gold, 0.60f, 0.14f, 0.97f, 0.86f,
                () => { if (VisibleUpgrade(1) != null) Purchase(VisibleUpgrade(1).Kind, healthValue); }, out TextMeshProUGUI healthTitle, out healthFace);
            healthPrice = BuildPriceTag(healthFace, healthTitle);
        }

        private void BuildPager(RectTransform parent, Action previous, Action next, bool atTop, out TextMeshProUGUI label)
        {
            float y = atTop ? 1f : 0.875f;
            float above = atTop ? 0f : 36f;
            // Setas compactas: antes eram blocos verdes altos que dominavam a página.
            Button left = ButtonAt(parent, "Previous page", "<", Teal, 0, y, 0.17f, y, previous, out TextMeshProUGUI ignored, out Image face);
            label = Label(parent, "1 / 4", 28, Cream, 0.19f, y, 0.81f, y, true);
            Button right = ButtonAt(parent, "Next page", ">", Teal, 0.83f, y, 1, y, next, out ignored, out face);
            // Altura fixa: proporcional à página, as setas viravam blocos grandes em telas altas.
            foreach (RectTransform rect in new[] { (RectTransform)left.transform, label.rectTransform, (RectTransform)right.transform })
            {
                rect.offsetMin = new Vector2(0f, above - 72f);
                rect.offsetMax = new Vector2(0f, above);
            }
        }

        private EconomyUpgradeRule VisibleUpgrade(int row)
        {
            int index = upgradePage * 2 + row;
            return driver.Economy != null && index < driver.Economy.Upgrades.Length ? driver.Economy.Upgrades[index] : null;
        }

        private void BuildPowerRows()
        {
            BuildPager(panes[1], () => { powerPage = 1 - powerPage; Refresh(); },
                () => { powerPage = 1 - powerPage; Refresh(); }, true, out powerPageLabel);
            // As duas linhas ocupam toda a página abaixo das setas.
            RectTransform list = Region("Power list", panes[1], 0f, 0f, 1f, 1f);
            list.offsetMax = new Vector2(0f, -PagerSpace);
            for (int row = 0; row < 2; row++)
            {
                int index = row;
                float bottom = row == 0 ? 0.508f : 0f;
                RectTransform panel = Plate("Power row " + row, list, Steel, 0, bottom, 1, bottom + 0.492f);
                // Ícone do poder em moldura própria: a linha deixa de ser só texto.
                RectTransform badge = Plate("Power badge " + row, panel, new Color(.05f, .11f, .15f), 0.115f, 0.68f, 0.115f, 0.68f);
                badge.sizeDelta = new Vector2(160f, 160f);
                powerIcons[row] = Icon(badge, "attack", 0.06f, 0.06f, 0.94f, 0.94f);
                powerValues[row] = Label(panel, "PODER", 32, Cream, 0.22f, 0.42f, 0.96f, 0.94f, false, TextAlignmentOptions.Left);
                powerButtons[row] = ButtonAt(panel, "Buy power " + row, "APRENDER", Gold, 0.22f, 0.09f, 0.78f, 0.36f,
                    () => BuyPower(index), out TextMeshProUGUI title, out powerFaces[row]);
                powerPrices[row] = BuildPriceTag(powerFaces[row], title);
            }
        }

        private void BuyPower(int row)
        {
            AttackPowerRule power = driver.Economy.Powers[powerPage * 2 + row];
            string equipped = driver.Profile.EquippedCharacterId;
            double before = driver.EstimatedPower(equipped);
            bool bought = driver.TryPurchasePower(power.Id);
            Refresh();
            SetStatus(bought ? Gain(before, power.Name, EconomyProgression.PowerRank(driver.Profile, equipped, power.Id))
                : "Requer nível de broca, ouro ou nível de poder disponível.");
            if (bought) Celebrate(powerValues[row]);
        }

        private void BuildTreasury()
        {
            RectTransform plate = Plate("Treasury", panes[2], Steel, 0, 0.01f, 1, 1);
            treasureSummary = Label(plate, "TESOURO", 27, Cream, 0.035f, 0.64f, 0.965f, 0.97f, false);
            Action[] actions = { OpenChest, BuyKey, BuyGold };
            // Cada ação ganha uma vitrine com arte (baú, chave, ouro) acima do botão, como cartões de loja.
            string[] art = { "nav_chests", "key", "coin" };
            string[] captions = { "BAÚ", "CHAVE", "OURO" };
            for (int i = 0; i < 3; i++)
            {
                float left = 0.025f + i * 0.325f;
                RectTransform showcase = Plate("Treasury showcase " + i, plate, new Color(.05f, .11f, .15f), left, 0.32f, left + 0.3f, 0.62f);
                Icon(showcase, art[i], 0.18f, 0.26f, 0.82f, 0.94f);
                Label(showcase, captions[i], 26, Gold, 0.05f, 0.03f, 0.95f, 0.25f, true);
                treasureButtons[i] = ButtonAt(plate, "Treasury action " + i, "", i == 0 ? Gold : Teal,
                    left, 0.08f, left + 0.3f, 0.30f, actions[i], out treasurePrices[i], out Image face);
                MaxSize(treasurePrices[i], 25f);
                treasureFaces[i] = face;
            }
        }

        private void OpenChest()
        {
            bool opened = driver.TryOpenChest(out ChestOpening reward);
            if (opened) GameAudio.Play(GameSound.Bau);
            Refresh();
            SetStatus(opened ? reward.Rarity + ": +" + reward.Gold + " ouro, +" + reward.Crystals + " cristais." : "Você precisa de um baú e uma chave.");
        }

        private void BuyKey()
        {
            bool bought = driver.TryPurchaseKey(); Refresh();
            SetStatus(bought ? "Chave comprada e salva." : "Cristais insuficientes.");
        }

        private void BuyGold()
        {
            bool bought = driver.TryPurchaseGoldPack(); Refresh();
            SetStatus(bought ? "Reserva de ouro recebida e salva." : "Cristais insuficientes ou carteira cheia.");
        }

        private void BuildNavigation()
        {
            RectTransform tread = ArtRegion("Navigation tread", root, "tread", Petroleum, 0.015f, 0.018f, 0.985f, 0.112f);
            string[] names = { "OFICINA", "PODERES", "MELHORIAS", "BROCAS" };
            string[] icons = { "repair", "bolt", "attack", "hud_drill" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i == 2 ? 4 : i;
                float left = 0.025f + i * 0.245f;
                Button button = ButtonAt(tread, "Tab " + names[i], "", Teal, left, 0.10f, left + 0.235f, 0.96f,
                    () => { SelectTab(index); Refresh(); }, out TextMeshProUGUI ignoredLabel, out Image face);
                tabFaces[index] = face;
                tabVisuals[index] = (RectTransform)button.transform;
                Icon(face.transform, icons[i], 0.30f, 0.44f, 0.70f, 0.86f);
                Label(face.transform, names[i], 24, Cream, 0.12f, 0.17f, 0.88f, 0.40f, true);
            }
            SelectTab(0);
        }

        private void BuildGarage()
        {
            RectTransform pane = panes[3];
            BuildPager(pane, () => BrowseGarage(-1), () => BrowseGarage(1), true, out garagePage);
            // Cartão mais alto: nome, nível e descrição não encostam mais na borda superior.
            RectTransform body = Plate("Drill catalog", pane, Steel, 0, 0.555f, 1, 1f);
            body.offsetMax = new Vector2(0f, -PagerSpace);
            RectTransform art = Region("Catalog Visual", body, 0.02f, 0.34f, 0.42f, 0.97f);
            garageImage = art.gameObject.AddComponent<Image>();
            art.gameObject.AddComponent<DrillSpriteSheetPlayer2D>();
            garageDetails = Label(body, "BROCAS", 32, Cream, 0.44f, 0.62f, 0.97f, 0.95f, false, TextAlignmentOptions.Left);
            garageDescription = Label(body, "", 26, Cream, 0.44f, 0.35f, 0.97f, 0.60f, false, TextAlignmentOptions.Left);
            garageEquip = ButtonAt(body, "Equip character", "EQUIPAR", Teal, 0.04f, 0.04f, 0.96f, 0.30f,
                EquipGarageCharacter, out garagePrice, out garageFace);
            MaxSize(garagePrice, 28f);
        }

        private void BrowseGarage(int offset)
        {
            if (driver.CharacterCatalog.Length < 1) return;
            garageIndex = (garageIndex + offset + driver.CharacterCatalog.Length) % driver.CharacterCatalog.Length;
            ShowDefaultStatus();
            Refresh();
        }

        private void EquipGarageCharacter()
        {
            CharacterCombatData definition = driver.CharacterCatalog[garageIndex];
            bool cancelling = driver.QueuedCharacterId != null && definition.Id == driver.Profile.EquippedCharacterId;
            double before = driver.EstimatedPower(driver.QueuedCharacterId ?? driver.Profile.EquippedCharacterId);
            bool queued = driver.TryQueueCharacter(definition.Id);
            bool equipped = !queued && driver.TryEquipCharacter(definition.Id);
            Refresh();
            string change = " Força: " + Force(before) + " para " + Force(driver.EstimatedPower(definition.Id)) + ".";
            SetStatus(cancelling && (queued || equipped) ? "Troca cancelada. " + definition.DisplayName + " continua em campo."
                : queued ? definition.DisplayName + " entra na próxima fase." + change
                : equipped ? definition.DisplayName + " equipada." + change
                : "Vença a fase indicada para liberar esta broca.");
            if (queued || equipped)
            {
                Celebrate(garageDetails);
                Hop(garageImage.rectTransform);
            }
        }

        private void SelectTab(int index)
        {
            selectedTab = index;
            ApplyPageLayout(index);
            sectionTitle.text = new[] { "OFICINA", "PODERES", "TESOURO", "BROCAS", "MELHORIAS" }[index];
            for (int i = 0; i < panes.Length; i++)
            {
                // A aba Oficina reaproveita o espaço livre sob o módulo de combate para as melhorias.
                panes[i].gameObject.SetActive(i == index || (index == 0 && i == 4));
                if (tabFaces[i] != null) Paint(tabFaces[i], i == index ? Cyan : Steel);
                if (tabVisuals[i] != null) tabVisuals[i].anchoredPosition = new Vector2(0f, i == index ? 5f : 0f);
            }
            if (lockSummary != null)
                lockSummary.gameObject.SetActive(index == 0);
            if (index == 3) SelectDrillToShow();
            ShowDefaultStatus();
        }

        // A página abre no que interessa decidir: a agendada, a melhor possuída ou a que está em campo.
        private void SelectDrillToShow()
        {
            if (driver.Profile == null) return;
            string target = driver.QueuedCharacterId ?? (driver.HasBetterCharacter ? driver.BestCharacterId : driver.Profile.EquippedCharacterId);
            for (int i = 0; i < driver.CharacterCatalog.Length; i++)
                if (driver.CharacterCatalog[i].Id == target) { garageIndex = i; break; }
        }

        private void ShowDefaultStatus()
        {
            statusUntil = 0f;
            statusShowsSaveError = driver.IsSaveBlocked;
            status.text = statusShowsSaveError ? driver.LastSaveError
                : selectedTab == 1 ? "Cada broca tem seus próprios poderes."
                : selectedTab == 2 ? "Cada baú pede uma chave."
                : selectedTab == 3 ? "Força compara vida e dano."
                : "Melhorias valem para todas as brocas.";
        }

        private void SetStatus(string message)
        {
            ShowDefaultStatus();
            if (statusShowsSaveError) return;
            status.text = message;
            statusUntil = Time.unscaledTime + MessageSeconds;
        }

        private void Purchase(UpgradeKind kind, TextMeshProUGUI value)
        {
            double before = driver.EstimatedPower(driver.Profile.EquippedCharacterId);
            bool purchased = driver.TryPurchaseUpgradeAtBase(kind);
            Refresh();
            SetStatus(purchased ? Gain(before, driver.Economy.Upgrade(kind).Name, EconomyProgression.Level(driver.Profile, kind))
                : "Ouro insuficiente ou melhoria no máximo.");
            if (purchased) Celebrate(value);
        }

        // Mostra a força quando ela muda; especial e autorreparo não entram nela e mostram o nível.
        private string Gain(double before, string name, int level)
        {
            double after = driver.EstimatedPower(driver.Profile.EquippedCharacterId);
            return after > before ? "Força subiu: " + Force(before) + " para " + Force(after) + "."
                : name + " subiu para o nível " + level + ".";
        }

        private static string Force(double value) => value < 1000000 ? value.ToString("N0", Portuguese) : GameplayHudModel.Number(value);

        private void Celebrate(TextMeshProUGUI value)
        {
            Transform target = value.transform;
            target.DOKill();
            target.localScale = Vector3.one;
            target.DOScale(1.12f, 0.08f).SetLoops(2, LoopType.Yoyo).SetUpdate(true).SetLink(target.gameObject);
            Hop(showcaseFallback.rectTransform);
        }

        private static void Hop(RectTransform target)
        {
            target.DOKill();
            target.anchoredPosition = Vector2.zero;
            target.DOAnchorPosY(8f, 0.11f).SetLoops(2, LoopType.Yoyo).SetUpdate(true).SetLink(target.gameObject);
        }

        public void ShowPower(int index)
        {
            powerPage = Math.Max(0, Math.Min(1, index / 2));
            Show(1);
        }

        public void Show(int tab = -1)
        {
            root.gameObject.SetActive(true);
            SelectTab(tab >= 0 && tab < panes.Length ? tab : 0);
            Refresh();
        }

        private void OnCombatEvent(CombatEvent combatEvent) => dirty = true;
        private void Update()
        {
            if (driver.IsSaveBlocked)
            {
                statusShowsSaveError = true;
                statusUntil = 0f;
                status.text = driver.LastSaveError;
            }
            else if (statusShowsSaveError || statusUntil > 0f && Time.unscaledTime >= statusUntil) ShowDefaultStatus();
            // O evento pode ocorrer no meio da simulação; consulta só depois que o passo terminou.
            if (!dirty && lastReady == driver.IsReady) return;
            dirty = false;
            Refresh();
        }

        private void Refresh()
        {
            GameSaveData profile = driver.Profile;
            if (profile == null)
            {
                attackButton.interactable = false;
                healthButton.interactable = false;
                foreach (Button button in powerButtons) if (button != null) button.interactable = false;
                foreach (Button button in treasureButtons) if (button != null) button.interactable = false;
                if (garageEquip != null) garageEquip.interactable = false;
                status.text = "Não foi possível carregar o progresso. Dados preservados.";
                return;
            }
            lastReady = driver.IsReady;
            wallet.text = GameplayHudModel.Number(profile.Gold);
            crystalWallet.text = GameplayHudModel.Number(profile.Crystals);
            CharacterLevelState level = driver.CurrentCharacterLevel;
            CharacterDefinition definition = driver.EquippedCharacterDefinition;
            characterName.text = definition != null ? definition.displayName.ToUpperInvariant() : "PERSONAGEM INDISPONÍVEL";
            CharacterCombatData queuedDrill = Array.Find(driver.CharacterCatalog, x => x.Id == driver.QueuedCharacterId);
            if (queuedDrill != null) characterName.text += "  •  PRÓXIMA: " + ShortName(queuedDrill);
            experienceLabel.text = "NÍVEL " + level.Level + (level.IsMaximum ? "  •  MÁXIMO" :
                "  •  XP " + level.ExperienceInLevel + " / " + level.ExperienceToNextLevel);
            experienceFill.rectTransform.anchorMax = new Vector2(level.IsMaximum ? 1f : level.ExperienceToNextLevel > 0
                ? (float)level.ExperienceInLevel / level.ExperienceToNextLevel : 0f, 1f);
            if (driver.Economy == null) return;
            CharacterCombatData equippedCharacter = driver.EquippedCharacter;
            if (equippedCharacter != null)
            {
                showcaseImage.color = CharacterColor(equippedCharacter);
                showcaseFallback.text = showcaseFrames.IsReady ? string.Empty : equippedCharacter.DisplayName;
            }
            if (driver.CharacterCatalog.Length > 0)
            {
                CharacterCombatData option = driver.CharacterCatalog[garageIndex % driver.CharacterCatalog.Length];
                CharacterProgressData progress = CharacterProgression.Find(profile, option.Id);
                bool owns = progress != null;
                bool selected = profile.EquippedCharacterId == option.Id;
                bool queuedOption = driver.QueuedCharacterId == option.Id;
                bool keep = selected && driver.QueuedCharacterId != null;
                bool active = driver.Simulation != null && driver.Simulation.IsActive;
                garagePage.text = "BROCAS " + (garageIndex + 1) + " / " + driver.CharacterCatalog.Length;
                garageImage.color = CharacterColor(option);
                double force = driver.EstimatedPower(option.Id);
                garageDetails.text = option.DisplayName + "\n<size=80%>" +
                    (owns ? "NÍVEL " + CharacterProgression.GetLevel(progress, option.Experience).Level + " • FORÇA " + Force(force)
                        : "VENÇA A FASE " + option.UnlockStage + " • FORÇA A PARTIR DE " + Force(force)) +
                    "\n" + Comparison(option, force) + "</size>";
                garageDescription.text = option.Description;
                garagePrice.text = !owns ? "BLOQUEADA • FASE " + option.UnlockStage : queuedOption ? "ENTRA NA PRÓXIMA FASE"
                    : keep ? "MANTER ESTA" : selected ? "EQUIPADA" : active ? "USAR NA PRÓXIMA FASE" : "EQUIPAR";
                garagePrice.color = queuedOption ? Gold : Cream;
                garageEquip.interactable = driver.IsReady && owns && !queuedOption && (!selected || keep);
                Paint(garageFace, garageEquip.interactable ? Teal : Steel);
                RefreshArsenal();
            }
            float specialDamage = balance.specialAbility.damage * driver.CurrentStats.AttackDamage / balance.drillAttackDamage *
                driver.CurrentStats.SpecialMultiplier * (1f + EconomyProgression.PowerBonus(profile, driver.Economy, profile.EquippedCharacterId, AttackPowerKind.Resonance));
            moduleValue.text = balance.specialAbility.hitCount + " impactos\n" + Number(specialDamage) + " por alvo" +
                (equippedCharacter != null && equippedCharacter.SpecialTargetCount > 1 ? "\nAté " + equippedCharacter.SpecialTargetCount + " alvos" : "");
            UpgradeKind[] passiveKinds = { UpgradeKind.Health, UpgradeKind.Repair, UpgradeKind.CriticalChance };
            for (int i = 0; i < passiveKinds.Length; i++)
            {
                bool unlocked = EconomyProgression.WorkshopLevel(profile, driver.Economy.Experience) >= driver.Economy.Upgrade(passiveKinds[i]).UnlockLevel;
                passiveLocks[i].gameObject.SetActive(!unlocked);
                passiveFaces[i].color = unlocked && EconomyProgression.Level(profile, passiveKinds[i]) > 0 ? Cyan : Dim;
            }
            ConfigureEconomyRow(0, attackButton, attackFace, attackPrice, attackValue);
            ConfigureEconomyRow(1, healthButton, healthFace, healthPrice, healthValue);
            upgradePageLabel.text = "MELHORIAS " + (upgradePage + 1) + " / 4";
            powerPageLabel.text = "PODERES " + (powerPage + 1) + " / 2";
            for (int i = 0; i < 2; i++)
            {
                AttackPowerRule power = driver.Economy.Powers[powerPage * 2 + i];
                int rank = EconomyProgression.PowerRank(profile, profile.EquippedCharacterId, power.Id);
                bool locked = level.Level < power.UnlockLevel;
                bool maximum = rank >= power.MaximumRank;
                powerIcons[i].sprite = SpriteFor(PowerIcons[(powerPage * 2 + i) % PowerIcons.Length]);
                powerValues[i].text = power.Name + "  " + rank + "/" + power.MaximumRank + "\n<size=81%>" + power.Description.Replace("por rank", "por nível") + "</size>";
                SetPrice(powerPrices[i], locked ? "REQUER\nNV. " + power.UnlockLevel : maximum ? "MÁXIMO" : "MELHORAR",
                    locked || maximum ? (int?)null : power.Cost(rank));
                powerButtons[i].interactable = driver.IsReady && !locked && !maximum && profile.Gold >= power.Cost(rank);
                Paint(powerFaces[i], powerButtons[i].interactable ? Teal : Steel);
            }
            lockSummary.text = "Fase " + profile.CampaignStage + "/" + driver.Economy.MaximumStage + " • ATQ " + Number(driver.CurrentStats.AttackDamage) + " • PV " + Number(driver.CurrentStats.MaximumHealth);
            treasureSummary.text = "BAÚS " + profile.Chests + "  •  CHAVES " + profile.Keys + "\n" +
                "1 chave por abertura. Ouro e cristais.\nComum 70% • Raro 23% • Épico 6% • Lendário 1%\n" +
                "Cristais por primeira vitória; +20 a cada 5 fases.";
            treasurePrices[0].text = "ABRIR BAÚ\n1 CHAVE";
            treasurePrices[1].text = "1 CHAVE\n" + driver.Economy.KeyCrystalCost + " CRISTAIS";
            treasurePrices[2].text = "+" + driver.Economy.NormalGold(Math.Max(1, profile.HighestClearedStage)) * driver.Economy.GoldPackMultiplier + " OURO\n" + driver.Economy.GoldPackCrystalCost + " CRISTAIS";
            treasureButtons[0].interactable = driver.IsReady && profile.Chests > 0 && profile.Keys > 0;
            treasureButtons[1].interactable = driver.IsReady && profile.Crystals >= driver.Economy.KeyCrystalCost;
            treasureButtons[2].interactable = driver.IsReady && profile.Crystals >= driver.Economy.GoldPackCrystalCost;
            for (int i = 0; i < treasureFaces.Length; i++)
                Paint(treasureFaces[i], treasureButtons[i].interactable ? Teal : Steel);
            if (driver.IsSaveBlocked) status.text = driver.LastSaveError;
        }

        private static string ShortName(CharacterCombatData character) => character.DisplayName.Replace("Broca ", "");

        // Compara com a broca que vai jogar: a agendada ou, sem fila, a equipada.
        private string Comparison(CharacterCombatData option, double force)
        {
            string referenceId = driver.QueuedCharacterId ?? driver.Profile.EquippedCharacterId;
            CharacterCombatData reference = Array.Find(driver.CharacterCatalog, x => x.Id == referenceId);
            if (reference == null) return string.Empty;
            if (option.Id == referenceId) return Tinted("MESMA BROCA", Dim);
            double current = driver.EstimatedPower(referenceId);
            int percent = current > 0 ? (int)Math.Round((force / current - 1) * 100) : 0;
            if (percent == 0) return Tinted("MESMA FORÇA QUE A " + ShortName(reference).ToUpperInvariant(), Dim);
            return Tinted((percent > 0 ? "+" : "\u2212") + Math.Abs(percent) + "% que a " + ShortName(reference), percent > 0 ? Mint : Coral);
        }

        private static string Tinted(string text, Color color) => "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";

        private void ConfigureEconomyRow(int row, Button button, Image face, PriceTag price, TextMeshProUGUI value)
        {
            EconomyUpgradeRule rule = VisibleUpgrade(row);
            value.transform.parent.gameObject.SetActive(rule != null);
            if (rule == null) return;
            (row == 0 ? attackIcon : healthIcon).sprite = SpriteFor(GameplayHudModel.UpgradeIcon(rule.Kind));
            int level = EconomyProgression.Level(driver.Profile, rule.Kind);
            bool locked = EconomyProgression.WorkshopLevel(driver.Profile, driver.Economy.Experience) < rule.UnlockLevel;
            bool maximum = level >= rule.MaximumLevel;
            value.text = "<b>" + rule.Name + "  " + level + "/" + rule.MaximumLevel + "</b>\n" + rule.Description.Replace(" (multiplicativo)", "");
            SetPrice(price, locked ? "REQUER\nNV. " + rule.UnlockLevel : maximum ? "MÁXIMO" : "TURBINAR",
                locked || maximum ? (int?)null : rule.Cost(level));
            button.interactable = driver.IsReady && !locked && !maximum && driver.Profile.Gold >= rule.Cost(level);
            Paint(face, button.interactable ? Teal : Steel);
        }

        private static string Number(float value) => value.ToString("0.##", Portuguese);
        private static Color CharacterColor(CharacterCombatData character) => new Color(character.TintR, character.TintG, character.TintB);

        private RectTransform Region(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            var item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            var rect = (RectTransform)item.transform;
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private Sprite SpriteFor(string name)
        {
            if (!sprites.TryGetValue(name, out Sprite sprite))
            {
                string icon = name == "hud_drill" ? "drill" : name;
                sprite = Resources.Load<Sprite>("Art/UI/Icons/" + icon);
                if (sprite == null) sprite = Resources.Load<Sprite>("Art/Workshop/" + name);
                sprites.Add(name, sprite);
            }
            return sprite;
        }

        private RectTransform ArtRegion(string name, Transform parent, string art, Color color, float x0, float y0, float x1, float y1)
        {
            RectTransform rect = Region(name, parent, x0, y0, x1, y1);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = SpriteFor(art);
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        // Painéis de leitura: aço escuro translúcido sobre o fundo ilustrado (o cinza-claro anterior parecia caixa simples).
        private static readonly Color PanelDark = new Color(.07f, .15f, .21f, .94f);

        private RectTransform Plate(string name, Transform parent, Color color, float x0, float y0, float x1, float y1)
            => ArtRegion(name, parent, "plate", color == Steel ? PanelDark : color, x0, y0, x1, y1);

        private void BuildBackdrop()
        {
            Texture2D texture = Resources.Load<Texture2D>("Art/UI/Illustrated/menu_background");
            if (texture == null) return;
            RectTransform backdrop = Region("Workshop backdrop", root, 0, 0, 1, 1);
            backdrop.SetAsFirstSibling();
            Image image = backdrop.gameObject.AddComponent<Image>();
            image.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100);
            image.color = new Color(.55f, .6f, .65f); // escurecido para não competir com os painéis
            image.raycastTarget = false;
            backdrop.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            backdrop.GetComponent<AspectRatioFitter>().aspectRatio = (float)texture.width / texture.height;
        }

        private Sprite StagePlate()
        {
            if (sprites.TryGetValue("stage_plate", out Sprite cached)) return cached;
            Texture2D atlas = Resources.Load<Texture2D>("Art/UI/dw_hud_top_atlas");
            Sprite plate = atlas == null ? null : Sprite.Create(atlas, new Rect(8, 232, 624, 185), new Vector2(.5f, .5f), 512f);
            sprites["stage_plate"] = plate;
            return plate;
        }

        /// <summary>Recorte dos botões ilustrados aprovados (buttons.png), os mesmos usados pelos menus.</summary>
        private Sprite Skin(string name)
        {
            if (sprites.TryGetValue("skin_" + name, out Sprite cached)) return cached;
            Texture2D texture = Resources.Load<Texture2D>("Art/UI/Illustrated/buttons");
            Sprite skin = null;
            if (texture != null)
            {
                float x, top, width, height;
                bool sliced = true;
                switch (name)
                {
                    case "tab": x = .005f; top = .08f; width = .49f; height = .36f; break;
                    case "tab_active": x = .505f; top = .06f; width = .49f; height = .38f; break;
                    case "close": x = .625f; top = .48f; width = .25f; height = .49f; sliced = false; break;
                    default: x = .005f; top = .55f; width = .49f; height = .38f; break;
                }
                Rect rect = new Rect(x * texture.width, (1 - top - height) * texture.height, width * texture.width, height * texture.height);
                skin = sliced
                    ? Sprite.Create(texture, rect, new Vector2(.5f, .5f), texture.width / 10.24f, 0, SpriteMeshType.FullRect,
                        new Vector4(rect.width * .07f, rect.height * .08f, rect.width * .07f, rect.height * .08f))
                    : Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100);
            }
            sprites["skin_" + name] = skin;
            return skin;
        }

        /// <summary>Estado semântico → arte: verde = ação disponível, aço = indisponível, ciano = selecionado, coral = fechar.</summary>
        private void Paint(Image face, Color semantic)
        {
            string name = semantic == Cyan ? "tab_active" : semantic == Coral ? "close" : semantic == Steel ? "tab" : "action";
            Sprite skin = Skin(name);
            if (skin == null) { face.color = semantic; return; }
            face.sprite = skin;
            face.type = name == "close" ? Image.Type.Simple : Image.Type.Sliced;
            face.preserveAspect = name == "close";
            face.color = Color.white;
        }

        private Image Icon(Transform parent, string art, float x0, float y0, float x1, float y1)
        {
            RectTransform rect = Region(art, parent, x0, y0, x1, y1);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = SpriteFor(art);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private TextMeshProUGUI Label(Transform parent, string text, int size, Color color, float x0, float y0, float x1, float y1,
            bool title, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            RectTransform rect = Region("Text", parent, x0, y0, x1, y1);
            TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = title ? titleFont : bodyFont;
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.6f;
            label.fontSizeMax = size;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        private Button ButtonAt(Transform parent, string name, string text, Color color, float x0, float y0, float x1, float y1,
            Action action, out TextMeshProUGUI label, out Image face)
        {
            RectTransform rect = ArtRegion(name, parent, "button", Petroleum, x0, y0, x1, y1);
            Image target = rect.GetComponent<Image>();
            target.raycastTarget = true;
            bool illustrated = Skin("action") != null;
            if (illustrated) target.color = new Color(0, 0, 0, 0); // a arte ilustrada já tem base e sombra
            RectTransform front = ArtRegion("Button face", rect, "button", color, illustrated ? 0f : 0.02f, illustrated ? 0f : 0.06f,
                illustrated ? 1f : 0.98f, illustrated ? 1f : 0.96f);
            face = front.GetComponent<Image>();
            Paint(face, color);
            // Texto dentro do miolo da arte, longe das ferragens laterais.
            label = Label(front, text, 32, Cream, 0.12f, 0.16f, 0.88f, 0.84f, false);
            label.fontStyle = FontStyles.Bold;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            button.onClick.AddListener(() => action());
            rect.gameObject.AddComponent<WorkshopButtonFeedback>().Initialize(front, button);
            return button;
        }

        private void OnDestroy()
        {
            if (driver != null) driver.CombatEventRaised -= OnCombatEvent;
            // Fontes e atlas são compartilhados pela tela, nunca criados por ataque ou por frame.
            foreach (TMP_FontAsset font in ownedFonts)
            {
                foreach (Texture2D atlas in font.atlasTextures) if (atlas != null) Destroy(atlas);
                if (font.material != null) Destroy(font.material);
                Destroy(font);
            }
        }
    }
}
