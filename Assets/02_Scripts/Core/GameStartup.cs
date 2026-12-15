using UnityEngine;
using VContainer.Unity;

public class GameStartup : IStartable
{
    private readonly StageProgression _stageProgression;
    private readonly SoundManager _sound;

    public GameStartup(StageProgression stageProgression, SoundManager sound)
    {
        _stageProgression = stageProgression;
        _sound = sound;
    }

    public void Start()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

        _sound.PlayGameMusic();
        _stageProgression.GenerateNext();
    }
}
