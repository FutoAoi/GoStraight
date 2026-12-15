# GoStraight 開発ガイド

GoStraight は、部屋を攻略して次のステージへ進む Unity の3Dアクションパズルです。タイトルは `Assets/01_Scenes/TitleScene.unity`、本編は `Assets/01_Scenes/IngameScenes.unity`、検証用シーンは `Assets/01_Scenes/DevelopScenes.unity` です。

## ゲームの流れ

```mermaid
flowchart LR
    Title["タイトル画面"] --> Menu["メニュー Presenter"]
    Menu --> Fade["フェードとシーン切替"]
    Fade --> Boot["GameLifetimeScope → GameStartup"]
    Boot --> Stages["StageProgression"]
    Stages --> Room["StageDefinition を生成"]
    Room --> Play["戦闘・箱・スイッチ"]
    Play --> Goal["StageGoal に到達"]
    Goal --> Clear["クリア音・HP全回復・入退室演出"]
    Clear --> Stages
```

`StageDatas` に並んでいるプレハブが進行順を決めます。各ステージの生成時にプレイヤーを開始地点へ配置し、`StageNavigation` が敵の移動に使う NavMesh を用意します。

## 戦闘とギミックのつながり

```mermaid
flowchart TD
    Input["Input System"] --> PC["PlayerCombat"]
    PC --> Anim["Animator の攻撃イベント"]
    Anim --> Hit["AttackHitbox"]
    Hit --> Health["Health"]
    Hit --> Switch["攻撃・時限スイッチ"]
    Hit --> Target["EnemyMovement が攻撃者を追跡"]
    Hit --> FX["命中エフェクト"]
    Health --> HUD["HP表示"]
    Health --> Death["EnemyDeath"]
    Death --> Doors["Doors To Open のドアを開く"]
    Switch --> Signal["GimmickSignal"]
    Plate["床ボタン・レバー"] --> Signal
    Signal --> Action["SlidingDoor / DeployableBridge"]
    Signal --> Look["クリスタルの色・床ボタンの発光"]
    Hit --> Box["BoxResetButton が新しい箱を落とす"]
```

メニューとゲームオーバーの UI は **MVP** 構成です。View がボタン操作を通知し、Presenter が Model とサービスを使って表示、音量、画面遷移を制御します。Unity に依存する実装は `UI/Composition` に置いています。HPや部屋番号などの HUD は、それぞれの表示コンポーネントが更新します。

## 使用技術

| 技術 | プロジェクト内での役割 |
|---|---|
| Unity 6000.6.5f1 / C# | ゲームロジック、シーン、プレハブ、エディター拡張 |
| VContainer 1.19.0 | 起動処理と共通エフェクトプールの登録、依存性注入 |
| Input System 1.20.0 | プレイヤー、カメラ、メニューのキーボード・マウス／ゲームパッド操作 |
| Rigidbody、Collider、Physics | 移動、ジャンプ、攻撃の範囲判定、箱、トリガー |
| Animator、Animation Events | 攻撃コンボ、命中判定の開始・終了、被弾・死亡モーション |
| AI Navigation 2.0.15 | NavMesh の生成、敵の経路探索、扉や箱の障害物、橋の接続 |
| URP 17.6.0 / RenderGraph | 色調、輪郭線、暗所の描画 |
| uGUI / TextMeshPro / DOTween | メニュー、HUD、チュートリアルと表示演出 |
| AudioSource / AudioClip / PlayerPrefs | BGM、環境音、SEの再生と音量設定の保存 |

## 編集するときの入口

| 変更したいもの | 編集場所 |
|---|---|
| 部屋の順番 | ゲームシーンの `StageProgression → Stage Datas` |
| 敵を倒すと開くドア | ステージ内の敵の `Enemy Death → Doors To Open` |
| 箱を再出現させる位置 | `BoxResetButton → Initial Box` または `Landing Point` |
| 音素材と個別音量 | `Assets/03_Prefab/SoundManager.prefab` |
| チュートリアルの内容と表示順 | 各 `TutorialArea` の指示文、操作画像、優先度 |
| チュートリアルを作成・編集 | `Tools → GoStraight` のチュートリアル用メニュー |

## スクリプト一覧

`Assets/02_Scripts` の72本と、メニューテストの1本を記載しています。

### 起動・音・カメラ・描画

| スクリプト | ひとことで |
|---|---|
| `Composition/GameLifetimeScope.cs` | ゲームシーンで使う依存関係を VContainer に登録する。 |
| `Core/GameStartup.cs` | 通常BGMを始め、最初のステージを生成する。 |
| `Audio/SoundManager.cs` | BGMの切替、SEの再生、音量設定をまとめて扱う。 |
| `Camera/CameraOrbit.cs` | プレイヤー追従、カメラ操作、壁回避、画面揺れを担当する。 |
| `Environment/DarknessVolume.cs` | 暗く見せるエリアを定義する。 |
| `Rendering/UnifiedLookFeature.cs` | URPの追加描画パスで画面全体の色調と輪郭を扱う。 |

