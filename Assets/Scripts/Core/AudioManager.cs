using UnityEngine;

namespace DungeonSurvivor
{
    /// <summary>
    /// 音频管理器：控制 BGM 循环与 SFX 并发播放，支持主音量/音乐/音效独立调节并持久化。
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource bgmSource;
        private AudioSource[] sfxSources;
        private int sfxIndex;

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

        private void ApplyVolumes()
        {
            if (bgmSource != null)
                bgmSource.volume = MasterVolume * BgmVolume;
        }

        public void PlayBgm(string clipName = "BG")
        {
            var clip = ArtLibrary.GetAudio(clipName);
            if (clip == null) return;
            if (bgmSource.clip == clip && bgmSource.isPlaying) return;
            bgmSource.clip = clip;
            bgmSource.volume = MasterVolume * BgmVolume;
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
