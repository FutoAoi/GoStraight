using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class SoundManager : MonoBehaviour
{
    [Header("BGM")]
    [SerializeField] private AudioClip _titleBgm;
    [SerializeField, Range(0f, 1f)] private float _titleBgmVolume = 1f;
    [SerializeField] private AudioClip _gameBgm;
    [SerializeField, Range(0f, 1f)] private float _gameBgmVolume = 1f;
    [SerializeField] private AudioClip _battleBgm;
    [SerializeField, Range(0f, 1f)] private float _battleBgmVolume = 0.75f;
    [SerializeField, Min(0f)] private float _bgmCrossfadeDuration = 1.25f;
    [SerializeField] private AudioClip _gameAmbience;
    [SerializeField, Range(0f, 1f)] private float _gameAmbienceVolume = 0.25f;
    [Header("UI SE")]
    [SerializeField] private AudioClip _uiHover;
    [SerializeField, Range(0f, 1f)] private float _uiHoverVolume = 1f;
    [SerializeField] private AudioClip _uiClick;
    [SerializeField, Range(0f, 1f)] private float _uiClickVolume = 1f;
    [Header("Player and enemy SE")]
    [SerializeField] private AudioClip _swordSwing;
    [SerializeField, Range(0f, 1f)] private float _swordSwingVolume = 0.25f;
    [SerializeField] private AudioClip _playerHit;
    [SerializeField, Range(0f, 1f)] private float _playerHitVolume = 1f;
    [SerializeField] private AudioClip _enemyHit;
    [SerializeField, Range(0f, 1f)] private float _enemyHitVolume = 0.2f;
    [SerializeField] private AudioClip _enemyAttack;
    [SerializeField, Range(0f, 1f)] private float _enemyAttackVolume = 1f;
    [SerializeField] private AudioClip _footstep;
    [SerializeField, Range(0f, 1f)] private float _footstepVolume = 0.15f;
    [SerializeField] private AudioClip _jump;
    [SerializeField, Range(0f, 1f)] private float _jumpVolume = 0.2f;
    [Header("Gimmick SE")]
    [SerializeField] private AudioClip _switchOn;
    [SerializeField, Range(0f, 1f)] private float _switchOnVolume = 0.7f;
    [SerializeField] private AudioClip _pressurePlate;
    [SerializeField, Range(0f, 1f)] private float _pressurePlateVolume = 1f;
    [SerializeField] private AudioClip _boxBreak;
    [SerializeField, Range(0f, 1f)] private float _boxBreakVolume = 1f;
    [SerializeField] private AudioClip _boxPush;
    [SerializeField, Range(0f, 1f)] private float _boxPushVolume = 1f;
    [SerializeField] private AudioClip _doorOpen;
    [SerializeField, Range(0f, 1f)] private float _doorOpenVolume = 0.2f;
    [SerializeField] private AudioClip _platformMove;
    [SerializeField, Range(0f, 1f)] private float _platformMoveVolume = 1f;
    [Header("Stage SE")]
    [SerializeField] private AudioClip _goalReached;
    [SerializeField, Range(0f, 1f)] private float _goalReachedVolume = 1f;
    [SerializeField] private AudioClip _crystalPickup;
    [SerializeField, Range(0f, 1f)] private float _crystalPickupVolume = 0.7f;
    [Header("Defaults (saved settings take priority)")]
    [SerializeField, Range(0f, 1f)] private float _masterVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float _bgmVolume = 0.6f;
    [SerializeField, Range(0f, 1f)] private float _seVolume = 0.8f;
    private sealed class BgmVoice
    {
        public AudioSource Source;
        public float Gain;
        public float FadeFrom;
    }

    private AudioSource _ambience, _se, _worldSe;
    private readonly List<BgmVoice> _bgmVoices = new();
    private readonly HashSet<EnemyMovement> _engagedEnemies = new();
    private const float BattleReleaseDelay = 2f;
    private bool _gameMusicActive;
    private bool _musicPaused;
    private float _battleUntil;
    private AudioClip _targetBgm;
    private float _targetBgmGain;
    private float _bgmFadeElapsed;
    private bool _bgmFading;
    public float MasterVolume => _masterVolume;
    public float BgmVolume => _bgmVolume;
    public float SeVolume => _seVolume;

    private void Awake()
    {
        _ambience = CreateSource(loop: true);
        _se = CreateSource(ignorePause: true);
        _worldSe = CreateSource();
        SceneManager.activeSceneChanged += HandleSceneChanged;
        SetMasterVolume(PlayerPrefs.GetFloat("Audio.Master", _masterVolume));
        SetBgmVolume(PlayerPrefs.GetFloat("Audio.BGM", _bgmVolume));
        SetSeVolume(PlayerPrefs.GetFloat("Audio.SE", _seVolume));
    }

    private AudioSource CreateSource(bool loop = false, bool ignorePause = false)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = loop;
        source.ignoreListenerPause = ignorePause;
        return source;
    }
    public void SetMasterVolume(float value)
    {
        _masterVolume = Mathf.Clamp01(value);
        AudioListener.volume = _masterVolume;
        PlayerPrefs.SetFloat("Audio.Master", _masterVolume);
    }
    public void SetBgmVolume(float value) { _bgmVolume = Mathf.Clamp01(value); ApplyVolumes(); PlayerPrefs.SetFloat("Audio.BGM", _bgmVolume); }
    public void SetSeVolume(float value) { _seVolume = Mathf.Clamp01(value); ApplyVolumes(); PlayerPrefs.SetFloat("Audio.SE", _seVolume); }
    private void ApplyVolumes()
    {
        foreach (var voice in _bgmVoices) ApplyBgmVolume(voice);
        if (_ambience != null) _ambience.volume = _bgmVolume * _gameAmbienceVolume;
        if (_se != null) _se.volume = _seVolume;
        if (_worldSe != null) _worldSe.volume = _seVolume;
    }

    private void ApplyBgmVolume(BgmVoice voice)
    {
        voice.Source.volume = _bgmVolume * voice.Gain;
    }

    public void PlayBgm(AudioClip clip) => PlayBgm(clip, 1f);

    private void PlayBgm(AudioClip clip, float gain)
    {
        if (clip == null) gain = 0f;
        if (_targetBgm == clip && _targetBgmGain == gain) return;
        _targetBgm = clip;
        _targetBgmGain = gain;
        _bgmFadeElapsed = 0f;
        _bgmFading = true;

        BgmVoice incoming = null;
        BgmVoice available = null;
        foreach (var voice in _bgmVoices)
        {
            voice.FadeFrom = voice.Gain;
            if (voice.Source.clip == null) available ??= voice;
            else if (voice.Source.clip == clip) incoming = voice;
        }

        // Reuse a track already fading out so a quick reversal preserves its playback position.
        if (clip != null && incoming == null)
        {
            incoming = available;
            if (incoming == null)
            {
                incoming = new BgmVoice { Source = CreateSource(loop: true) };
                _bgmVoices.Add(incoming);
            }
            incoming.Source.clip = clip;
            incoming.Source.volume = 0f;
            incoming.Source.Play();
            if (_musicPaused) incoming.Source.Pause();
        }

        if (_bgmCrossfadeDuration <= 0f) AdvanceBgmFade(0f);
    }

    private void AdvanceBgmFade(float deltaTime)
    {
        if (!_bgmFading) return;
        _bgmFadeElapsed += deltaTime;
        float progress = _bgmCrossfadeDuration > 0f ? Mathf.Clamp01(_bgmFadeElapsed / _bgmCrossfadeDuration) : 1f;
        float blend = Mathf.SmoothStep(0f, 1f, progress);
        foreach (var voice in _bgmVoices)
        {
            if (voice.Source.clip == null) continue;
            bool outgoing = voice.Source.clip != _targetBgm;
            voice.Gain = Mathf.Lerp(voice.FadeFrom, outgoing ? 0f : _targetBgmGain, blend);
            ApplyBgmVolume(voice);
            if (progress >= 1f && outgoing) ReleaseBgmVoice(voice);
        }
        if (progress >= 1f) _bgmFading = false;
    }

    private void ReleaseBgmVoice(BgmVoice voice)
    {
        voice.Source.Stop();
        voice.Source.clip = null;
        voice.Gain = voice.FadeFrom = 0f;
    }
    public void PlaySe(AudioClip clip, float volume = 1f)
    {
        if (clip != null) _se.PlayOneShot(clip, Mathf.Clamp01(volume));
    }
    public void PlayTitleMusic()
    {
        _gameMusicActive = false;
        if (_musicPaused) ResumeBgm();
        _battleUntil = 0f;
        _ambience.Stop();
        _worldSe.Stop();
        PlayBgm(_titleBgm, _titleBgmVolume);
    }

    public void PlayGameMusic()
    {
        bool enteringGameplay = !_gameMusicActive;
        _gameMusicActive = true;
        if (enteringGameplay && _musicPaused) ResumeBgm();
        if (_musicPaused) return;
        RefreshGameMusic();
        if (_gameAmbience == null || (_ambience.clip == _gameAmbience && _ambience.isPlaying)) return;
        _ambience.clip = _gameAmbience;
        _ambience.Play();
    }

    public void SetEnemyEngaged(EnemyMovement enemy, bool engaged)
    {
        if (engaged) _engagedEnemies.Add(enemy);
        else if (_engagedEnemies.Remove(enemy) && _engagedEnemies.Count == 0 && _gameMusicActive)
            _battleUntil = Time.time + BattleReleaseDelay;
    }

    private void Update()
    {
        if (_musicPaused || AudioListener.pause) return;
        if (_gameMusicActive) RefreshGameMusic();
        AdvanceBgmFade(Time.unscaledDeltaTime);
    }

    private void RefreshGameMusic()
    {
        bool playBattle = _battleBgm != null && (_engagedEnemies.Count > 0 || Time.time < _battleUntil);
        AudioClip target = playBattle ? _battleBgm : _gameBgm;
        float gain = playBattle ? _battleBgmVolume : _gameBgmVolume;
        PlayBgm(target, gain);
    }

    private void HandleSceneChanged(Scene previous, Scene current)
    {
        _battleUntil = 0f;
        _worldSe.Stop();
    }

    public void StopBgm()
    {
        _gameMusicActive = false;
        _musicPaused = false;
        _bgmFading = false;
        _targetBgm = null;
        _targetBgmGain = 0f;
        foreach (var voice in _bgmVoices) ReleaseBgmVoice(voice);
        _ambience.Stop();
    }

    public void PauseBgm()
    {
        _musicPaused = true;
        foreach (var voice in _bgmVoices) voice.Source.Pause();
        _ambience.Pause();
    }

    public void ResumeBgm()
    {
        _musicPaused = false;
        foreach (var voice in _bgmVoices) voice.Source.UnPause();
        _ambience.UnPause();
    }
    public void PlayUiHover() => PlaySe(_uiHover, _uiHoverVolume);
    public void PlayUiClick() => PlaySe(_uiClick, _uiClickVolume);
    private void PlayWorldSe(AudioClip clip, float volume)
    {
        if (clip != null) _worldSe.PlayOneShot(clip, Mathf.Clamp01(volume));
    }
    public void PlaySwordSwing() => PlayWorldSe(_swordSwing, _swordSwingVolume);
    public void PlayPlayerHit() => PlayWorldSe(_playerHit, _playerHitVolume);
    public void PlayEnemyHit() => PlayWorldSe(_enemyHit, _enemyHitVolume);
    public void PlayEnemyAttack() => PlayWorldSe(_enemyAttack, _enemyAttackVolume);
    public void PlayFootstep() => PlayWorldSe(_footstep, _footstepVolume);
    public void PlayJump() => PlayWorldSe(_jump, _jumpVolume);
    public void PlayPressurePlate() => PlayWorldSe(_pressurePlate, _pressurePlateVolume);
    public void PlaySwitchOn() => PlayWorldSe(_switchOn, _switchOnVolume);
    public void PlayBoxBreak() => PlayWorldSe(_boxBreak, _boxBreakVolume);
    public void UpdateBoxDrag(GameObject box, ref AudioSource source, float strength)
    {
        if (strength <= 0f || _boxPush == null)
        {
            if (source != null && source.isPlaying) source.Stop();
            return;
        }
        if (source == null)
        {
            source = box.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
        }
        if (source.clip != _boxPush) source.clip = _boxPush;
        source.volume = _seVolume * _boxPushVolume * Mathf.Lerp(.35f, 1f, strength);
        if (!source.isPlaying) source.Play();
    }
    public void PlayDoorOpen() => PlayWorldSe(_doorOpen, _doorOpenVolume);
    public void PlayPlatformMove() => PlayWorldSe(_platformMove, _platformMoveVolume);
    public void PlayGoalReached() => PlayWorldSe(_goalReached, _goalReachedVolume);
    public void PlayCrystalPickup() => PlayWorldSe(_crystalPickup, _crystalPickupVolume);
    public void SaveSettings() => PlayerPrefs.Save();
    private void OnApplicationPause(bool paused) { if (paused) SaveSettings(); }
    private void OnApplicationQuit() => SaveSettings();
    private void OnDestroy()
    {
        SceneManager.activeSceneChanged -= HandleSceneChanged;
    }
}