### ステージ

| スクリプト | ひとことで |
|---|---|
| `Stage/StageDefinition.cs` | 1部屋分の開始位置、ゴール、表示レベルを保持する。 |
| `Stage/StageGoal.cs` | ゴール扉の接近開閉と、通過による次の部屋への遷移を担当する。 |
| `Stage/StageNavigation.cs` | ステージを有効化したときに NavMesh を構築する。 |
| `Stage/StageProgression.cs` | 部屋の生成と破棄、入退室、クリア時のHP回復と通知を統括する。 |
| `Stage/TutorialArea.cs` | プレイヤーが入っている案内エリアを管理し、優先度順に提供する。 |

### 共通戦闘・敵・ターゲット

| スクリプト | ひとことで |
|---|---|
| `Combat/AttackHitbox.cs` | 剣の命中を検出し、同じ振りの重複判定を防ぎながらダメージを届ける。 |
| `Combat/Health.cs` | 最大HPと現在HPを管理し、被弾・回復・死亡を通知する。 |
| `Combat/IDamageable.cs` | 攻撃を受け取れるオブジェクトの共通インターフェース。 |
| `Combat/IKnockbackReceiver.cs` | ノックバックを受け取れるオブジェクトの共通インターフェース。 |
| `Enemy/EnemyMovement.cs` | 徘徊、索敵、被弾後の追跡、攻撃、ノックバックを制御する。 |
| `Enemy/EnemyDeath.cs` | 撃破時にドアを開き、倒れた体を粒子演出で消す。 |
| `Targeting/ITargetable.cs` | ロックオンに必要な対象情報のインターフェース。 |
| `Targeting/Targetable.cs` | ロックオン対象としての有効状態と注視点を提供する。 |

### プレイヤー

| スクリプト | ひとことで |
|---|---|
| `Player/IInteractable.cs` | プレイヤーが調べたり操作したりできる対象のインターフェース。 |
| `Player/LandingPoseCorrection.cs` | 着地時のポーズを補正する。 |
| `Player/PlayerAnimation.cs` | 移動、攻撃、ジャンプ、押し動作の Animator 状態を扱う。 |
| `Player/PlayerCombat.cs` | 攻撃入力、3段コンボ、判定の開始・終了を管理する。 |
| `Player/PlayerDeathSequence.cs` | 死亡時の操作停止、カメラ、ゲームオーバーへの進行を担当する。 |
| `Player/PlayerHealth.cs` | プレイヤーのHPを初期化し、被弾時の反応と死亡演出を起動する。 |
| `Player/PlayerInteractor.cs` | 正面にある操作対象を見つけ、入力を対象に渡す。 |
| `Player/PlayerJamp.cs` | 接地とジャンプの準備、モーションに合わせた離陸を扱う。 |
| `Player/PlayerLockOn.cs` | ロックオン対象を選び、切り替えと解除を行う。 |
| `Player/PlayerMovement.cs` | 水平移動、壁沿い移動、ノックバック、足音の間隔を制御する。 |
| `Player/PlayerPlacement.cs` | ステージ開始地点にプレイヤーを配置する。 |
| `Player/PlayerRotation.cs` | 移動方向やロックオン先に合わせてキャラクターの向きを変える。 |
| `Player/PlayerTransitionController.cs` | 部屋の入退室中に操作を預かり、プレイヤーを自動で歩かせる。 |

### エフェクト

| スクリプト | ひとことで |
|---|---|
| `Effects/ActorHitStop.cs` | 命中時に対象キャラクターのアニメーションや移動を一瞬止める。 |
| `Effects/AttackEffectPresenter.cs` | 命中通知を受けて、当たった場所にパーティクルを再生する。 |
| `Effects/EnemyDamageFlash.cs` | 被弾した敵やプレイヤーのモデルを短時間点滅させる。 |
| `Effects/ParticleEffectPool.cs` | 命中エフェクトのインスタンスを再利用する。 |
| `Effects/SwordSwingVisual.cs` | 攻撃中だけ剣を見せ、前後に粒子の集合と拡散を出す。 |

### ギミック

