using System.Collections.Generic;
using UnityEngine;

namespace DigAndWonder
{
    public enum GameSound { Tiro, Impacto, Critico, Especial, Derrotado, Chefe, Dano, Moeda, Melhoria, Botao, Bau }

    /// <summary>
    /// Toca os efeitos aprovados em 26/12/2026. As variações ficam em Resources/Audio como nome_1, nome_2…
    /// O equilíbrio entre os sons já está nos arquivos; o volume geral é o AudioListener das Configurações.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        private const float Master = .68f;
        private const int VoiceCount = 20;
        // As duas faixas têm a mesma intensidade medida (-20 LUFS): um só valor as mantém atrás dos golpes.
        private const float MusicMaster = .45f;
        private const float MusicMenuLevel = .6f;
        private const string MusicKey = "dw.musicVolume";
        // Tempo mínimo entre repetições, na ordem do enum: evita o som embolar em rajadas e golpes em área.
        private static readonly float[] MinimumGap = { .09f, .07f, .12f, .4f, .09f, .5f, .15f, .05f, .08f, .04f, .5f };

        private static GameAudio instance;
        private readonly AudioClip[][] clips = new AudioClip[MinimumGap.Length][];
        private readonly float[] nextTime = new float[MinimumGap.Length];
        private readonly int[] lastClip = new int[MinimumGap.Length];
        private readonly AudioSource[] voices = new AudioSource[VoiceCount];
        private readonly float[] voiceFree = new float[VoiceCount];
        private AudioSource engine;
        private AutoBattleDriver driver;
        private float engineLevel;
        private AudioSource mineMusic, guardianMusic;
        private float mineLevel, guardianLevel, musicFocus = MusicMenuLevel, musicVolume = 1f;

        /// <summary>Quantas vezes cada som tocou; usado só na conferência da build de teste.</summary>
        public static readonly int[] PlayCount = new int[MinimumGap.Length];
        public static float EngineLevel => instance == null ? 0f : instance.engineLevel;

        public static float MineMusicLevel => instance == null ? 0f : instance.mineMusic.volume;
        public static float GuardianMusicLevel => instance == null ? 0f : instance.guardianMusic.volume;

