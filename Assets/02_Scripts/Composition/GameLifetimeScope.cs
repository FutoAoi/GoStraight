using UnityEngine;
using VContainer;
using VContainer.Unity;

public class GameLifetimeScope : SceneLifetimeScope
{
    [SerializeField] private StageProgression _stageProgression;
    protected override void Configure(IContainerBuilder builder)
    {
        base.Configure(builder);
        // ステージ・プレイヤーの外に、ゲームシーン共通のプールを1つ生成する。
        builder.RegisterComponentOnNewGameObject<ParticleEffectPool>(
            Lifetime.Scoped, "ParticleEffectPool").UnderTransform(transform);

        if (_stageProgression != null)
        {
            builder.RegisterInstance(_stageProgression);
            builder.RegisterEntryPoint<GameStartup>();
        }

    }
}
