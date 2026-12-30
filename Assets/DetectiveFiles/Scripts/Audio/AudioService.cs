using DetectiveFiles.Save;
using UnityEngine;

namespace DetectiveFiles.Audio
{
    public sealed class AudioService : MonoBehaviour
    {
        public const string AmbientStudy = "ambient_study";
        public const string AmbientCorridor = "ambient_corridor";
        public const string AmbientTerrace = "ambient_terrace";
        public const string SfxTap = "sfx_ui_tap";
        public const string SfxCardFlip = "sfx_card_flip";
        public const string SfxPinGlint = "sfx_pin_glint";
        public const string SfxLogged = "sfx_evidence_logged";
        public const string SfxUv = "sfx_uv_toggle";
        public const string SfxBeep = "sfx_device_beep";
        public const string SfxUnlock = "sfx_vault_unlock";
        public const string SfxError = "sfx_vault_error";
        public const string SfxContradiction = "sfx_contradiction";
        public const string SfxLinkValid = "sfx_link_valid";
        public const string SfxLinkInvalid = "sfx_link_invalid";
        public const string SfxTimeline = "sfx_timeline_verified";
        public const string SfxVerdict = "sfx_case_verdict";

        const float CrossfadeSeconds = 0.85f;

        static AudioService _instance;
        AudioSource _ambientA;
        AudioSource _ambientB;
        AudioSource _sfx;
        string _currentBed;
        float _ambientGain = 0.35f;
        float _sfxGain = 0.7f;
        float _mix = 1f;
        bool _fading;
        AudioSource _from;
        AudioSource _to;

        public static AudioService Instance => _instance;

        public static AudioService Ensure()
        {
            if (_instance != null)
                return _instance;
            if (!Application.isPlaying)
                return null;

            var existing = FindAnyObjectByType<AudioService>();
            if (existing != null)
            {
                _instance = existing;
                existing.Build();
                return existing;
            }

            var go = new GameObject("NoirAudioService");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<AudioService>();
            _instance.Build();
            return _instance;
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            Build();
        }

        void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }

        void Build()
        {
            if (_ambientA != null)
                return;
            _ambientA = CreateSource("ambient-a", true);
            _ambientB = CreateSource("ambient-b", true);
            _sfx = CreateSource("sfx", false);
            _from = _ambientA;
            _to = _ambientB;
            if (FindAnyObjectByType<AudioListener>() == null)
                gameObject.AddComponent<AudioListener>();
        }

        AudioSource CreateSource(string name, bool loop)
        {
            var child = new GameObject(name);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.priority = loop ? 64 : 128;
            return source;
        }

        public static void ApplySettings(GameSettings settings)
        {
            var service = _instance;
            if (service == null)
                return;
            var muted = settings != null && settings.isMuted;
            service._ambientGain = MixGain(settings == null ? 0.35f : settings.ambientVolume, muted);
            service._sfxGain = MixGain(settings == null ? 0.7f : settings.sfxVolume, muted);
            if (service._sfx != null)
                service._sfx.volume = service._sfxGain;
            service.ApplyAmbientVolumes();
        }

        public static void PlayAmbient(string id)
        {
            Ensure()?.Crossfade(id);
        }

        public static void PlayAmbientFor(AppScreen screen, string sceneId)
        {
            PlayAmbient(BedFor(screen, sceneId));
        }

        public static string BedFor(AppScreen screen, string sceneId)
        {
            if (screen == AppScreen.Location || screen == AppScreen.Inspect || screen == AppScreen.Forensic || screen == AppScreen.Device)
            {
                if (sceneId == "corridor") return AmbientCorridor;
                if (sceneId == "terrace") return AmbientTerrace;
                return AmbientStudy;
            }

            return AmbientStudy;
        }

        public static void PlaySfx(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return;
            Ensure()?.OneShot(id);
        }

        public static void PlayTap() => PlaySfx(SfxTap);
        public static void PlayCardFlip() => PlaySfx(SfxCardFlip);
        public static void PlayPinGlint() => PlaySfx(SfxPinGlint);
        public static void PlayLogged() => PlaySfx(SfxLogged);
        public static void PlayUv() => PlaySfx(SfxUv);
        public static void PlayBeep() => PlaySfx(SfxBeep);
        public static void PlayUnlock() => PlaySfx(SfxUnlock);
        public static void PlayError() => PlaySfx(SfxError);
        public static void PlayContradiction() => PlaySfx(SfxContradiction);
        public static void PlayLinkValid() => PlaySfx(SfxLinkValid);
        public static void PlayLinkInvalid() => PlaySfx(SfxLinkInvalid);
        public static void PlayTimeline() => PlaySfx(SfxTimeline);
        public static void PlayVerdict() => PlaySfx(SfxVerdict);

        public static float MixGain(float volume, bool muted)
        {
            return muted ? 0f : Mathf.Clamp01(volume);
        }

        public static AudioClip LoadClip(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return null;
            return Resources.Load<AudioClip>("Audio/" + id);
        }

        void Crossfade(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id == _currentBed)
                return;
            var clip = LoadClip(id);
            if (clip == null)
                return;

            Build();
            if (_from.clip == null)
            {
                _from.clip = clip;
                _from.volume = _ambientGain;
                _from.Play();
                _to.Stop();
                _to.volume = 0f;
                _mix = 1f;
                _fading = false;
                _currentBed = id;
                return;
            }

            _to.clip = clip;
            _to.volume = 0f;
            _to.time = 0f;
            _to.Play();
            _mix = 0f;
            _fading = true;
            _currentBed = id;
        }

        void OneShot(string id)
        {
            var clip = LoadClip(id);
            if (clip == null || _sfx == null)
                return;
            _sfx.PlayOneShot(clip, _sfxGain);
        }

        void Update()
        {
            if (!_fading)
                return;
            _mix = Mathf.MoveTowards(_mix, 1f, Time.unscaledDeltaTime / CrossfadeSeconds);
            ApplyAmbientVolumes();
            if (_mix < 1f)
                return;
            _from.Stop();
            _from.clip = null;
            var swap = _from;
            _from = _to;
            _to = swap;
            _fading = false;
        }

        void ApplyAmbientVolumes()
        {
            if (_from == null || _to == null)
                return;
            if (_fading)
            {
                _from.volume = (1f - _mix) * _ambientGain;
                _to.volume = _mix * _ambientGain;
            }
            else if (_from.isPlaying)
            {
                _from.volume = _ambientGain;
                _to.volume = 0f;
            }
        }
    }
}
