using UnityEngine;
using VContainer;

[DisallowMultipleComponent]
public sealed class UiPresenterHost : MonoBehaviour
{
    private MenuPresenter _menu;
    private GameOverPresenter _gameOver;
    private bool _started;
    private AudioSettingsModel _settings;
    private IUiSceneLoader _scenes;
    private IUiAudioService _audio;
    private UnityUiSession _session;
    private OpeningAnnouncement _announcement;
    private GameMenuController _menuView;

    [Inject]
    private void Construct(AudioSettingsModel settings, IUiSceneLoader scenes,
        IUiAudioService audio, UnityUiSession session, OpeningAnnouncement announcement)
    {
        _settings = settings;
        _scenes = scenes;
        _audio = audio;
        _session = session;
        _announcement = announcement;
    }

    private void Awake()
    {
        // Game-over Show can be requested before Start by other components.
        CreateGameOverPresenter();
    }
    private void Start()
    {
        _started = true;
        CreateMenuPresenter();
    }
    private void OnEnable()
    {
        if (!_started) return;
        CreateMenuPresenter();
        CreateGameOverPresenter();
    }
    private void CreateMenuPresenter()
    {
        if (_menu != null || !TryGetComponent<GameMenuController>(out var view)) return;
        view.InitializeView();
        _menuView = view;
        _menuView.CrystalResetRequested += ResetCrystal;
        _menu = new MenuPresenter(view, new MenuModel(view.IsTitleScene, view.GameScene, view.TitleScene),
            _settings, _scenes, _audio, _session);
        _menu.Initialize();
    }

    private void ResetCrystal()
    {
        if (_scenes.IsBusy) return;
        _announcement.ResetCrystal();
        _audio.PlayClick();
    }
    private void CreateGameOverPresenter()
    {
        if (_gameOver != null || !TryGetComponent<GameOverView>(out var view)) return;
        view.InitializeView();
        _gameOver = new GameOverPresenter(view, new GameOverModel(view.RetryScene, view.TitleScene),
            _scenes, _audio, _session);
        _gameOver.Initialize();
    }
    private void OnDisable()
    {
        if (_menuView != null) _menuView.CrystalResetRequested -= ResetCrystal;
        _menuView = null;
        _menu?.Dispose(); _menu = null;
        _gameOver?.Dispose(); _gameOver = null;
    }
}
