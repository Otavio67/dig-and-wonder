using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace DigAndWonder
{
    /// <summary>Feedback visual separado da simulação; todos os objetos são aquecidos antes do primeiro combate.</summary>
    public sealed class PooledCombatFeedback : MonoBehaviour
    {
        private readonly List<GameObject> allObjects = new List<GameObject>();
        private readonly Dictionary<GameObject, Tween> activeTweens = new Dictionary<GameObject, Tween>();
        private readonly List<GameObject> activeProjectiles = new List<GameObject>();
        private readonly List<GameObject> activeDamage = new List<GameObject>();
        private readonly List<GameObject> activeCoins = new List<GameObject>();
        private readonly List<GameObject> activeParticles = new List<GameObject>();
        private ObjectPool<GameObject> projectiles;
        private ObjectPool<GameObject> damageNumbers;
        private ObjectPool<GameObject> coins;
        private ObjectPool<GameObject> particles;
        private const int ProjectileCapacity = 24, DamageCapacity = 32, CoinCapacity = 32, ParticleCapacity = 32, NumbersPerTarget = 3;
        public static readonly Vector2 CommonImpact = new Vector2(96, 68), CriticalImpact = new Vector2(140, 99), HeavyImpact = new Vector2(180, 127);
        public static readonly Color PlayerImpactTint = new Color(1f, .65f, .55f);
        private static readonly Color CreamText = new Color(1f, .97f, .88f), GoldText = new Color(1f, .72f, .08f), CyanText = new Color(0f, .96f, .83f),
            LightCyanText = new Color(.66f, 1f, .95f), CoralText = new Color(1f, .42f, .31f);
        private static readonly float[] NumberSpread = { 0f, -34f, 30f, -16f, 44f };
        private readonly Dictionary<GameObject, int> numberTargets = new Dictionary<GameObject, int>();
        private readonly Dictionary<int, int> numberSequence = new Dictionary<int, int>();
        private Sprite[] impactFrames;
        private RectTransform cave;
        private Sprite[] projectileFrames;
        private Material projectileMaterial;
        private System.Func<Vector2> playerPoint;
        private System.Func<int, Vector2> enemyPoint;
        private readonly Dictionary<GameObject, int> projectileTargets = new Dictionary<GameObject, int>();
        private Sprite goldSprite;
        private TMP_FontAsset feedbackFont;

        public void Initialize(RectTransform caveView, System.Func<Vector2> resolvePlayer = null, System.Func<int, Vector2> resolveEnemy = null,
            Sprite coinSprite = null, TMP_FontAsset font = null)
        {
            cave = caveView;
            playerPoint = resolvePlayer ?? (() => Vector2.zero);
            enemyPoint = resolveEnemy ?? (id => Vector2.zero);
            goldSprite = coinSprite;
            feedbackFont = font;
            projectileFrames = BuildProjectileFrames();
            impactFrames = BuildImpactFrames();
            projectiles = CreatePool("projectile", ProjectileCapacity);
            damageNumbers = CreatePool("damage", DamageCapacity);
            coins = CreatePool("coin", CoinCapacity);
            particles = CreatePool("particle", ParticleCapacity);
        }

        private ObjectPool<GameObject> CreatePool(string kind, int capacity)
        {
            var pool = new ObjectPool<GameObject>(() => CreateElement(kind),
                OnGet, OnRelease, null, false, capacity, capacity);
            var warm = new GameObject[capacity];
            for (int i = 0; i < capacity; i++) warm[i] = pool.Get();
            foreach (GameObject element in warm) pool.Release(element);
            return pool;
        }

        private GameObject CreateElement(string kind)
        {
            var gameObject = new GameObject("Pooled " + kind, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            gameObject.transform.SetParent(cave, false);
            var rect = (RectTransform)gameObject.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = kind == "damage" ? new Vector2(200, 64) : kind == "projectile" ? new Vector2(100, 68) : new Vector2(44, 44);
            var image = gameObject.GetComponent<Image>();
            image.raycastTarget = false;
            if (kind == "projectile")
            {
                image.preserveAspect = true;
                image.material = projectileMaterial;
                var framePlayer = gameObject.AddComponent<ProjectileFramePlayer2D>();
                framePlayer.Configure(image, projectileFrames);
            }
            else if (kind == "coin") image.sprite = goldSprite;
            else if (kind == "particle")
            {
                image.preserveAspect = true;
                image.material = projectileMaterial;
            }
            gameObject.GetComponent<CanvasGroup>().interactable = false;
            gameObject.GetComponent<CanvasGroup>().blocksRaycasts = false;
            if (kind == "damage")
            {
                var labelObject = new GameObject("Amount", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                labelObject.transform.SetParent(gameObject.transform, false);
                var labelRect = (RectTransform)labelObject.transform;
                labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = Vector2.zero; labelRect.offsetMax = Vector2.zero;
                var label = labelObject.GetComponent<TextMeshProUGUI>();
                if (feedbackFont != null) label.font = feedbackFont;
                label.outlineWidth = 0.25f;
                label.outlineColor = new Color(0.03f, 0.06f, 0.10f);
                label.fontSize = 32; label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
            }
            gameObject.SetActive(false);
            allObjects.Add(gameObject);
            return gameObject;
        }

        private void OnGet(GameObject item)
        {
            item.SetActive(true);
            item.transform.localScale = Vector3.one;
            item.transform.localRotation = Quaternion.identity;
            item.transform.SetAsLastSibling();
            item.GetComponent<CanvasGroup>().alpha = 1f;
            DOTween.Kill(item.GetComponent<RectTransform>());
            DOTween.Kill(item.GetComponent<CanvasGroup>());
            item.GetComponent<ProjectileFramePlayer2D>()?.Play();
        }

        private void OnRelease(GameObject item)
        {
            projectileTargets.Remove(item);
            numberTargets.Remove(item);
            if (activeTweens.TryGetValue(item, out Tween tween))
            {
                activeTweens.Remove(item);
                tween.Kill(false);
            }
            DOTween.Kill(item.GetComponent<RectTransform>());
            DOTween.Kill(item.GetComponent<CanvasGroup>());
            item.GetComponent<ProjectileFramePlayer2D>()?.Stop();
            item.SetActive(false);
        }

        private Sprite[] BuildProjectileFrames()
        {
            Texture2D texture = Resources.Load<Texture2D>("Art/Projectiles/drill_projectile");
            if (texture == null)
            {
                Sprite fallback = Resources.Load<Sprite>("Art/Workshop/drill");
                projectileMaterial = null;
                return fallback == null ? System.Array.Empty<Sprite>() : new[] { fallback };
            }

            const int columns = 4;
            int cellWidth = texture.width / columns;
            int cellHeight = texture.height / 3;
            var frames = new Sprite[columns];
            for (int i = 0; i < columns; i++)
            {
                frames[i] = Sprite.Create(texture,
                    new Rect(i * cellWidth, texture.height - cellHeight, cellWidth, cellHeight),
                    new Vector2(0.5f, 0.5f), 100f);
                frames[i].name = "drill_projectile_" + i;
            }

            Shader shader = Shader.Find("DigAndWonder/ProjectileWhiteCutout");
            if (shader != null)
            {
                projectileMaterial = new Material(shader) { name = "Drill Projectile Cutout (Runtime)" };
                projectileMaterial.SetFloat("_WhiteThreshold", 0.94f);
            }
            return frames;
        }

        private Sprite[] BuildImpactFrames()
        {
            Texture2D texture = Resources.Load<Texture2D>("Art/Projectiles/drill_projectile");
            if (texture == null) return System.Array.Empty<Sprite>();
            // Terceira linha da folha (a de baixo): impacto, explosão, quebra e fragmentos.
            int cellWidth = texture.width / 4;
            int cellHeight = texture.height / 3;
            var frames = new Sprite[4];
            for (int i = 0; i < frames.Length; i++)
            {
                frames[i] = Sprite.Create(texture, new Rect(i * cellWidth, 0, cellWidth, cellHeight), new Vector2(0.5f, 0.5f), 100f);
                frames[i].name = "drill_impact_" + i;
            }
            return frames;
        }

        public void Handle(CombatEvent combatEvent)
        {
            if (combatEvent.Type == CombatEventType.PlayerDefeated || combatEvent.Type == CombatEventType.RunStarted)
                CancelAll();
            // Na vitória o último impacto, número e moedas continuam visíveis.
            else if (combatEvent.Type == CombatEventType.StageCleared)
                Cancel(activeProjectiles, projectiles);

            switch (combatEvent.Type)
            {
                case CombatEventType.ProjectileLaunched:
                    AnimateProjectile(combatEvent);
                    break;
                case CombatEventType.Hit:
                    ShowHitNumber(combatEvent);
                    break;
                case CombatEventType.PlayerDamaged:
                    ShowImpact(playerPoint(), CommonImpact, PlayerImpactTint);
                    // À direita da broca, abaixo da barra de vida.
                    ShowNumber("-" + Amount(combatEvent.Amount), 0, playerPoint() + new Vector2(48, -20), 38, CoralText);
                    break;
                case CombatEventType.EnemyDefeated:
                    CancelTarget(combatEvent.EntityId);
                    break;
                case CombatEventType.ProjectileDissipated:
                    CancelTarget(combatEvent.EntityId);
                    break;
            }
        }

        private static GameObject Take(ObjectPool<GameObject> pool, List<GameObject> active, int capacity, System.Action<GameObject> release)
        {
            // Cheio: reaproveita o mais antigo em vez de criar objetos novos em combate.
            if (active.Count >= capacity) release(active[0]);
            GameObject item = pool.Get();
            active.Add(item);
            return item;
        }

        private void Release(GameObject item, List<GameObject> active, ObjectPool<GameObject> pool)
        {
            if (!active.Remove(item)) return;
            pool.Release(item);
        }

        private void AnimateProjectile(CombatEvent combatEvent)
        {
            GameObject item = Take(projectiles, activeProjectiles, ProjectileCapacity, old => Release(old, activeProjectiles, projectiles));
            bool enemyShot = combatEvent.Text.Contains("inimigo");
            int id = combatEvent.EntityId;
            var rect = item.GetComponent<RectTransform>();
            Vector2 origin = enemyShot ? enemyPoint(id) : playerPoint();
            rect.anchoredPosition = origin;
            rect.sizeDelta = enemyShot ? new Vector2(84, 57) : new Vector2(100, 68);
            item.GetComponent<Image>().color = enemyShot ? CoralText : Color.white;
            if (!enemyShot) projectileTargets[item] = id;
            float duration = Mathf.Max(0.01f, combatEvent.Amount);
            Aim(rect, (enemyShot ? playerPoint() : enemyPoint(id)) - origin);
            // O alvo anda enquanto o tiro voa: o destino é relido a cada quadro.
            var tween = DOVirtual.Float(0f, 1f, duration, t =>
            {
                Vector2 target = enemyShot ? playerPoint() : enemyPoint(id);
                Vector2 next = Vector2.Lerp(origin, target, t);
                Aim(rect, target - rect.anchoredPosition);
                rect.anchoredPosition = next;
            }).SetEase(Ease.Linear);
            activeTweens[item] = tween;
            tween.OnComplete(() => { activeTweens.Remove(item); Release(item, activeProjectiles, projectiles); });
            if (!enemyShot) ShowMuzzle(origin);
        }

        private static void Aim(RectTransform rect, Vector2 direction)
        {
            if (direction.sqrMagnitude < 1f) return;
            float side = direction.x < 0 ? -1f : 1f;
            rect.localScale = new Vector3(side, 1, 1);
            rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y * side, direction.x * side) * Mathf.Rad2Deg);
        }

        private static string Amount(float amount) => GameplayHudModel.Number(System.Math.Ceiling(amount));

        private void ShowHitNumber(CombatEvent e)
        {
            string text = Amount(e.Amount);
            float size = 34;
            Color color = CreamText;
            if (e.Text == "CRÍTICO!") { text += "!"; size = 48; color = GoldText; }
            else if (e.Text.StartsWith("Especial")) { size = 44; color = CyanText; }
            else if (e.Text.StartsWith("Estilhaço")) { size = 28; color = LightCyanText; }
            ShowNumber(text, e.EntityId, enemyPoint(e.EntityId) + new Vector2(0, 45), size, color);
        }

        /// <summary>Alvo 0 é a broca. No máximo três números vivos por alvo, espalhados em sequência fixa.</summary>
        private void ShowNumber(string text, int target, Vector2 point, float size, Color color)
        {
            int alive = 0;
            GameObject oldest = null;
            foreach (GameObject other in activeDamage)
                if (numberTargets.TryGetValue(other, out int owner) && owner == target)
                {
                    if (oldest == null) oldest = other;
                    alive++;
                }
            if (alive >= NumbersPerTarget) Release(oldest, activeDamage, damageNumbers);

            GameObject item = Take(damageNumbers, activeDamage, DamageCapacity, old => Release(old, activeDamage, damageNumbers));
            numberTargets[item] = target;
            numberSequence.TryGetValue(target, out int index);
            numberSequence[target] = index + 1;
            item.GetComponent<Image>().color = Color.clear;
            var label = item.GetComponentInChildren<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            point.x += NumberSpread[index % NumberSpread.Length];
            AnimatePopup(item, point, 0.72f);
        }

        private void ShowMuzzle(Vector2 point)
        {
            if (impactFrames.Length == 0) return;
            GameObject item = Take(particles, activeParticles, ParticleCapacity, old => Release(old, activeParticles, particles));
            var image = item.GetComponent<Image>();
            image.sprite = impactFrames[0];
            image.color = Color.white;
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(76, 56);
            rect.anchoredPosition = point;
            var sequence = DOTween.Sequence();
            sequence.AppendInterval(.04f);
            sequence.Append(item.GetComponent<CanvasGroup>().DOFade(0f, .06f));
            activeTweens[item] = sequence;
            sequence.OnComplete(() => { activeTweens.Remove(item); Release(item, activeParticles, particles); });
        }

        /// <summary>Explosão, quebra e fragmentos: três quadros de 55 ms.</summary>
        public void ShowImpact(Vector2 point, Vector2 size, Color tint)
        {
            if (impactFrames.Length < 4) return;
            GameObject item = Take(particles, activeParticles, ParticleCapacity, old => Release(old, activeParticles, particles));
            var image = item.GetComponent<Image>();
            image.color = tint;
            image.sprite = impactFrames[1];
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = point;
            rect.localRotation = Quaternion.Euler(0, 0, Random.Range(-15f, 15f));
            var sequence = DOTween.Sequence();
            sequence.AppendInterval(.055f);
            sequence.AppendCallback(() => image.sprite = impactFrames[2]);
            sequence.AppendInterval(.055f);
            sequence.AppendCallback(() => image.sprite = impactFrames[3]);
            sequence.Append(item.GetComponent<CanvasGroup>().DOFade(0f, .055f).SetEase(Ease.InQuad));
            activeTweens[item] = sequence;
            sequence.OnComplete(() => { activeTweens.Remove(item); Release(item, activeParticles, particles); });
        }

        /// <summary>Moedas saltam 40 px e voam até a carteira; o saldo segue a regra do combate.</summary>
        public void CoinBurst(Vector2 from, Vector2 wallet, int count)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject item = Take(coins, activeCoins, CoinCapacity, old => Release(old, activeCoins, coins));
                item.GetComponent<Image>().sprite = goldSprite;
                item.GetComponent<Image>().color = new Color(1f, 0.77f, 0.24f);
                RectTransform rect = item.GetComponent<RectTransform>();
                rect.anchoredPosition = from;
                Vector2 hop = from + new Vector2((i - (count - 1) * .5f) * 22f, 40f);
                var sequence = DOTween.Sequence();
                sequence.Append(rect.DOAnchorPos(hop, .18f).SetEase(Ease.OutQuad));
                sequence.AppendInterval(i * .035f);
                sequence.Append(rect.DOAnchorPos(wallet, .42f).SetEase(Ease.InQuad));
                sequence.Join(rect.DOScale(.6f, .42f));
                activeTweens[item] = sequence;
                sequence.OnComplete(() => { activeTweens.Remove(item); Release(item, activeCoins, coins); });
            }
        }

        private void AnimatePopup(GameObject item, Vector2 position, float duration)
        {
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            var sequence = DOTween.Sequence();
            sequence.Append(rect.DOAnchorPosY(position.y + 90, duration).SetEase(Ease.OutCubic));
            sequence.Join(rect.DOScale(1.12f, duration * 0.32f).SetEase(Ease.OutBack));
            sequence.Join(item.GetComponent<CanvasGroup>().DOFade(0f, duration * 0.48f).SetDelay(duration * 0.52f));
            activeTweens[item] = sequence;
            sequence.OnComplete(() =>
            {
                activeTweens.Remove(item);
                Release(item, activeDamage, damageNumbers);
            });
        }

        private void CancelAll()
        {
            Cancel(activeProjectiles, projectiles);
            Cancel(activeDamage, damageNumbers);
            Cancel(activeCoins, coins);
            Cancel(activeParticles, particles);
            numberSequence.Clear();
        }

        private void CancelTarget(int id)
        {
            for (int i = activeProjectiles.Count - 1; i >= 0; i--)
            {
                GameObject item = activeProjectiles[i];
                if (!projectileTargets.TryGetValue(item, out int target) || target != id) continue;
                activeProjectiles.RemoveAt(i);
                projectiles.Release(item);
            }
        }

        public void Clear() => CancelAll();

        private void OnDisable() => CancelAll();

        private void Cancel(List<GameObject> active, ObjectPool<GameObject> pool)
        {
            if (pool == null) return;
            foreach (GameObject item in active.ToArray())
            {
                if (activeTweens.TryGetValue(item, out Tween tween))
                {
                    activeTweens.Remove(item);
                    tween.Kill(false);
                }
                active.Remove(item);
                pool.Release(item);
            }
        }

        private void OnDestroy()
        {
            foreach (GameObject item in allObjects)
            {
                if (item == null) continue;
                if (activeTweens.TryGetValue(item, out Tween tween)) tween.Kill(false);
                DOTween.Kill(item.GetComponent<RectTransform>());
                DOTween.Kill(item.GetComponent<CanvasGroup>());
            }
            if (projectileMaterial != null) Destroy(projectileMaterial);
            if (projectileFrames != null)
                foreach (Sprite frame in projectileFrames)
                    if (frame != null) Destroy(frame);
            if (impactFrames != null)
                foreach (Sprite frame in impactFrames)
                    if (frame != null) Destroy(frame);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) CancelAll();
        }
    }
}
