using UnityEngine;
using VContainer;
using VContainer.Unity;

public sealed class AppLifetimeScope : LifetimeScope
{
    [SerializeField] private SoundManager _soundManagerPrefab;

    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterComponentInNewPrefab(_soundManagerPrefab, Lifetime.Singleton).UnderTransform(transform);
        builder.RegisterComponentOnNewGameObject<FadeManager>(Lifetime.Singleton, "FadeManager").UnderTransform(transform);
        builder.Register<OpeningAnnouncement>(Lifetime.Singleton);
        builder.Register<UnityUiAudioService>(Lifetime.Singleton).As<IUiAudioService>();
    }
}
