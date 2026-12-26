using DigAndWonder;

internal static class GameplayHudChecks
{
    public static IEnumerable<(string Name, Action Test)> All()
    {
        yield return ("HUD: atributos acompanham compra e poder sem valores fixos", LiveStats);
        yield return ("HUD: sete melhorias respeitam requisito, saldo e máximo", UpgradeEligibility);
        yield return ("HUD: números pequenos não viram frações artificiais", NumberFormatting);
        yield return ("campanha: fases contínuas exibem capítulo e fase corretos", ChapterPosition);
        yield return ("combate: especial manual respeita cooldown e alvo", ManualSpecial);
        yield return ("combate: AUTO desligado suspende disparos básicos", AutoToggle);
        yield return ("combate: ataque manual respeita alvo, rajada e cadência", ManualBasicAttack);
        yield return ("HUD: recortes cabem nos atlas e importação preserva pixels", AtlasRectangles);
        yield return ("brocas: força estimada da equipada iguala a do HUD", EquippedPowerMatches);
        yield return ("brocas: força de outra broca usa os próprios poderes sem mudar o perfil", OtherDrillPower);
        yield return ("HUD: recomendação prioriza novidade, depois preço e ordem", UpgradeRecommendation);
        yield return ("HUD: conselho da derrota indica a broca mais forte ou a compra", DefeatMessages);
        yield return ("campanha: trocar de modo no meio da luta não concede nem retira recursos", SwitchModeKeepsResources);
    }

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }

    private static void LiveStats()
    {
        EconomyRules rules = EconomyChecks.Rules();
        var save = new GameSaveData { Gold = 1000000 };
        var sim = new IdleCombatSimulation(EconomyChecks.Configuration(rules), save, "prado_cristalino", 7);
        CharacterCombatData character = rules.CharacterRoster[0];
        float before = GameplayHudModel.ShotDamage(sim, character);
        double power = GameplayHudModel.PowerRating(sim, character);
        Require(sim.TryPurchaseUpgrade(UpgradeKind.Attack), "Compra básica recusada");
        Require(GameplayHudModel.ShotDamage(sim, character) > before, "ATQ desatualizado");
        Require(GameplayHudModel.PowerRating(sim, character) > power, "Força desatualizada");
        before = GameplayHudModel.ShotDamage(sim, character);
        save.Characters[0].Powers.Add(new PowerProgressData { PowerId = "serration", Rank = 1 });
        Require(GameplayHudModel.ShotDamage(sim, character) > before, "Poder não refletido no dano mostrado");
        Require(GameplayHudModel.UpgradeValue(UpgradeKind.Attack, sim, character).Contains(GameplayHudModel.Number(GameplayHudModel.ShotDamage(sim, character))), "Rótulo divergente");
    }

    private static double Estimate(GameSaveData save, CombatConfiguration config, CharacterCombatData character)
        => GameplayHudModel.EstimatedPower(save, config.Economy, character, config.BasicAttackDamage, config.PlayerBaseHealth,
            config.BasicAttackHitCount, config.BasicAttackInterval);

    private static void EquippedPowerMatches()
    {
        EconomyRules rules = EconomyChecks.Rules();
        var save = new GameSaveData { AttackLevel = 4, HealthLevel = 3, AttackSpeedLevel = 5, CriticalChanceLevel = 2, CriticalDamageLevel = 2 };
        save.Characters[0].Powers.Add(new PowerProgressData { PowerId = "serration", Rank = 2 });
        CombatConfiguration config = EconomyChecks.Configuration(rules);
        var sim = new IdleCombatSimulation(config, save, "prado_cristalino", 7);
        CharacterCombatData character = rules.CharacterRoster[0];
        DrillStats stats = sim.CurrentStats;
        double expected = Math.Ceiling(sim.PlayerMaximumHealth + 10 * GameplayHudModel.ShotDamage(sim, character) * sim.BasicHitsPerSecond *
            (double)(1 + stats.CriticalChance * (stats.CriticalMultiplier - 1)));
        Require(GameplayHudModel.PowerRating(sim, character) == expected, "Fórmula nova diverge da antiga");
        Require(Estimate(save, config, character) == expected, "Força estimada diverge da mostrada");
    }

    private static void OtherDrillPower()
    {
        EconomyRules rules = EconomyChecks.Rules();
        CombatConfiguration config = EconomyChecks.Configuration(rules);
        CharacterCombatData rivet = rules.CharacterRoster[1];
        var save = new GameSaveData { AttackLevel = 3 };
        save.Characters[0].Powers.Add(new PowerProgressData { PowerId = "serration", Rank = 3 });
        double locked = Estimate(save, config, rivet);
        Require(save.Characters.Count == 1 && save.EquippedCharacterId == "pioneer" && locked > 0, "Estimativa alterou o perfil");
        CharacterProgression.TryUnlock(save, rivet.Id);
        Require(Estimate(save, config, rivet) == locked, "Nível 0 diverge da broca ainda bloqueada");
        CharacterProgression.Find(save, rivet.Id).Powers.Add(new PowerProgressData { PowerId = "serration", Rank = 3 });
        Require(Estimate(save, config, rivet) > locked, "Poder daquela broca ignorado");
    }

    private static void UpgradeRecommendation()
    {
        EconomyRules rules = EconomyChecks.Rules();
        var save = new GameSaveData();
        save.Characters[0].TotalExperience = rules.Experience.MaximumExperience;
        Require(!GameplayHudModel.TryRecommendUpgrade(save, rules, out _), "Recomendou sem ouro");
        save.Gold = int.MaxValue;
        foreach (UpgradeKind kind in GameplayHudModel.UpgradeOrder) SetLevel(save, kind, 3);
        SetLevel(save, UpgradeKind.Special, 0);
        Require(GameplayHudModel.TryRecommendUpgrade(save, rules, out UpgradeKind fresh) && fresh == UpgradeKind.Special, "Novidade ignorada");
        SetLevel(save, UpgradeKind.Special, 3);
        Require(GameplayHudModel.TryRecommendUpgrade(save, rules, out UpgradeKind cheapest), "Sem recomendação");
        int Cost(UpgradeKind kind) => rules.Upgrade(kind).Cost(EconomyProgression.Level(save, kind));
        int minimum = GameplayHudModel.UpgradeOrder.Min(Cost);
        Require(cheapest == GameplayHudModel.UpgradeOrder.First(x => Cost(x) == minimum), "Não é a mais barata na ordem do HUD");
    }

    private static void SetLevel(GameSaveData save, UpgradeKind kind, int level)
    {
        switch (kind)
        {
            case UpgradeKind.Attack: save.AttackLevel = level; break;
            case UpgradeKind.Health: save.HealthLevel = level; break;
            case UpgradeKind.Repair: save.RepairLevel = level; break;
            case UpgradeKind.AttackSpeed: save.AttackSpeedLevel = level; break;
            case UpgradeKind.CriticalChance: save.CriticalChanceLevel = level; break;
            case UpgradeKind.CriticalDamage: save.CriticalDamageLevel = level; break;
            default: save.SpecialLevel = level; break;
        }
    }

    private static void DefeatMessages()
    {
        EconomyRules rules = EconomyChecks.Rules();
        var save = new GameSaveData { Gold = 1000000 };
        var sim = new IdleCombatSimulation(EconomyChecks.Configuration(rules), save, "prado_cristalino", 7);
        Require(GameplayHudModel.DefeatAdvice(sim, "Broca Rebite").EndsWith("Sua Broca Rebite é mais forte. Toque em TROCAR BROCA."), "Broca melhor não citada");
        Require(GameplayHudModel.TryRecommendUpgrade(save, rules, out UpgradeKind kind), "Sem compra");
        Require(GameplayHudModel.DefeatAdvice(sim).EndsWith("melhorar " + GameplayHudModel.UpgradeTitle(kind) + "."), "Compra divergente");
    }

    // O driver é do Unity; aqui fica a sequência de domínio que ele executa.
    private static void SwitchModeKeepsResources()
    {
        EconomyRules rules = EconomyChecks.Rules();
        CombatConfiguration config = EconomyChecks.Configuration(rules);
        var save = new GameSaveData { Gold = 500, Crystals = 7, Chests = 2, Keys = 3, HighestClearedStage = 12, CampaignStage = 13 };
        var fight = new IdleCombatSimulation(config, save, "prado_cristalino", 7);
        for (int i = 0; i < 40; i++) fight.Step(.05f);
        Require(fight.IsActive, "Fixture encerrou a luta");
        string Snapshot() => save.Gold + "/" + save.Crystals + "/" + save.Chests + "/" + save.Keys + "/" + save.HighestClearedStage + "/" +
            save.Characters.Sum(x => x.TotalExperience);
        string before = Snapshot();
        save.ActiveRun = null;
        Require(EconomyProgression.TrySelectTrainingStage(save, 5), "Treino recusado");
        var training = new IdleCombatSimulation(config, save, "prado_cristalino", 8);
        Require(training.Run.IsTraining && training.Run.CampaignStage == 5 && Snapshot() == before, "Treino alterou recursos");
        save.ActiveRun = null;
        save.CampaignStage = save.HighestClearedStage + 1;
        var campaign = new IdleCombatSimulation(config, save, "prado_cristalino", 9);
        Require(!campaign.Run.IsTraining && campaign.Run.CampaignStage == 13 && Snapshot() == before, "Retorno alterou recursos");
    }

    private static void UpgradeEligibility()
    {
        EconomyRules rules = EconomyChecks.Rules();
        var save = new GameSaveData { Gold = 1000000 };
        Require(GameplayHudModel.UpgradeOrder.Distinct().Count() == 7, "Lista incompleta");
        foreach (UpgradeKind kind in GameplayHudModel.UpgradeOrder)
        {
            EconomyUpgradeRule rule = rules.Upgrade(kind);
            Require(GameplayHudModel.UpgradeUnlocked(save, rules, kind) == (rule.UnlockLevel == 0), "Requisito inventado");
        }
        save.Gold = 0;
        Require(!GameplayHudModel.CanBuyUpgrade(save, rules, UpgradeKind.Attack), "Botão habilitado sem ouro");
        save.Gold = int.MaxValue; save.AttackLevel = rules.Upgrade(UpgradeKind.Attack).MaximumLevel;
        Require(!GameplayHudModel.CanBuyUpgrade(save, rules, UpgradeKind.Attack), "Compra acima do teto");
        save.Characters[0].TotalExperience = rules.Experience.MaximumExperience;
        Require(GameplayHudModel.UpgradeUnlocked(save, rules, UpgradeKind.Repair), "Autorreparo nunca desbloqueia");
    }

    private static void NumberFormatting()
    {
        Require(GameplayHudModel.Number(6) == "6", "Escala de ATQ alterada");
        Require(GameplayHudModel.Number(6.5) == "6,5", "Separador incorreto");
        Require(GameplayHudModel.Number(15000) == "15K", "Abreviação incorreta");
        Require(GameplayHudModel.Number(double.NaN) == "—", "Valor não finito exposto");
    }

    private static void ChapterPosition()
    {
        Require(GameplayHudModel.CampaignPosition(1) == "CAPÍTULO 1 • FASE 1", "início incorreto");
        Require(GameplayHudModel.CampaignPosition(10) == "CAPÍTULO 1 • FASE 10", "fim do capítulo incorreto");
        Require(GameplayHudModel.CampaignPosition(11) == "CAPÍTULO 2 • FASE 1", "segundo capítulo incorreto");
        Require(GameplayHudModel.CampaignPosition(100) == "CAPÍTULO 10 • FASE 10", "fim da campanha incorreto");
    }

    private static void ManualSpecial()
    {
        var sim = new IdleCombatSimulation(EconomyChecks.Configuration(), new GameSaveData(), "prado_cristalino", 8);
        Require(!sim.TryActivateSpecial(), "Especial sem alvo/recarga");
        sim.Step(0.05f);
        sim.Run.SpecialCooldown = 0;
        Require(sim.TryActivateSpecial(), "Especial pronto recusado");
        Require(!sim.TryActivateSpecial(), "Toque repetido duplicou especial");
        Require(sim.Run.SpecialHitsRemaining == 4, "Padrão de quatro golpes alterado");
    }

    private static void AutoToggle()
    {
        var sim = new IdleCombatSimulation(EconomyChecks.Configuration(), new GameSaveData(), "prado_cristalino", 9);
        int shots = 0;
        sim.EventRaised += e => { if (e.Type == CombatEventType.DrillAttack) shots++; };
        sim.AutoAttackEnabled = false;
        for (int i = 0; i < 20; i++) sim.Step(0.05f);
        Require(shots == 0, "AUTO OFF dispara tiros básicos");
        sim.AutoAttackEnabled = true; sim.Step(0.05f);
        Require(shots > 0, "AUTO ON não retoma");
    }

    private static void ManualBasicAttack()
    {
        var sim = new IdleCombatSimulation(EconomyChecks.Configuration(), new GameSaveData(), "prado_cristalino", 9);
        int shots = 0;
        sim.EventRaised += e => { if (e.Type == CombatEventType.DrillAttack) shots++; };
        Require(!sim.TryManualBasicAttack(), "ataque manual permitido com AUTO ligado");
        sim.AutoAttackEnabled = false;
        Require(!sim.TryManualBasicAttack(), "ataque manual permitido sem alvo");
        sim.Step(.05f);
        Require(sim.TryManualBasicAttack() && shots == 1, "toque não iniciou ataque");
        Require(!sim.TryManualBasicAttack(), "toques duplicaram rajada ou ignoraram cadência");
        for (int i = 0; i < 20; i++) sim.Step(.05f);
        Require(shots == 2, "rajada manual não completou seus dois golpes");
        for (int i = 0; i < 50; i++) sim.Step(.05f);
        Require(shots == 2, "modo manual disparou sozinho");
        Require(sim.TryManualBasicAttack(), "cadência não liberou próximo toque");
    }

    private static void AtlasRectangles()
    {
        string root = EconomyChecks.Root;
        string source = File.ReadAllText(Path.Combine(root, "UnityProject/Assets/_Game/Scripts/Runtime/PrototypeGameUI.cs"));
        string pattern = "SliceUiAtlas\\(\"Art/UI/([^\"]+)\", new\\[\\]\\s*\\{(.*?)\\}, new\\[\\]\\s*\\{(.*?)\\}\\);";
        var blocks = System.Text.RegularExpressions.Regex.Matches(source, pattern, System.Text.RegularExpressions.RegexOptions.Singleline);
        Require(blocks.Count == 3, "Manifesto dos atlas não encontrado");
        foreach (System.Text.RegularExpressions.Match block in blocks)
        {
            string path = Path.Combine(root, "UnityProject/Assets/_Game/Resources/Art/UI", block.Groups[1].Value + ".png");
            byte[] bytes = File.ReadAllBytes(path);
            int width = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4));
            int height = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4));
            Require(File.ReadAllText(path + ".meta").Contains("nPOTScale: 0"), "Atlas redimensionado na importação: " + path);
            var rectangles = System.Text.RegularExpressions.Regex.Matches(block.Groups[3].Value, @"new RectInt\((\d+), (\d+), (\d+), (\d+)\)");
            foreach (System.Text.RegularExpressions.Match rectangle in rectangles)
            {
                int x = int.Parse(rectangle.Groups[1].Value), y = int.Parse(rectangle.Groups[2].Value);
                int w = int.Parse(rectangle.Groups[3].Value), h = int.Parse(rectangle.Groups[4].Value);
                Require(w > 0 && h > 0 && x + w <= width && y + h <= height, "Recorte fora da imagem: " + path);
            }
        }
    }
}
