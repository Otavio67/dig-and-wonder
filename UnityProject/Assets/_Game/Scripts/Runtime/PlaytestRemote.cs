#if DW_PLAYTEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DigAndWonder
{
    /// <summary>
    /// Controle remoto da build de teste (define DW_PLAYTEST), nunca compilado no jogo distribuído.
    /// Lê cmd.txt em -dwDir, executa um comando por linha com cliques reais do EventSystem e responde em out.txt.
    /// </summary>
    public sealed class PlaytestRemote : MonoBehaviour
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private readonly List<string> errors = new List<string>();
        private string directory;
        private float smoothedFrame = .016f;

        public static string Argument(string name, string fallback = null)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return fallback;
        }

        public static string SaveDirectory => Path.Combine(Argument("-dwDir", Application.persistentDataPath), "save");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (Argument("-dwDir") == null) { Debug.LogError("Build de teste exige -dwDir."); Application.Quit(); return; }
            var host = new GameObject("Playtest remote");
            DontDestroyOnLoad(host);
            host.AddComponent<PlaytestRemote>();
        }

        /// <summary>-dwStage N cria um perfil plausível de quem acabou de chegar à fase N.</summary>
        public static void Seed(GameSaveData save, EconomyRules rules, CharacterExperienceRules xp, StageCombatData[] stages)
        {
            int stage = Mathf.Clamp(int.Parse(Argument("-dwStage", "1"), Inv), 1, rules.MaximumStage);
            if (stage < 2) return;
            save.CampaignStage = stage;
            save.HighestClearedStage = stage - 1;
            save.UnlockedStageId = stages[(stage - 1) / 10 % stages.Length].Id;
            int Level(UpgradeKind kind, float value) => Mathf.Clamp((int)value, 0, rules.Upgrade(kind).MaximumLevel);
            save.AttackLevel = Level(UpgradeKind.Attack, stage * 1.05f);
            save.HealthLevel = Level(UpgradeKind.Health, stage * 1.05f);
            save.SpecialLevel = Level(UpgradeKind.Special, stage * .25f);
            save.CriticalChanceLevel = Level(UpgradeKind.CriticalChance, stage * .25f);
            save.CriticalDamageLevel = Level(UpgradeKind.CriticalDamage, stage * .18f);
            save.AttackSpeedLevel = Level(UpgradeKind.AttackSpeed, stage * .2f);
            save.RepairLevel = Level(UpgradeKind.Repair, stage * .2f);
            save.Gold = rules.NormalGold(stage) * 30;
            save.Crystals = stage * 5;
            save.Keys = save.Chests = 2;
            EconomyProgression.RecordChestStage(save, Math.Max(1, (stage - 1) / 5 * 5), 2);
            for (int i = 1; i < stage; i++)
            {
                DiscoveryCatalog.TryAward(save, i);
                CharacterProgression.Award(save, save.EquippedCharacterId, xp, rules.ExperienceReward(i, false, xp) * 12);
            }
        }

        private void Awake()
        {
            directory = Argument("-dwDir");
            Directory.CreateDirectory(directory);
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (type != LogType.Log && errors.Count < 200) errors.Add(type + ": " + message + (type == LogType.Exception ? "\n" + stack : ""));
            };
            StartCoroutine(Listen());
        }

        private void Update() => smoothedFrame = Mathf.Lerp(smoothedFrame, Time.unscaledDeltaTime, .05f);

        private IEnumerator Listen()
        {
            string command = Path.Combine(directory, "cmd.txt"), output = Path.Combine(directory, "out.txt");
            while (true)
            {
                if (!File.Exists(command)) { yield return null; continue; }
                string[] lines = File.ReadAllLines(command);
                File.Delete(command);
                var log = new StringBuilder();
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0) continue;
                    log.AppendLine("> " + line);
                    IEnumerator step = Execute(line.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries), log);
                    while (true)
                    {
                        bool more;
                        try { more = step.MoveNext(); }
                        catch (Exception e) { log.AppendLine("ERRO " + e.Message); break; }
                        if (!more) break;
                        yield return step.Current;
                    }
                }
                File.WriteAllText(output + ".tmp", log.ToString(), new UTF8Encoding(false));
                if (File.Exists(output)) File.Delete(output);
                File.Move(output + ".tmp", output);
            }
        }

        private IEnumerator Execute(string[] parts, StringBuilder log)
        {
            string rest = parts.Length > 1 ? parts[1].Trim() : "";
            string[] words = rest.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            switch (parts[0].ToLowerInvariant())
            {
                case "wait": yield return new WaitForSecondsRealtime(Mathf.Min(60f, Number(words[0]))); break;
                case "speed": Time.timeScale = Mathf.Clamp(Number(words[0]), 0f, 12f); break;
                case "shot": yield return Shot(words[0], words.Length > 1 ? (int)Number(words[1]) : 1); log.AppendLine("salvo " + words[0] + ".png"); break;
                case "burst": // burst nome quadros intervalo
                    for (int i = 0; i < Mathf.Min(16, (int)Number(words[1])); i++)
                    {
                        yield return Shot(words[0] + "-" + i.ToString("00"), 1);
                        yield return new WaitForSecondsRealtime(Number(words[2]));
                    }
                    log.AppendLine("salvos " + words[0] + "-NN.png");
                    break;
                case "tap": yield return Tap(new Vector2(Number(words[0]), Screen.height - Number(words[1])), log); break;
                case "drag": yield return Drag(new Vector2(Number(words[0]), Screen.height - Number(words[1])), new Vector2(Number(words[2]), Screen.height - Number(words[3])), log); break;
                case "click":
                    // Área menor primeiro: o botão específico ganha do fundo clicável de uma janela.
                    Button[] matches = Buttons().Where(b => Matches(b, rest) || b.name == rest)
                        .OrderBy(b => ((RectTransform)b.transform).rect.width * ((RectTransform)b.transform).rect.height).ToArray();
                    if (matches.Length == 0) { log.AppendLine("nenhum botão visível com \"" + rest + "\""); break; }
                    if (matches.Length > 1) log.AppendLine(matches.Length + " botões combinam; usei o primeiro. Use tap x y para outro.");
                    yield return Tap(Center(matches[0]), log);
                    break;
                case "ui": Describe(log); break;
                case "state": State(log); break;
                case "audio": // audio segundos: conta o que tocou e mede a mistura; 0 mostra o total desde a abertura
                    var before = Number(words[0]) > 0f ? (int[])GameAudio.PlayCount.Clone() : new int[GameAudio.PlayCount.Length];
                    var samples = new float[1024];
                    float peak = 0f; double energy = 0; int read = 0;
                    for (float end = Time.realtimeSinceStartup + Number(words[0]); Time.realtimeSinceStartup < end;)
                    {
                        AudioListener.GetOutputData(samples, 0);
                        foreach (float v in samples) { peak = Mathf.Max(peak, Mathf.Abs(v)); energy += v * v; }
                        read += samples.Length;
                        yield return null;
                    }
                    for (int i = 0; i < before.Length; i++) log.Append((GameSound)i + " " + (GameAudio.PlayCount[i] - before[i]) + "  ");
                    log.AppendLine("motor " + GameAudio.EngineLevel.ToString("0.00", Inv) + "  mina " + GameAudio.MineMusicLevel.ToString("0.00", Inv) + "  guardiao " + GameAudio.GuardianMusicLevel.ToString("0.00", Inv) + "  pico " + peak.ToString("0.00", Inv) + "  rms " + Math.Sqrt(energy / Math.Max(1, read)).ToString("0.000", Inv) + "  volume " + AudioListener.volume.ToString("0.0", Inv));
                    break;
                case "size": Screen.SetResolution((int)Number(words[0]), (int)Number(words[1]), false); yield return new WaitForSecondsRealtime(.5f); break;
                case "errors": log.AppendLine(errors.Count == 0 ? "sem erros ou avisos" : string.Join("\n", errors.Distinct())); break;
                case "quit": Application.Quit(); break;
                default: log.AppendLine("comando desconhecido"); break;
            }
        }

        private static float Number(string text) => float.Parse(text, Inv);

        private IEnumerator Shot(string name, int scale)
        {
            string path = Path.Combine(directory, name + ".png");
            if (File.Exists(path)) File.Delete(path);
            yield return new WaitForEndOfFrame();
            Texture2D image = ScreenCapture.CaptureScreenshotAsTexture(Mathf.Clamp(scale, 1, 3));
            File.WriteAllBytes(path, image.EncodeToPNG());
            Destroy(image);
        }

        private static IEnumerable<Button> Buttons() => FindObjectsByType<Button>(FindObjectsSortMode.None)
            .Where(b => b.isActiveAndEnabled && OnScreen(Center(b))).OrderByDescending(b => Center(b).y);
        private static bool OnScreen(Vector2 p) => p.x >= 0 && p.y >= 0 && p.x <= Screen.width && p.y <= Screen.height;
        private static Vector2 Center(Component c)
        {
            var corners = new Vector3[4];
            ((RectTransform)c.transform).GetWorldCorners(corners);
            return (corners[0] + corners[2]) * .5f;
        }
        private static string Text(Component c) => string.Join(" ", c.GetComponentsInChildren<TMP_Text>().Select(t => t.text.Replace("\n", " ")).Where(t => t.Trim().Length > 0));
        private static bool Matches(Button b, string query) => string.Equals(b.name, query, StringComparison.OrdinalIgnoreCase) ||
            Text(b).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

        private static PointerEventData Pointer(Vector2 position, out GameObject hit)
        {
            var data = new PointerEventData(EventSystem.current) { position = position, pressPosition = position, button = PointerEventData.InputButton.Left };
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, results);
            hit = results.Count > 0 ? results[0].gameObject : null;
            if (hit != null) data.pointerCurrentRaycast = data.pointerPressRaycast = results[0];
            return data;
        }

        private static IEnumerator Tap(Vector2 position, StringBuilder log)
        {
            PointerEventData data = Pointer(position, out GameObject hit);
            if (hit == null) { log.AppendLine("toque caiu no vazio"); yield break; }
            GameObject target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit);
            ExecuteEvents.ExecuteHierarchy(hit, data, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(.06f);
            ExecuteEvents.ExecuteHierarchy(hit, data, ExecuteEvents.pointerUpHandler);
            if (target == null) { log.AppendLine("toque bloqueado por \"" + hit.name + "\" (sem ação)"); yield break; }
            var button = target.GetComponent<Button>();
            log.AppendLine("tocou \"" + target.name + "\" [" + Text(target.transform) + "]" + (button != null && !button.interactable ? " DESABILITADO" : ""));
            ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
            yield return new WaitForSecondsRealtime(.3f);
        }

        private static IEnumerator Drag(Vector2 from, Vector2 to, StringBuilder log)
        {
            PointerEventData data = Pointer(from, out GameObject hit);
            GameObject target = hit == null ? null : ExecuteEvents.GetEventHandler<IDragHandler>(hit);
            if (target == null) { log.AppendLine("nada arrastável ali"); yield break; }
            ExecuteEvents.Execute(target, data, ExecuteEvents.initializePotentialDrag);
            ExecuteEvents.Execute(target, data, ExecuteEvents.beginDragHandler);
            for (int i = 1; i <= 10; i++)
            {
                Vector2 next = Vector2.Lerp(from, to, i / 10f);
                data.delta = next - data.position;
                data.position = next;
                ExecuteEvents.Execute(target, data, ExecuteEvents.dragHandler);
                yield return null;
            }
            ExecuteEvents.Execute(target, data, ExecuteEvents.endDragHandler);
            log.AppendLine("arrastou \"" + target.name + "\"");
            yield return new WaitForSecondsRealtime(.3f);
        }

        private static void Describe(StringBuilder log)
        {
            log.AppendLine("BOTÕES (x y a partir do canto superior esquerdo)");
            foreach (Button b in Buttons())
            {
                Vector2 c = Center(b);
                Pointer(c, out GameObject hit);
                bool reachable = hit != null && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit) == b.gameObject;
                if (!reachable) continue;
                log.AppendLine((int)c.x + " " + (int)(Screen.height - c.y) + " \"" + b.name + "\" [" + Text(b) + "]" + (b.interactable ? "" : " DESABILITADO"));
            }
        }

        private void State(StringBuilder log)
        {
            var driver = FindFirstObjectByType<AutoBattleDriver>();
            log.AppendLine("fps " + (1f / Mathf.Max(.0001f, smoothedFrame)).ToString("0", Inv) + "  velocidade " + Time.timeScale.ToString(Inv) + "  tela " + Screen.width + "x" + Screen.height + "  erros " + errors.Count);
            GameSaveData p = driver == null ? null : driver.Profile;
            if (p == null) { log.AppendLine("perfil ainda não carregado"); return; }
            log.AppendLine("ouro " + p.Gold + "  cristais " + p.Crystals + "  baús " + p.Chests + "  chaves " + p.Keys + "  fase da campanha " + p.CampaignStage + "  maior vencida " + p.HighestClearedStage + "  broca " + p.EquippedCharacterId + "  nível " + driver.CurrentCharacterLevel.Level);
            log.AppendLine("ATQ " + p.AttackLevel + " VIDA " + p.HealthLevel + " ESP " + p.SpecialLevel + " CRIT " + p.CriticalChanceLevel + "/" + p.CriticalDamageLevel + " CAD " + p.AttackSpeedLevel + " REP " + p.RepairLevel);
            IdleCombatSimulation sim = driver.Simulation;
            if (sim == null || sim.Run == null) { log.AppendLine("sem tentativa"); return; }
            log.AppendLine("tentativa: fase " + sim.Run.CampaignStage + (sim.Run.IsTraining ? " (treino)" : "") + "  vida " + sim.PlayerHealth.ToString("0", Inv) + "/" + sim.PlayerMaximumHealth.ToString("0", Inv) + "  tempo " + sim.Run.ElapsedSeconds.ToString("0.0", Inv) + "  onda " + sim.Run.WavesSpawned + "  auto " + sim.AutoAttackEnabled + (sim.Run.IsPlayerDefeated ? "  DERROTADO" : "") + (sim.Run.IsStageCleared ? "  VENCIDA" : ""));
            foreach (EnemySnapshot e in sim.Enemies) log.AppendLine("inimigo " + e.VisualId + " " + e.Archetype + (e.IsBoss ? " CHEFE" : "") + " vida " + e.Health.ToString("0", Inv));
        }
    }

    /// <summary>Na build de teste substitui UnityEngine.PlayerPrefs neste namespace: cada instância tem suas preferências.</summary>
    internal static class PlayerPrefs
    {
        private static Dictionary<string, string> values;
        private static string FilePath => Path.Combine(PlaytestRemote.SaveDirectory, "prefs.json");
        private static Dictionary<string, string> Values => values ?? (values = File.Exists(FilePath)
            ? Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(FilePath)) : new Dictionary<string, string>());
        public static string GetString(string key, string fallback) => Values.TryGetValue(key, out string value) ? value : fallback;
        public static void SetString(string key, string value) => Values[key] = value;
        public static bool HasKey(string key) => Values.ContainsKey(key);
        public static void SetInt(string key, int value) => Values[key] = value.ToString(CultureInfo.InvariantCulture);
        public static float GetFloat(string key, float fallback) => Values.TryGetValue(key, out string value) ? float.Parse(value, CultureInfo.InvariantCulture) : fallback;
        public static void SetFloat(string key, float value) => Values[key] = value.ToString(CultureInfo.InvariantCulture);
        public static void Save()
        {
            Directory.CreateDirectory(PlaytestRemote.SaveDirectory);
            File.WriteAllText(FilePath, Newtonsoft.Json.JsonConvert.SerializeObject(Values));
        }
    }
}
#endif