        /// <summary>Volume só da música, de 0 a 1, salvo no aparelho. O geral continua valendo por cima.</summary>
        public static float MusicVolume
        {
            get => instance == null ? 1f : instance.musicVolume;
            set
            {
                if (instance == null) return;
                instance.musicVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicKey, instance.musicVolume);
                PlayerPrefs.Save();
            }
        }

        public static void Install(GameObject host, AutoBattleDriver battle)
        {
            if (instance != null) return;
            if (FindFirstObjectByType<AudioListener>() == null) host.AddComponent<AudioListener>();
            instance = host.AddComponent<GameAudio>();
            instance.Build(battle);
        }

        private void Build(AutoBattleDriver battle)
        {
            driver = battle;
            // Direto na fonte: a Oficina compra com a tela da mina desligada.
            driver.CombatEventRaised += Handle;
            for (int i = 0; i < clips.Length; i++)
            {
                string sound = ((GameSound)i).ToString().ToLowerInvariant();
                var found = new List<AudioClip>();
                for (int n = 1; n <= 4; n++)
                {
                    AudioClip clip = Resources.Load<AudioClip>("Audio/" + sound + "_" + n);
                    if (clip != null) found.Add(clip);
                }
                if (found.Count == 0) Debug.LogWarning("Som ausente: " + sound);
                clips[i] = found.ToArray();
                lastClip[i] = -1;
            }
            for (int i = 0; i < voices.Length; i++) voices[i] = NewSource();
            engine = NewSource();
            engine.clip = Resources.Load<AudioClip>("Audio/motor_1");
            engine.loop = true;
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
            mineMusic = NewMusic("musica_mina");
            guardianMusic = NewMusic("musica_guardiao");
        }

        private AudioSource NewMusic(string file)
        {
            AudioSource source = NewSource();
            source.clip = Resources.Load<AudioClip>("Audio/" + file);
            if (source.clip == null) Debug.LogWarning("Música ausente: " + file);
            source.loop = true;
            source.volume = 0f;
            return source;
        }

        private AudioSource NewSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        public static void Play(GameSound sound, float volume = 1f, float delay = 0f)
        {
            if (instance != null) instance.PlayInternal((int)sound, volume, delay);
        }

        private void PlayInternal(int sound, float volume, float delay)
        {
            AudioClip[] options = clips[sound];
            float at = Time.unscaledTime + delay;
            if (options.Length == 0 || at < nextTime[sound]) return;
            int voice = 0;
            for (int i = 1; i < voices.Length; i++) if (voiceFree[i] < voiceFree[voice]) voice = i;
            // Todas ocupadas: um som comum não corta outro; os raros tomam o lugar do que acaba antes.
            if (voiceFree[voice] > Time.unscaledTime && sound != (int)GameSound.Chefe && sound != (int)GameSound.Especial) return;

            int pick = Random.Range(0, options.Length);
            if (options.Length > 1 && pick == lastClip[sound]) pick = (pick + 1) % options.Length;
            lastClip[sound] = pick;
            nextTime[sound] = at + MinimumGap[sound];
            voiceFree[voice] = at + options[pick].length;
            AudioSource source = voices[voice];
            source.Stop();
            source.clip = options[pick];
            source.volume = Master * volume;
            source.pitch = Random.Range(.97f, 1.03f);
            if (delay > 0f) source.PlayDelayed(delay); else source.Play();
            PlayCount[sound]++;
        }

        /// <summary>Traduz os eventos reais da luta em som.</summary>
        private static void Handle(CombatEvent e)
        {
            switch (e.Type)
            {
                case CombatEventType.DrillAttack: Play(GameSound.Tiro); break;
                case CombatEventType.SpecialStarted: Play(GameSound.Especial); break;
                case CombatEventType.Hit:
                    if (e.Text == "CRÍTICO!") Play(GameSound.Critico);
                    else Play(GameSound.Impacto, e.Text == "Estilhaço magnético" ? .5f : 1f);
                    break;
                case CombatEventType.PlayerDamaged: Play(GameSound.Dano); break;
                case CombatEventType.EnemyDefeated: Play(GameSound.Derrotado); break;
                case CombatEventType.BossDefeated: Play(GameSound.Chefe); break;
                case CombatEventType.GoldAwarded:
                    if (e.Text == "Ouro de consolação") break;
                    // Acompanha a chegada das moedas à carteira, não a saída.
                    int coins = e.Text == "Bônus de fase" ? 6 : Mathf.Clamp(Mathf.CeilToInt(e.Amount), 1, 4);
                    for (int i = 0; i < coins; i++) Play(GameSound.Moeda, .8f, .58f + i * .06f);
                    break;
                case CombatEventType.UpgradePurchased:
                case CombatEventType.CharacterEquipped:
                    Play(GameSound.Melhoria);
                    break;
                case CombatEventType.EconomyChanged:
                    // Baú e caixa têm som próprio, no momento em que a tampa abre.
                    if (e.Text == "Poder melhorado" || e.Text == "Chave comprada" || e.Text == "Reserva de ouro comprada") Play(GameSound.Melhoria);
                    break;
            }
        }

        private void Update()
        {
            UpdateMusic();
            UpdateEngine();
        }

        /// <summary>Guardião de fim de capítulo vivo na luta. O minichefe da fase 5 cai rápido demais para trocar a música.</summary>
        private bool GuardianAlive()
        {
            IdleCombatSimulation sim = driver == null ? null : driver.Simulation;
            if (sim == null || !sim.IsActive || sim.Run.CampaignStage % 10 != 0) return false;
            for (int i = 0; i < sim.Enemies.Count; i++) if (sim.Enemies[i].IsBoss && sim.Enemies[i].Health > 0f) return true;
            return false;
        }

        private void UpdateMusic()
        {
            bool guardian = GuardianAlive();
            // Quadro travado no carregamento não pode pular a passagem suave.
            float step = Mathf.Min(Time.unscaledDeltaTime, .05f);
            mineLevel = Mathf.MoveTowards(mineLevel, guardian ? 0f : 1f, step * (guardian ? 2f : .7f));
            guardianLevel = Mathf.MoveTowards(guardianLevel, guardian ? 1f : 0f, step * (guardian ? 2.5f : .8f));
            musicFocus = Mathf.MoveTowards(musicFocus, driver != null && driver.IsFighting ? 1f : MusicMenuLevel, step * .5f);
            float volume = MusicMaster * musicFocus * musicVolume;
            // A mina continua de onde parou; o guardião sempre abre do começo.
            Drive(mineMusic, mineLevel, volume, true);
            Drive(guardianMusic, guardianLevel, volume, false);
        }

        private static void Drive(AudioSource source, float level, float volume, bool resume)
        {
            source.volume = level * volume;
            if (source.clip == null) return;
            if (level > 0f && !source.isPlaying) { source.UnPause(); if (!source.isPlaying) source.Play(); }
            else if (level <= 0f && source.isPlaying) { if (resume) source.Pause(); else source.Stop(); }
        }

        private void UpdateEngine()
        {
            if (engine.clip == null) return;
            bool running = driver != null && driver.IsFighting;
            engineLevel = Mathf.MoveTowards(engineLevel, running ? 1f : 0f, Time.unscaledDeltaTime * (running ? 2.5f : 1.2f));
            if (engineLevel <= 0f) { if (engine.isPlaying) engine.Stop(); return; }
            engine.volume = Master * engineLevel;
            // A rotação cai junto quando a broca para.
            engine.pitch = .6f + .4f * engineLevel;
            if (!engine.isPlaying) engine.Play();
        }

        private void OnDestroy()
        {
            if (driver != null) driver.CombatEventRaised -= Handle;
            if (instance == this) instance = null;
        }
    }
}
