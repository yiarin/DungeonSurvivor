using UnityEngine;

namespace DungeonSurvivor
{
    /// <summary>
    /// 音频管理器：控制多场景 BGM 循环/淡入淡出/降音（主菜单、普通战斗、Boss 战）与 SFX 并发播放，支持三路音量持久化。
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public const string BgmMenu = "BGM_Menu";
        public const string BgmBattle = "BGM_Battle";
        public const string BgmBoss = "BGM_Boss";

        private const float BgmHeadroomScale = 0.56f; // 结合 BGM/SFX 实测响度预留余量，优先保证像素音效清晰度
        private const float FadeHalfDuration = 0.42f; // 淡出 + 淡入总计约 0.84 秒
        private const float DuckSmoothSpeed = 6.0f;

        private AudioSource bgmSource;
        private AudioSource[] sfxSources;
        private int sfxIndex;

        private string activeBgmKey;
        private string pendingBgmKey;
        private AudioClip pendingBgmClip;
        private bool isFadingOut;
        private float fadeFactor = 1f;
        private float currentDuck = 1f;
        private float targetDuck = 1f;

        public float MasterVolume { get; private set; } = 0.8f;
        public float BgmVolume { get; private set; } = 0.5f;
        public float SfxVolume { get; private set; } = 0.75f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;

            sfxSources = new AudioSource[12];
            for (int i = 0; i < sfxSources.Length; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.loop = false;
                src.playOnAwake = false;
                sfxSources[i] = src;
            }

            LoadVolumesFromSave();
        }

        private void Update()
        {
            if (bgmSource == null) return;
            float dt = Time.unscaledDeltaTime;

            // 平滑更新鸭音系数（暂停、商店、升级、宝箱界面适当降低音量）
            if (!Mathf.Approximately(currentDuck, targetDuck))
            {
                currentDuck = Mathf.MoveTowards(currentDuck, targetDuck, DuckSmoothSpeed * dt);
            }

            // 平滑处理 BGM 淡出 -> 切轨 -> 淡入（使用 unscaledDeltaTime，暂停时不受影响）
            if (isFadingOut)
            {
                fadeFactor = Mathf.MoveTowards(fadeFactor, 0f, dt / FadeHalfDuration);
                if (fadeFactor <= 0.001f)
                {
                    isFadingOut = false;
                    SwitchToPendingClip();
                }
            }
            else if (fadeFactor < 1f)
            {
                fadeFactor = Mathf.MoveTowards(fadeFactor, 1f, dt / FadeHalfDuration);
            }

            ApplyVolumes();
        }

        public void LoadVolumesFromSave()
        {
            var data = SaveManager.Data;
            MasterVolume = Mathf.Clamp01(data.masterVolume);
            BgmVolume = Mathf.Clamp01(data.bgmVolume);
            SfxVolume = Mathf.Clamp01(data.sfxVolume);
            ApplyVolumes();
        }

        public void SetVolumes(float master, float bgm, float sfx)
        {
            MasterVolume = Mathf.Clamp01(master);
            BgmVolume = Mathf.Clamp01(bgm);
            SfxVolume = Mathf.Clamp01(sfx);
            ApplyVolumes();

            SaveManager.Data.masterVolume = MasterVolume;
            SaveManager.Data.bgmVolume = BgmVolume;
            SaveManager.Data.sfxVolume = SfxVolume;
            SaveManager.Save();
        }

        public void SetBgmDuckFactor(float factor)
        {
            targetDuck = Mathf.Clamp(factor, 0.1f, 1f);
        }

        private void ApplyVolumes()
        {
            if (bgmSource != null)
                bgmSource.volume = MasterVolume * BgmVolume * BgmHeadroomScale * currentDuck * fadeFactor;
        }

        public void PlayBgm(string clipName = BgmMenu)
        {
            if (string.IsNullOrEmpty(clipName)) return;

            // 已在播放同一首或已计划切换至同一首时，不重复从头播放
            if (activeBgmKey == clipName && !isFadingOut && bgmSource != null && bgmSource.isPlaying)
                return;
            if (isFadingOut && pendingBgmKey == clipName)
                return;

            var clip = ArtLibrary.GetAudio(clipName);
            if (clip == null)
            {
                // 音乐资源尚未放入时安全静默处理，不报错
                return;
            }

            if (bgmSource.isPlaying && bgmSource.clip != null && bgmSource.clip != clip)
            {
                pendingBgmKey = clipName;
                pendingBgmClip = clip;
                isFadingOut = true;
            }
            else
            {
                activeBgmKey = clipName;
                pendingBgmKey = null;
                pendingBgmClip = null;
                isFadingOut = false;
                bgmSource.clip = clip;
                fadeFactor = 0f;
                ApplyVolumes();
                bgmSource.Play();
            }
        }

        private void SwitchToPendingClip()
        {
            if (pendingBgmClip == null)
            {
                bgmSource.Stop();
                activeBgmKey = null;
                return;
            }

            activeBgmKey = pendingBgmKey;
            bgmSource.clip = pendingBgmClip;
            pendingBgmKey = null;
            pendingBgmClip = null;
            fadeFactor = 0f;
            ApplyVolumes();
            bgmSource.Play();
        }

        public void PlaySfx(string clipName, float volumeScale = 1f)
        {
            if (MasterVolume <= 0.001f || SfxVolume <= 0.001f) return;
            var clip = ArtLibrary.GetAudio(clipName);
            if (clip == null) return;

            var src = sfxSources[sfxIndex];
            sfxIndex = (sfxIndex + 1) % sfxSources.Length;
            src.pitch = Random.Range(0.95f, 1.05f);
            src.PlayOneShot(clip, MasterVolume * SfxVolume * volumeScale);
        }
    }
}