| スクリプト | ひとことで |
|---|---|
| `Gimmicks/Signals/GimmickSignal.cs` | スイッチのオン・オフ状態と、その変更通知を提供する。 |
| `Gimmicks/Signals/AttackSwitch.cs` | 設定回数の攻撃でオンになる、または状態を切り替える。 |
| `Gimmicks/Signals/TimedAttackSwitch.cs` | 剣で叩くとオンになり、時間切れでオフに戻る。 |
| `Gimmicks/Signals/PressurePlate.cs` | プレイヤーや箱が床ボタンに乗っている間オンにする。 |
| `Gimmicks/Signals/LeverSwitch.cs` | プレイヤー操作で状態を切り替え、レバーを動かす。 |
| `Gimmicks/Actions/GimmickAction.cs` | スイッチの信号を受けて動くギミックの基底クラス。 |
| `Gimmicks/Actions/SlidingDoor.cs` | 信号に応じてドアをスライドさせ、通れる状態を切り替える。 |
| `Gimmicks/Actions/DeployableBridge.cs` | 橋を展開・格納し、通れるときに NavMesh の接続を有効にする。 |
| `Gimmicks/Actions/BreakableDoor.cs` | 壊せる障害物を破壊音と粉じんとともに消す。 |
| `Gimmicks/Boxes/PushableBox.cs` | プレイヤーが押す箱の物理移動と押している音を扱う。 |
| `Gimmicks/Boxes/BoxResetButton.cs` | 攻撃で古い箱を消し、元の位置の上から新しい箱を落とす。 |
| `Gimmicks/Visuals/GimmickModelVisual.cs` | ギミックの表示モデルを取り付け、必要に応じてオン・オフの材質を切り替える。 |
| `Gimmicks/Visuals/PressurePlateIndicator.cs` | 床ボタンの外周の色と太さで押下状態を示す。 |

### UI・MVP

| スクリプト | ひとことで |
|---|---|
| `UI/ButtonTweenFeedback.cs` | ホバー、選択、押下時のボタン演出とホバー音を担当する。 |
| `UI/FadeManager.cs` | シーンと部屋の切り替えに使う画面フェードを管理する。 |
| `UI/GameMenuController.cs` | タイトル・ポーズ・設定の画面を描画し、操作を通知する。 |
| `UI/GameOverView.cs` | ゲームオーバーを表示し、リトライとタイトルへ戻る操作を通知する。 |
| `UI/MenuInputFocus.cs` | キーボードやゲームパッド操作時にメニューの選択先を設定する。 |
| `UI/PlayerHealthView.cs` | プレイヤーのHP変化をHUDに表示する。 |
| `UI/RoomLevelView.cs` | 部屋レベルとクリア表示をアニメーション付きで表示する。 |
| `UI/TargetMarkerView.cs` | 敵の位置に合わせてロックオンマーカーを表示する。 |
| `UI/TutorialPromptView.cs` | 現在の案内と入力機器別の操作画像を表示し、重なれば縦に並べる。 |
| `UI/Composition/TargetMarkerHost.cs` | ロックオンマーカーの View と Presenter を組み立てる。 |
| `UI/Composition/UiPresenterHost.cs` | メニューとゲームオーバーの Model・View・Presenter を組み立てる。 |
| `UI/Composition/UnityUiServices.cs` | Presenter の依頼を Unity のシーン、音声、ポーズ処理に接続する。 |
| `UI/MVP/AudioSettingsModel.cs` | マスター・BGM・SEの音量値と変更通知を保持する。 |
| `UI/MVP/GameOverModel.cs` | ゲームオーバー画面の状態と遷移先を保持する。 |
| `UI/MVP/GameOverPresenter.cs` | ゲームオーバー表示の進行と、再挑戦・タイトルへの遷移を制御する。 |
| `UI/MVP/IUiServices.cs` | Presenter が利用するシーン、音声、セッションの契約を定義する。 |
| `UI/MVP/IUiViews.cs` | メニューとゲームオーバーの View の契約を定義する。 |
| `UI/MVP/MenuModel.cs` | 表示中のメニュー画面と読み込み状態を保持する。 |
| `UI/MVP/MenuPresenter.cs` | メニュー操作を受け、表示、ポーズ、音量、シーン遷移を制御する。 |
| `UI/MVP/TargetMarkerPresenter.cs` | ロックオン状態からマーカーの表示と演出を決める。 |

### 制作ツール・テスト

| スクリプト | ひとことで |
|---|---|
| `Editor/TutorialSetup.cs` | Unityメニューからチュートリアルエリアと表示UIを作成・整形する。 |
| `Editor/UiFontAssets.cs` | 日本語・英数字向けの TextMeshPro フォントを準備する。 |
| `Tests/MenuMvp/Program.cs` | Unityを起動せずにメニュー、ゲームオーバー、音量、マーカーの振る舞いを検証する。 |

## 今回の整理

- ギミックを `Signals`、`Actions`、`Boxes`、`Visuals` に分け、操作対象の検出は `Player` に移しました。スクリプトと `.meta` を一緒に移動したため、Unityのシーンやプレハブが持つ参照GUIDは引き継がれます。
- Unityテンプレートの案内ウィンドウと付属アセット、プロジェクト直下の未参照の RenderGraph 生成ファイル7本を削除しました。RenderGraph の実行時実装は URP のパッケージから提供されます。
- 音声ソースの初期設定を `SoundManager` の1か所にまとめました。
