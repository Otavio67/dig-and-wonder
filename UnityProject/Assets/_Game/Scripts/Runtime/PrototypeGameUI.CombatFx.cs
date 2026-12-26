using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace DigAndWonder
{
    /// <summary>Leitura dos golpes: aviso, investida, impacto, morte e recompensa. Só apresentação.</summary>
    public sealed partial class PrototypeGameUI
    {
        private Image fxSpecialGlow;
        private Tween fxGlowPulse, fxDrillTint;
        private readonly List<Tween> fxDelayed = new List<Tween>();
        private int fxCastStage;

        private void BuildCombatFx()
        {
            var glow = new GameObject("Special glow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            glow.transform.SetParent(worldPanel, false);
            glow.transform.SetSiblingIndex(drillIcon.transform.GetSiblingIndex());
            fxSpecialGlow = glow.GetComponent<Image>();
            fxSpecialGlow.raycastTarget = false;
            // Mesmo círculo suave, gerado pelo shader, usado na sombra das criaturas.
            Shader shader = Shader.Find("DigAndWonder/GroundContact");
            if (shader != null) fxSpecialGlow.material = new Material(shader) { name = "Special Glow (Runtime)" };
            glow.SetActive(false);
        }

        private void ConfigureEnemyVisual(int slot, EnemySnapshot enemy)
        {
            ActiveRunSnapshot run = driver.Simulation.Run;
            int stage = run.CampaignStage;
            string visual = string.IsNullOrEmpty(enemy.VisualId) ? "torrao" : enemy.VisualId;
            bool chapters = run.EncounterVersion >= 1;
            if (chapters)
            {
                PreloadCast(stage);
                visual = EnemyVisualCatalog.Resolve(stage, enemy.IsBoss, enemy.Archetype, visual);
            }
            bool guardian = chapters && enemy.IsBoss && stage % 10 == 0;
            int chapter = EnemyVisualCatalog.Chapter(stage);
            float scale = chapters && stage % 10 == 5 ? 1.05f : guardian ? Mathf.Lerp(1.3f, 1.5f, chapter / 9f) : 1.3f;
            Color tint = Color.white;
            if (guardian && chapter == 7) tint = new Color(1f, .72f, .60f);
            else if (guardian && chapter == 8) tint = new Color(.86f, .70f, 1f);
            else if (guardian && chapter == 9) tint = new Color(1f, .88f, .50f);
            enemySprites[slot].Configure(visual, enemy.IsBoss, scale, guardian, tint);
        }

        // As folhas do capítulo entram na primeira criatura da fase, não no meio de uma onda.
        private void PreloadCast(int stage)
        {
            if (fxCastStage == stage) return;
            fxCastStage = stage;
            foreach (string id in EnemyVisualCatalog.ChapterIds(stage)) EnemySpritePresenter.Preload(id);
        }

        private void HandleCombatFx(CombatEvent e, int enemySlot)
        {
            switch (e.Type)
            {
                case CombatEventType.RunStarted:
                    StopSpecialGlow();
                    foreach (Tween delayed in fxDelayed) delayed.Kill(false);
                    fxDelayed.Clear();
                    break;
                case CombatEventType.StageCleared:
                    StopSpecialGlow();
                    break;
                case CombatEventType.PlayerDefeated:
                    StopSpecialGlow();
                    break;
                case CombatEventType.SpecialStarted:
                    StartSpecialGlow();
                    break;
                case CombatEventType.PlayerDamaged:
                    FlashDrill();
                    break;
                case CombatEventType.GoldAwarded:
                    if (e.Text == "Ouro de consolação") break;
                    feedback.CoinBurst(ResolveEnemyPoint(e.EntityId), ResolveWalletPoint(),
                        e.Text == "Bônus de fase" ? 6 : Mathf.Clamp(Mathf.CeilToInt(e.Amount), 1, 5));
                    break;
            }

            // EnemySlot(0) devolve um lugar vazio: confirme que o evento é mesmo daquela criatura.
            if (enemySlot < 0 || e.EntityId == 0 || enemyIds[enemySlot] != e.EntityId) return;
            EnemySpritePresenter sprite = enemySprites[enemySlot];
            switch (e.Type)
            {
                case CombatEventType.BossSpawned:
                    if (sprite.IsGuardian) EnterGuardian(enemySlot);
                    break;
                case CombatEventType.EnemyTelegraph:
                    sprite.PlayWindup(e.Amount);
                    enemyAnimators[enemySlot].PlayAttack(false);
                    break;
                case CombatEventType.ProjectileLaunched:
                    if (e.Text == "Projétil inimigo") sprite.PlayAttack();
                    break;
                case CombatEventType.SpecialStrike:
                    sprite.PlayKnockback(14);
                    break;
                case CombatEventType.Hit:
                    sprite.PlayImpact();
                    enemyAnimators[enemySlot].PlayImpact();
                    bool special = e.Text.StartsWith("Especial");
                    Vector2 size = special || sprite.IsBoss ? PooledCombatFeedback.HeavyImpact :
                        e.Text == "CRÍTICO!" ? PooledCombatFeedback.CriticalImpact : PooledCombatFeedback.CommonImpact;
                    feedback.ShowImpact(EnemyBodyPoint(enemySlot, e.EntityId), size, special ? Cyan : Color.white);
                    break;
                case CombatEventType.EnemyDefeated:
                    if (sprite.IsGuardian) DefeatGuardian(enemySlot, e.EntityId);
                    else
                    {
                        sprite.PlayDeath();
                        enemyAnimators[enemySlot].PlayDeath();
                    }
                    break;
            }
        }

        private Vector2 EnemyBodyPoint(int slot, int id)
            => ResolveEnemyPoint(id) + new Vector2(0, Mathf.Min(enemySprites[slot].VisualHeight * .2f, 40f));

        private Vector2 ResolveWalletPoint()
            => (Vector2)worldPanel.InverseTransformPoint(walletLabel.rectTransform.TransformPoint(walletLabel.rectTransform.rect.center)) - worldPanel.rect.center;

        private void EnterGuardian(int slot)
        {
            RectTransform entering = enemyVisualRoots[slot];
            entering.DOKill(false);
            entering.DOAnchorPosX(0, 1.1f).SetEase(Ease.OutCubic).SetLink(entering.gameObject)
                .OnComplete(() => PlaySceneryShake(6, .25f));
        }

        private void DefeatGuardian(int slot, int id)
        {
            // Sem o encolhimento do animador procedural: o guardião fica grande enquanto estoura.
            enemySprites[slot].PlayDeath(1.2f);
            PlaySceneryShake(10, .5f);
            float height = enemySprites[slot].VisualHeight;
            Vector2 foot = ResolveEnemyPoint(id);
            var offsets = new[] { new Vector2(-60, .55f), new Vector2(55, .3f), new Vector2(-25, .15f), new Vector2(35, .7f) };
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2 point = foot + new Vector2(offsets[i].x, height * offsets[i].y);
                fxDelayed.Add(DOVirtual.DelayedCall(i * .18f,
                    () => feedback.ShowImpact(point, PooledCombatFeedback.HeavyImpact, Color.white), false).SetLink(gameObject));
            }
            feedback.CoinBurst(foot + new Vector2(0, height * .5f), ResolveWalletPoint(), 6);
        }

        private void FlashDrill()
        {
            CharacterCombatData character = driver.EquippedCharacter;
            if (drillFrames == null || character == null) return;
            Image image = drillFrames.GetComponent<Image>();
            fxDrillTint?.Kill(false);
            image.color = new Color(1f, .50f, .45f);
            fxDrillTint = DOTween.Sequence().AppendInterval(.06f)
                .Append(image.DOColor(new Color(character.TintR, character.TintG, character.TintB), .12f))
                .SetLink(image.gameObject);
        }

        private void StartSpecialGlow()
        {
            StopSpecialGlow();
            if (fxSpecialGlow == null) return;
            RectTransform drill = drillIcon.rectTransform;
            RectTransform glow = fxSpecialGlow.rectTransform;
            glow.anchorMin = drill.anchorMin - new Vector2(.05f, .03f);
            glow.anchorMax = drill.anchorMax + new Vector2(.05f, 0f);
            glow.offsetMin = glow.offsetMax = Vector2.zero;
            glow.localScale = Vector3.one;
            fxSpecialGlow.color = new Color(Cyan.r, Cyan.g, Cyan.b, .85f);
            fxSpecialGlow.gameObject.SetActive(true);
            fxGlowPulse = glow.DOScale(1.18f, .22f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
                .SetLink(fxSpecialGlow.gameObject)
                .OnUpdate(() =>
                {
                    // Apaga depois do último golpe, inclusive quando não sobra alvo.
                    IdleCombatSimulation sim = driver.Simulation;
                    if (sim == null || !sim.IsActive || sim.Run.SpecialHitsRemaining <= 0) StopSpecialGlow();
                });
        }

        private void StopSpecialGlow()
        {
            fxGlowPulse?.Kill(false);
            fxGlowPulse = null;
            if (fxSpecialGlow != null) fxSpecialGlow.gameObject.SetActive(false);
        }
    }
}
