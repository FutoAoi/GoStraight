using UnityEngine;
using VContainer;
using VContainer.Unity;

[DefaultExecutionOrder(-5000)]
public class SceneLifetimeScope : LifetimeScope
{
    [SerializeField] private bool _showOpening;

    protected override void Configure(IContainerBuilder builder)
    {
        builder.Register<UnityUiSession>(Lifetime.Scoped);
        builder.Register<AudioSettingsModel>(Lifetime.Scoped);
        builder.Register<IUiSceneLoader>(resolver => new UnityUiSceneLoader(
            resolver.Resolve<FadeManager>(), resolver.Resolve<OpeningAnnouncement>(), _showOpening), Lifetime.Scoped);

        builder.RegisterBuildCallback(resolver =>
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
                resolver.InjectGameObject(root);
        });
    }
}
