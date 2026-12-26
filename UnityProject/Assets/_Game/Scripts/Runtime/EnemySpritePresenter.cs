using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

namespace DigAndWonder
{
    /// <summary>
    /// Anima as folhas de inimigos recebidas conforme os eventos de combate. A regra continua no simulador;
    /// este componente liga ID visual, recortes e poses à Image do HUD.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemySpritePresenter : MonoBehaviour
    {
        private const string EnemyRoot = "Art/Enemies/";
        private static readonly Dictionary<string, string> Visuals = new Dictionary<string, string>
        {
            { "torrao", "toupeira" }, // Substituto provisório: Torrão ainda precisa de uma folha exclusiva.
            { "slime_terra", "lama" },
            { "morcego_cascalho_ii", "morcego" },
            { "toupeira_pavio", "toupeira" },
            { "caramujo_miudo", "lesma" },
            { "cogumelo_po", "cogumelo" },
            { "aranha_argila", "aranha" },
            { "goblin_picareta", "goblin" },
            { "besouro_pedra", "aranha-pedra" },
            { "xilo_rocha", "tronco" },
            { "lagarto_basaltico", "lagarto" },
            { "aranha_ferro", "aranha-robo" },
            { "golem_cascalho", "golem" },
            { "mineiro_sonolento", "mineiro" },
            { "eco_azul", "eco" },
            { "tatu_fossil", "tatu" },
            { "abelha_ambar", "abelha" },
            // Folhas recebidas usadas como substitutos distintos dos guardiões por bioma.
            { "prado_cristalino_boss", "tatu" }, { "gruta_basaltica_boss", "golem" },
            { "jardim_fossil_boss", "aranha-pedra" }, { "fenda_aurora_boss", "eco" }
        };

        private Image image;
        private Material cutoutMaterial;
        private string sheetName;
        private static readonly HashSet<string> Reported = new HashSet<string>();
        private Sprite currentSprite;
        private string configuredEnemyId;
        private bool configuredBoss;
        private float configuredScale;
        private Sprite[] idle, attack, windup, hit, death, clip;
        // Folhas e apresentações já lidas; a referência impede recarga no meio de uma onda.
        private static readonly Dictionary<string, Texture2D> Sheets = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Texture2D> Coverages = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, EnemySheetPresentation> Presentations = new Dictionary<string, EnemySheetPresentation>();
        private readonly List<Sprite> ownedSprites = new List<Sprite>();
        private EnemySheetPresentation presentation;
        private RectTransform body, shadow;
        private bool floating;
        private bool approaching;
        private float phase, motionTime, actionTime, impactTime;
        private float visualScale = 1;
        public float VisualHeight => presentation == null ? 0 :
            ((RectTransform)transform).rect.width * presentation.ReferenceHeight / presentation.ReferenceWidth * visualScale + (floating ? 16 : 0);
        private float frameTimer, deathElapsed, frameDuration = FrameSeconds;
        private float deathSeconds = .5f, flashTime, windupElapsed, windupSeconds, lungeTime, knockTime, knockPixels;
        private bool winding;
        private Color configuredTint = Color.white;
        private const float FrameSeconds = .14f, FlashSeconds = .11f, LungeOut = .09f, LungeBack = .16f, KnockSeconds = .18f;
        private int frame;
        private bool oneShot;
        public bool IsDying { get; private set; }
        public bool DeathFinished => IsDying && deathElapsed >= deathSeconds;
        public bool IsBoss => configuredBoss;
        public bool IsGuardian { get; private set; }

        public static void Preload(string enemyId)
        {
            string visualName = ResolveVisual(enemyId);
            LoadSheet(visualName, out _, out _, out _);
        }

        private static void LoadSheet(string visualName, out Texture2D texture, out Texture2D coverage, out EnemySheetPresentation data)
        {
            if (!Sheets.TryGetValue(visualName, out texture) || texture == null)
                Sheets[visualName] = texture = Resources.Load<Texture2D>(EnemyRoot + visualName);
            if (!Coverages.TryGetValue(visualName, out coverage) || coverage == null)
                Coverages[visualName] = coverage = Resources.Load<Texture2D>(EnemyRoot + "Presentation/" + visualName);
            if (!Presentations.TryGetValue(visualName, out data) || data == null)
            {
                TextAsset text = Resources.Load<TextAsset>(EnemyRoot + "Presentation/" + visualName);
                Presentations[visualName] = data = text == null ? null : JsonConvert.DeserializeObject<EnemySheetPresentation>(text.text);
            }
        }

        public void Configure(string enemyId, bool boss, float bossScale = 1.3f, bool guardian = false, Color? tint = null)
        {
            image = image != null ? image : GetComponentInChildren<Image>();
            if (image == null) return;

            IsGuardian = guardian;
            configuredTint = tint ?? Color.white;

            if (currentSprite != null && configuredEnemyId == enemyId && configuredBoss == boss && configuredScale == bossScale)
                return;

            configuredEnemyId = enemyId;
            configuredBoss = boss;
            configuredScale = bossScale;

            string visualName = ResolveVisual(enemyId);
            LoadSheet(visualName, out Texture2D texture, out Texture2D coverage, out EnemySheetPresentation data);
            if (texture == null || data == null || data.Frames == null || data.Frames.Length == 0)
            {
                // Nunca lançar aqui: estamos dentro do evento da simulação.
                LogOnce("Folha de inimigo ausente ou sem apresentação: " + visualName);
                HideVisual();
                return;
            }

            ReleaseSprite();
            presentation = data;
            sheetName = visualName;
            floating = visualName == "morcego" || visualName == "abelha" || visualName == "eco";
            visualScale = boss ? bossScale : 1f;
            int rows = visualName == "goblin" ? 4 : 3;
            int columns = visualName == "toupeira" ? 5 : visualName == "aranha-pedra" ? 6 : 4;
            idle = Row(texture, rows, 0, columns, 0, columns);
            // Linha do meio = preparação (repete durante o aviso); o golpe toca uma vez no disparo.
            switch (visualName)
            {
                case "lama":
                    idle = new[] { Cell(texture, 3, 0, 4, 0), Cell(texture, 3, 1, 4, 0), Cell(texture, 3, 2, 4, 0) };
                    windup = new[] { Cell(texture, 3, 0, 4, 1), Cell(texture, 3, 1, 4, 1), Cell(texture, 3, 2, 4, 1) };
                    attack = new[] { Cell(texture, 3, 0, 4, 2), Cell(texture, 3, 1, 4, 2), Cell(texture, 3, 2, 4, 2) };
                    hit = Row(texture, 3, 0, 4, 3, 1);
                    death = Row(texture, 3, 2, 4, 3, 1);
                    break;
                case "goblin":
                    windup = Row(texture, 4, 1, 4, 0, 4);
                    attack = Row(texture, 4, 2, 4, 0, 3);
                    hit = Row(texture, 4, 2, 4, 3, 1);
                    death = Row(texture, 4, 3, 4, 0, 2);
                    break;
                case "lesma":
                    windup = Row(texture, 3, 1, 4, 1, 3);
                    attack = Row(texture, 3, 2, 6, 0, 3);
                    hit = Row(texture, 3, 2, 6, 3, 1);
                    death = Row(texture, 3, 2, 6, 4, 2);
                    break;
                case "toupeira":
                    windup = Row(texture, 3, 1, 5, 0, 3);
                    attack = Row(texture, 3, 2, 4, 0, 1);
                    hit = Row(texture, 3, 1, 5, 3, 1);
                    death = Row(texture, 3, 2, 4, 2, 2);
                    break;
                case "morcego":
                    windup = Row(texture, 3, 1, 4, 0, 2);
                    attack = Row(texture, 3, 1, 4, 2, 2);
                    hit = Row(texture, 3, 2, 4, 0, 1);
                    death = Row(texture, 3, 2, 4, 2, 2);
                    break;
                case "aranha-pedra":
                    windup = Row(texture, 3, 1, 6, 2, 3);
                    attack = Row(texture, 3, 2, 4, 0, 2);
                    hit = Row(texture, 3, 0, 6, 4, 1);
                    break;
                case "aranha":
                case "cogumelo":
                case "mineiro":
                case "eco":
                    windup = Row(texture, 3, 1, 4, 1, 3);
                    attack = Row(texture, 3, 2, 4, 0, 2);
                    break;
                default:
                    windup = Row(texture, 3, 1, 4, 0, 4);
                    attack = Row(texture, 3, 2, 4, 0, 2);
                    if (visualName == "lagarto" || visualName == "golem") death = Row(texture, 3, 2, 4, 2, 2);
                    break;
            }
            // Dano e queda genéricos só onde a folha não definiu os próprios (a do goblin não tem essas colunas).
            hit = hit ?? Row(texture, rows, rows - 1, 4, 2, 1);
            death = death ?? Row(texture, rows, rows - 1, 4, 3, 1);
            currentSprite = idle[0];
            image.preserveAspect = false;
            body = image.rectTransform;
            image.rectTransform.anchorMin = new Vector2(.5f, 0);
            image.rectTransform.anchorMax = new Vector2(.5f, 0);
            image.rectTransform.pivot = new Vector2(0.5f, 0);
            image.rectTransform.offsetMin = Vector2.zero;
            image.rectTransform.offsetMax = Vector2.zero;
            image.enabled = true;
            image.raycastTarget = false;
            image.material = CreateCutoutMaterial();
            cutoutMaterial.SetTexture("_CoverageTex", coverage);

            // As unidades chegam pela direita e enfrentam a broca que avança para a direita.
            image.rectTransform.localScale = new Vector3(boss ? -bossScale : -1f, boss ? bossScale : 1f, 1f);
            EnsureShadow();
            shadow.gameObject.SetActive(true);
            ResetForSpawn();
        }

        private void HideVisual()
        {
            ReleaseSprite();
            presentation = null;
            image.sprite = null;
            image.enabled = false;
            if (shadow != null) shadow.gameObject.SetActive(false);
        }

        private static void LogOnce(string message)
        {
            if (Reported.Add(message)) Debug.LogError(message);
        }

        private static string ResolveVisual(string enemyId)
        {
            if (!string.IsNullOrEmpty(enemyId) && Visuals.TryGetValue(enemyId, out string path)) return path;
            return "toupeira";
        }

        private Material CreateCutoutMaterial()
        {
            if (cutoutMaterial != null) return cutoutMaterial;
            Shader shader = Shader.Find("DigAndWonder/EnemyWhiteCutout");
            if (shader == null) return null;
            cutoutMaterial = new Material(shader) { name = "Enemy White Cutout (Runtime)" };
            return cutoutMaterial;
        }

        private void EnsureShadow()
        {
            if (shadow != null) return;
            var go = new GameObject("Ground contact", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(transform, false);
            go.transform.SetAsFirstSibling();
            shadow = (RectTransform)go.transform;
            shadow.anchorMin = shadow.anchorMax = new Vector2(.5f, 0);
            var graphic = go.GetComponent<Image>();
            graphic.color = new Color(.08f, .055f, .04f, .35f);
            graphic.raycastTarget = false;
            graphic.material = new Material(Shader.Find("DigAndWonder/GroundContact"));
        }

        private void ReleaseSprite()
        {
            foreach (Sprite sprite in ownedSprites) if (sprite != null) Destroy(sprite);
            ownedSprites.Clear();
            idle = attack = windup = hit = death = clip = null;
            currentSprite = null;
        }

        private Sprite Cell(Texture2D texture, int rows, int row, int columns, int column)
        {
            EnemyFrameBounds bounds = System.Array.Find(presentation.Frames, f => f.Row == row && f.Column == column);
            if (bounds == null)
            {
                LogOnce("Pose ausente na folha " + sheetName + ": " + row + "/" + column);
                bounds = presentation.Frames[0];
            }
            Sprite sprite = Sprite.Create(texture, new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height), new Vector2(0.5f, 0), 100f);
            ownedSprites.Add(sprite);
            return sprite;
        }

        private Sprite[] Row(Texture2D texture, int rows, int row, int columns, int start, int count)
        {
            var sprites = new Sprite[count];
            for (int i = 0; i < count; i++) sprites[i] = Cell(texture, rows, row, columns, start + i);
            return sprites;
        }

        public void ResetForSpawn()
        {
            IsDying = false; approaching = false; winding = false;
            deathElapsed = actionTime = impactTime = flashTime = windupElapsed = lungeTime = knockTime = 0;
            deathSeconds = .5f;
            SetFlash(0);
            phase = ((RectTransform)transform).anchorMin.x * 17;
            Play(idle, false);
            if (idle == null) return;
            // Offset creatures so a wave does not breathe on the same frame.
            frame = (int)(phase * 3) % idle.Length;
            image.sprite = idle[frame];
            ApplyMotion();
        }
        public void SetApproaching(bool value) { approaching = value && !IsDying; }

        /// <summary>Preparação visível durante todo o aviso; termina no disparo ou na morte.</summary>
        public void PlayWindup(float seconds)
        {
            if (IsDying) return;
            winding = true;
            windupElapsed = 0;
            windupSeconds = Mathf.Max(.05f, seconds);
            actionTime = lungeTime = 0;
            Play(windup, false);
        }

        /// <summary>Investida no instante em que o tiro sai.</summary>
        public void PlayAttack()
        {
            if (IsDying) return;
            winding = false;
            lungeTime = LungeOut + LungeBack;
            actionTime = lungeTime;
            Play(attack, true);
            if (attack != null && attack.Length > 0) frameDuration = Mathf.Max(FrameSeconds, lungeTime / attack.Length);
        }

        public void PlayImpact()
        {
            if (IsDying) return;
            flashTime = FlashSeconds;
            impactTime = .18f;
            // Durante o aviso ou o golpe só pisca: o clipe que avisa o jogador continua.
            if (!winding && actionTime <= 0) Play(hit, true);
        }

        public void PlayKnockback(float pixels)
        {
            if (IsDying) return;
            knockPixels = pixels;
            knockTime = KnockSeconds;
        }

        public void PlayDeath(float seconds = .5f)
        {
            IsDying = true; winding = false; approaching = false;
            actionTime = lungeTime = knockTime = 0;
            deathElapsed = 0;
            deathSeconds = seconds;
            Play(death, false);
        }

        private void Play(Sprite[] frames, bool once)
        {
            if (frames == null || frames.Length == 0) return;
            clip = frames; frame = 0; frameTimer = 0; oneShot = once;
            frameDuration = FrameSeconds;
            image.sprite = clip[0];
        }

        private void Update()
        {
            if (clip == null || clip.Length == 0) return;
            motionTime += Time.deltaTime;
            actionTime = Mathf.Max(0, actionTime - Time.deltaTime);
            impactTime = Mathf.Max(0, impactTime - Time.deltaTime);
            lungeTime = Mathf.Max(0, lungeTime - Time.deltaTime);
            knockTime = Mathf.Max(0, knockTime - Time.deltaTime);
            flashTime = Mathf.Max(0, flashTime - Time.deltaTime);
            SetFlash(.85f * flashTime / FlashSeconds);
            if (IsDying) deathElapsed += Time.deltaTime;
            if (winding)
            {
                windupElapsed += Time.deltaTime;
                // Se o disparo não vier (fila cheia, carga de save), a criatura não fica presa no aviso.
                if (windupElapsed > windupSeconds + 1f) { winding = false; Play(idle, false); }
            }
            ApplyMotion();
            frameTimer += Time.deltaTime;
            if (frameTimer < frameDuration) return;
            frameTimer -= frameDuration;
            frame++;
            if (frame >= clip.Length)
            {
                if (oneShot) { Play(idle, false); return; }
                frame = IsDying ? clip.Length - 1 : 0;
            }
            image.sprite = clip[frame];
        }

        private void SetFlash(float amount)
        {
            if (cutoutMaterial != null) cutoutMaterial.SetFloat("_FlashAmount", amount);
        }

        private void ApplyMotion()
        {
            if (body == null || image.sprite == null || presentation == null) return;
            float unit = ((RectTransform)transform).rect.width / presentation.ReferenceWidth;
            body.sizeDelta = new Vector2(image.sprite.rect.width * unit, image.sprite.rect.height * unit);
            float breath = Mathf.Sin(motionTime * (floating ? 5 : 3.3f) + phase);
            float lift = floating ? 13 + breath * 4 : approaching && !IsDying ? System.Math.Abs(Mathf.Sin(motionTime * 9 + phase)) * 3 : 0;
            float prepare = winding ? Mathf.Clamp01(windupElapsed / windupSeconds) : 0;
            float strike = 0;
            if (lungeTime > 0)
            {
                float elapsed = LungeOut + LungeBack - lungeTime;
                float reach = configuredBoss ? 60 : 34;
                strike = -reach * (elapsed < LungeOut ? elapsed / LungeOut : 1 - (elapsed - LungeOut) / LungeBack);
            }
            float recoil = impactTime / .18f * 5 + prepare * 6 +
                (knockTime > 0 ? Mathf.Sin(knockTime / KnockSeconds * Mathf.PI) * knockPixels : 0);

            float death01 = IsDying ? Mathf.Clamp01(deathElapsed / deathSeconds) : 0;
            float alpha = 1 - Mathf.Clamp01((death01 - .6f) / .4f);
            float fallX = 0, fallY = 0;
            if (IsDying && !IsGuardian)
            {
                // Empurrão para trás e para cima, depois queda.
                fallX = 24 * Mathf.Sin(death01 * Mathf.PI * .5f);
                fallY = death01 < .4f ? 18 * Mathf.Sin(death01 / .4f * Mathf.PI * .5f) : 18 - 40 * Mathf.Pow((death01 - .4f) / .6f, 2);
            }
            else if (IsDying)
            {
                // O guardião resiste no lugar enquanto estoura e só então afunda.
                fallX = Mathf.Sin(deathElapsed * 55) * 6 * (1 - death01);
                fallY = -24 * Mathf.Pow(Mathf.Clamp01((death01 - .6f) / .4f), 2);
            }
            body.anchoredPosition = new Vector2(strike + recoil + fallX, lift + fallY);
            float squash = IsDying ? 1 - death01 * .22f : 1 + breath * (approaching ? .04f : .015f);
            float grow = 1 + prepare * .06f;
            body.localScale = new Vector3(-visualScale * grow / squash, visualScale * grow * squash, 1);
            image.color = new Color(.96f * configuredTint.r, .96f * configuredTint.g, .94f * configuredTint.b, alpha);
            if (shadow != null)
            {
                float spread = (floating ? .62f - breath * .025f : .78f) * (IsGuardian ? 1.2f : 1f);
                shadow.sizeDelta = new Vector2(((RectTransform)transform).rect.width * visualScale * spread, 11 * visualScale * (IsGuardian ? 1.2f : 1f));
                shadow.anchoredPosition = new Vector2(0, 1);
                shadow.GetComponent<Image>().color = new Color(.08f, .055f, .04f, (floating ? .23f : .35f) * alpha);
            }
        }

        private void OnDestroy()
        {
            ReleaseSprite();
            if (cutoutMaterial != null) Destroy(cutoutMaterial);
            if (shadow != null) Destroy(shadow.GetComponent<Image>().material);
        }
    }
}
