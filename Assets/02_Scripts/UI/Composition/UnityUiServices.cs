using UnityEngine;
using UnityEngine.InputSystem;

// Unity-dependent adapters. Models and presenters never call Unity APIs directly.
public sealed class UnityUiSceneLoader : IUiSceneLoader
{
    private readonly FadeManager _fade;
    private readonly OpeningAnnouncement _announcement;
    private readonly bool _showOpening;

    public UnityUiSceneLoader(FadeManager fade, OpeningAnnouncement announcement, bool showOpening)
    {
        _fade = fade;
        _announcement = announcement;
        _showOpening = showOpening;
    }

    public bool IsBusy => _fade.IsTransitioning;
    public bool CanLoad(string scene)
    {
        if (Application.CanStreamedLevelBeLoaded(scene)) return true;
        Debug.LogError("Add scene to Build Profile: " + scene);
        return false;
    }
    public bool TryLoad(string scene) => _fade.LoadScene(scene,
        beforeLoad: _showOpening ? _announcement.Play : null);
}

public sealed class UnityUiAudioService : IUiAudioService
{
    private readonly SoundManager _sound;

    public UnityUiAudioService(SoundManager sound) => _sound = sound;

    public float MasterVolume => _sound.MasterVolume;
    public float BgmVolume => _sound.BgmVolume;
    public float SeVolume => _sound.SeVolume;
    public void SetVolumes(float master, float bgm, float se)
    {
        _sound.SetMasterVolume(master);
        _sound.SetBgmVolume(bgm);
        _sound.SetSeVolume(se);
    }
    public void PlayClick() => _sound.PlayUiClick();
    public void PlayTitleMusic() => _sound.PlayTitleMusic();
    public void PlayGameMusic() => _sound.PlayGameMusic();
    public void SaveSettings() => _sound.SaveSettings();
}

public sealed class UnityUiSession : IUiSession
{
    public bool IsPaused { get; private set; }
    public bool IsGameOver { get; private set; }
    private PlayerInput _playerInput;
    private bool _inputWasEnabled, _audioWasPaused, _cursorWasVisible;
    private float _timeScale;
    private CursorLockMode _cursorLock;

    public bool Pause()
    {
        if (IsPaused || IsGameOver) return false;
        _timeScale = Time.timeScale;
        _audioWasPaused = AudioListener.pause;
        _cursorLock = Cursor.lockState;
        _cursorWasVisible = Cursor.visible;
        _playerInput = Object.FindAnyObjectByType<PlayerInput>();
        _inputWasEnabled = _playerInput != null && _playerInput.enabled;
        if (_playerInput != null) _playerInput.enabled = false;
        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        return true;
    }
    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        Time.timeScale = _timeScale;
        AudioListener.pause = _audioWasPaused;
        if (_playerInput != null) _playerInput.enabled = _inputWasEnabled;
        Cursor.lockState = _cursorLock;
        Cursor.visible = _cursorWasVisible;
    }
    public void EnterTitle()
    {
        Resume();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
    public void PrepareGameOverSceneLoad()
    {
        Resume();
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    public void BeginGameOver()
    {
        Resume();
        IsGameOver = true;
    }

    public void EndGameOver()
    {
        if (!IsGameOver) return;
        IsGameOver = false;
        PrepareGameOverSceneLoad();
    }
    public void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        Debug.Log("Quit requested (standalone builds will close).");
#endif
    }
}
