# Boids

Unity 7 の **ECS for All** では、GameObject を Entity としてもクエリやジョブから扱えます。これを使うと、GameObject を維持したまま群れのシミュレーションをどれだけ高速化できるかを調べます。群れの動きを再現する Boids を、Unity 6 では 4 通り、Unity 7 では ECS for All を加えた 5 通りの方法で実装しました。

**Unity 7 の Editor で 1000 体を動かすと、GameObject 版は 152.7 fps、ECS for All 版は 252.4 fps、ECS 版は 300.2 fps でした。** ECS for All 版のフレームレートは GameObject 版の約 1.65 倍で、ECS 版より約 16% 低い結果です。

[計測結果](#計測結果) · [実行方法](#実行方法) · [実装の違い](#実装の違い) · [パラメータ](#パラメータ) · [計測方法](#計測方法) · [過去の計測記録](#過去の計測記録)

## 計測結果

2026-12-26 に、各プロジェクトの Unity Editor で Cube 1000 体を計測しました。Game ビューは 1280×720、VSync はオフです。表は 3 回の平均値です。

### フレームレート

描画や Editor 自体の処理を含みます。括弧内は 1 フレームあたりの時間です。

| 実装 | Unity 6（6000.0.85f2） | Unity 7（7000.0.0b2） |
|---|---:|---:|
| GameObject | 18.0 fps（55.6 ms） | 152.7 fps（6.55 ms） |
| Job | 319.6 fps（3.13 ms） | 305.9 fps（3.27 ms） |
| ECS | 340.2 fps（2.94 ms） | 300.2 fps（3.33 ms） |
| ECS for All | — | **252.4 fps（3.96 ms）** |
| Compute Shader | 382.6 fps（2.61 ms） | 338.6 fps（2.95 ms） |

両バージョンで最もフレームレートが高かったのは Compute Shader 版です。Unity 6 から Unity 7 にかけて、GameObject 版のフレームレートは 18.0 fps から 152.7 fps に上がりました。Job 版では約 4%、ECS 版と Compute Shader 版ではそれぞれ約 12% 下がりました。

### スクリプト処理時間

1 フレーム分の更新処理を直接呼び出して測った時間です。フレームレートとは別に計測しています。

| 実装 | Unity 6 | Unity 7 |
|---|---:|---:|
| GameObject | 51.17 ms | 3.85 ms |
| Job | 0.43 ms | 0.46 ms |
| ECS | 0.40 ms | 0.50 ms |
| ECS for All | — | **0.62 ms** |
| Compute Shader ※ | 0.013 ms | 0.015 ms |

※ Compute Shader 版のスクリプト処理時間は、`Boids.Update`（バッファの設定、`Dispatch`、`AsyncGPUReadback.Request`）の CPU 側の時間だけです。GPU での計算と、読み戻しのコールバック（1000 体分の Transform への書き込み）は入っていないので、ほかの版とは比べられません。

Unity 7 の ECS for All 版は、GameObject 版の約 6 分の 1 の時間で更新を終えました。ECS 版と比べると約 24% 長くかかりました。今回の計測では、各版の性能差の原因までは調べていません。

<details>
<summary>3 回ずつの計測値</summary>

| 版 | フレームレート（fps） | スクリプト処理時間（ms） |
|---|---|---|
| Unity 6 GameObject 版 | 18.1 / 18.0 / 17.9 | 51.569 / 50.980 / 50.972 |
| Unity 6 Job 版 | 319.6 / 321.4 / 317.6 | 0.436 / 0.425 / 0.420 |
| Unity 6 ECS 版 | 347.0 / 334.1 / 339.5 | 0.409 / 0.401 / 0.401 |
| Unity 6 Compute Shader 版 | 381.8 / 384.1 / 382.0 | 0.015 / 0.012 / 0.013 |
| Unity 7 GameObject 版 | 157.9 / 150.2 / 150.1 | 3.883 / 3.781 / 3.893 |
| Unity 7 Job 版 | 314.4 / 304.5 / 298.9 | 0.465 / 0.459 / 0.463 |
| Unity 7 ECS 版 | 315.3 / 292.1 / 293.3 | 0.484 / 0.504 / 0.516 |
| Unity 7 ECS for All 版 | 255.9 / 252.1 / 249.3 | 0.615 / 0.618 / 0.624 |
| Unity 7 Compute Shader 版 | 340.7 / 340.2 / 334.8 | 0.015 / 0.014 / 0.015 |

</details>

## 実行方法

1. Unity Hub で次のいずれかのプロジェクトを開きます。
2. 試したい実装のシーンを Project ウィンドウから開きます。
3. Play ボタンを押すと、1000 体の Cube が群れを作って動きます。

| プロジェクト | Unity バージョン | ECS 関連パッケージ |
|---|---|---|
| `Unity6/` | 6000.0.85f2 | Entities 1.5.0、Entities Graphics 1.5.0 |
| `Unity7/` | 7000.0.0b2 | Entities 7.0.0（`com.unity.feature.ecs` 1.0.0 で導入） |

| 実装 | 開くシーン |
|---|---|
| GameObject | `Assets/GameObject/GameObjectScene.unity` |
| Job | `Assets/Job/JobScene.unity` |
| ECS | `Assets/ECS/ECSScene.unity` |
| ECS for All（Unity 7 のみ） | `Assets/ECSForAll/ECSForAllScene.unity` |
| Compute Shader | `Assets/ComputeShader/ComputeShaderScene.unity` |

## 実装の違い

各 Cube は周囲の個体との距離を調べ、分離・整列・結合と壁からの回避を組み合わせて移動します。全個体の組み合わせを調べるため、個体数を N とすると計算量は O(N²) です。

| 実装 | 更新方法 | 位置の反映先 |
|---|---|---|
| GameObject | 各 Cube の `Update` | `Transform` |
| Job | Job System と Burst で並列処理 | `TransformAccessArray` 経由で `Transform` を更新 |
| ECS | SubScene と Baker で Entity に変換し、ジョブで更新 | `LocalTransform` |
| ECS for All | GameObject にデータコンポーネントを付け、ジョブで更新 | `TransformRef.LocalPosition` |
| Compute Shader | GPU で計算し、結果を非同期で読み戻す | `Transform` |

<details>
<summary>フォルダ構成とアセンブリ</summary>

両プロジェクトとも URP を使用しています。版ごとのフォルダに、スクリプト、Cube のプレハブ、シーン、アセンブリ定義（asmdef）が入っています。各版で同名のクラスを定義できるように、名前空間とアセンブリを分けています。

| 版 | フォルダ（`Assets/` の下） | シーン | 名前空間 / アセンブリ |
|---|---|---|---|
| GameObject 版 | `GameObject/` | `GameObjectScene.unity` | `GameObjectBoids` / `Boids.GameObject` |
| Job 版 | `Job/` | `JobScene.unity` | `JobBoids` / `Boids.Job` |
| ECS 版 | `ECS/` | `ECSScene.unity`（Boids オブジェクトは SubScene の `ECSScene/BoidsSubScene.unity`） | `EcsBoids` / `Boids.ECS` |
| ECS for All 版（Unity 7 だけ） | `ECSForAll/` | `ECSForAllScene.unity` | `EcsForAllBoids` / `Boids.ECSForAll` |
| Compute Shader 版 | `ComputeShader/` | `ComputeShaderScene.unity` | `ComputeShaderBoids` / `Boids.ComputeShader` |

</details>

<details>
<summary>GameObject 版の計算手順</summary>

1000 体の Cube（GameObject）がそれぞれ `Update` を実行します。

- `Boids.cs`：Cube を `count` 体生成し、各 Cube にパラメータを渡します。`[DefaultExecutionOrder(-100)]` を指定しています。毎フレーム、各 Cube の更新前に、全 Cube の位置を配列に書き出し、読み取り用と書き込み用の速度の配列を入れ替えます。
- `Cube.cs`：前フレームの位置と速度を配列から読み、全 Cube との距離を調べて（O(N²)）、次の力を計算します。新しい速度は書き込み用の配列に、新しい位置は自分の Transform に書きます。
  - 分離：近いほど強く押し返す（差 ÷ 距離² の合計）
  - 整列：周りの平均速度と自分の速度の差
  - 結合：周りの平均位置へ向かう
  - 壁からの回避：移動範囲の外に出たら押し戻す

速さは `minSpeed`〜`maxSpeed` の範囲に収めます。

各 Cube は前フレームの値だけを読むため、結果は各 Cube の `Update` の実行順に左右されません。初速度の向きは、シードを 12345 に固定した乱数で決めます。

</details>

<details>
<summary>Job 版の並列処理</summary>

GameObject 版と同じ計算を、Job System と Burst で並列に行います。Entities（ECS）は使っていません。Cube は GameObject のままですが、Cube に MonoBehaviour は付いていません。

- `Boids.cs`：Cube を生成し、全 Cube の Transform を `TransformAccessArray` にまとめます。位置と速度には、それぞれ読み取り用と書き込み用の 2 つの `NativeArray<float3>` を使います。毎フレーム、ジョブをスケジュールして `Complete` を待ち、読み取り用と書き込み用を入れ替えます。
- `Cube.cs`：`IJobParallelForTransform` を実装した `CubeJob`（`[BurstCompile]`）です。1 体分の計算は GameObject 版の `Cube.Update` と同じで、新しい速度と位置をそれぞれの書き込み用配列に保存し、位置は Transform にも反映します。

</details>

<details>
<summary>ECS 版の生成と更新</summary>

同じ計算を、Entities（ECS）のシステムとジョブで行います。Cube は Entity で、Entities Graphics で描画します。

- `Boids.cs`：パラメータを持つ MonoBehaviour と、その Baker です。Baker が、パラメータと Cube のプレハブを `BoidsComponent` にして Entity に付けます。
- `CubeSpawnSystem.cs`：`BoidsComponent` ができたら、Cube を `count` 体生成して格子状に配置し、システム自身を無効にします。実行は 1 回だけです。
- `BoidsSystem.cs`：最初の更新で、全 Cube の位置と速度を `NativeArray<float3>` に用意します。初速度は `Unity.Mathematics.Random` で決めます。毎フレーム、`CubeJob` を `ScheduleParallel` でスケジュールし、読み取り用と書き込み用の配列を入れ替えます。
- `Cube.cs`：`IJobEntity` を実装した `CubeJob`（`[BurstCompile]`）です。1 体分の計算は GameObject 版と同じで、新しい位置を `LocalTransform` に書きます。

Unity 7（Entities 7.0.0）でも、同じコードのまま SubScene と Baker で動きます。

</details>

<details>
<summary>ECS for All 版の生成と更新、TransformRef の制約</summary>

Unity 7 の ECS for All を使い、ECS 版と同じシステムとジョブで計算します。Cube は GameObject のままで、Entity としてもクエリやジョブから扱えます。SubScene と Baker は使っていません。

- `Boids.cs`：`count`、`space`、Cube のプレハブを持つ MonoBehaviour です。`InstantiateAsync` で Cube を `count` 体生成して格子状に置き、各 Cube にデータコンポーネント `CubeComponent` を付けます（`AddComponentData`）。ほかのパラメータは、シーンの Boids オブジェクトに付けたデータコンポーネント `BoidsComponent` に Inspector で設定します。
- `BoidsSystem.cs`：毎フレームの処理は ECS 版と同じです。最初の更新では、全 Cube の位置を `TransformRef.LocalPosition` から読んで `NativeArray<float3>` に用意します。
- `Cube.cs`：ECS 版と同じ `CubeJob`（`IJobEntity`、`[BurstCompile]`）です。新しい位置を `TransformRef.LocalPosition` に書きます。

ECS 版との違い：

- `TransformRef` は `IComponentData` ではないので、`EntityQuery.ToComponentDataArray<T>` では配列にできません。また `SystemAPI.QueryBuilder().WithAll<TransformRef>()` はコンパイルエラー（SGQC001）になるので、クエリは `EntityQueryBuilder` で作っています。値は `SystemAPI.Query<TransformRef>()` か、`IJobEntity` の引数で読み書きします。
- `InstantiateAsync` は、データコンポーネントの付いたプレハブを生成できません。`Cannot instantiate a GameObject hierarchy that has data components asynchronously` というエラーになります。そのため、Cube のプレハブにはデータコンポーネントを付けず、生成後にコードで `CubeComponent` を付けています。
- シーンに保存したデータコンポーネントは、型の名前空間とアセンブリ名で参照されます。名前空間やアセンブリを変えたときは、シーンの参照も合わせる必要があります。
- `OnUpdate` の中で `EntityQueryBuilder` からクエリを作っているため、Play 中に `'EcsForAllBoids.BoidsSystem' creates a query during OnUpdate` という警告が出ます。

</details>

<details>
<summary>Compute Shader 版のバッファと読み戻し</summary>

同じ計算を、Compute Shader で GPU に行わせます。Cube は GameObject のままで、Cube に付いている `Cube` は中身のない MonoBehaviour です。

- `Boids.cs`：Cube を生成し、位置と速度を `GraphicsBuffer` に入れます。バッファは読み取り用と書き込み用の 2 つで、毎フレーム、`deltaTime` を設定してカーネルを `Dispatch` し、読み取り用と書き込み用を入れ替えます。結果は `AsyncGPUReadback` で読み戻し、コールバックで全 Cube の Transform に位置を書きます。
- `BoidsShader.compute`：1 スレッドが 1 体分を計算します（1 グループあたり 64 スレッド）。全 Cube の位置と速度を 64 体ずつ `groupshared` のメモリに読み込みながら、GameObject 版と同じ力を計算します。

</details>

## パラメータ

すべての版で、Boids オブジェクトに次の値を設定しています。

| 項目 | 値 | 内容 |
|---|---|---|
| count | 1000 | 個体数 |
| space | 2 | 初期配置の間隔 |
| separationDistance / Coefficient | 3 / 15 | 分離の範囲と強さ |
| alignmentDistance / Coefficient | 10 / 3 | 整列の範囲と強さ |
| cohesionDistance / Coefficient | 8 / 0.3 | 結合の範囲と強さ |
| wallAvoidanceCoefficient | 150 | 壁から押し戻す強さ |
| spaceScale | 50 | 移動範囲（中心から ±50） |
| minSpeed / maxSpeed | 10 / 20 | 速さの下限と上限 |

ECS 版では、SubScene の Boids オブジェクトにパラメータを設定します。ECS for All 版では、`count` と `space` は Boids コンポーネントに、ほかの項目は同じオブジェクトのデータコンポーネント `BoidsComponent` にあります（`SeparationDistance` などの名前）。

カメラは (0, 0, -160) から原点を向いていて、移動範囲全体が画面に入ります。

## 計測方法

- フレームレートは、Cube が 1000 体そろった後、10 秒待って、20 秒ずつ 3 回計測した平均です。
- スクリプト処理時間は、以下の処理を直接呼び出して `Stopwatch` で測り、30 フレーム分を 3 回繰り返した平均です。
  - GameObject 版：`Boids.Update` と 1000 体分の `Cube.Update`
  - Job 版：`Boids.Update`（ジョブのスケジュールから `Complete` まで）
  - ECS 版と ECS for All 版：既定の World の `BoidsSystem` の `SystemHandle.Update` と、続けて呼ぶ `EntityManager.CompleteAllTrackedJobs()`。計測の直前にも `CompleteAllTrackedJobs()` を呼ぶ
  - Compute Shader 版：`Boids.Update`

### 計測環境

- Editor の Play モードで計測。Player ビルドではないため、Editor 自体の処理も含む。Editor のコード最適化はいずれも Release
- CPU：Intel Core Ultra 7 255H、GPU：NVIDIA GeForce RTX 4050 Laptop GPU
- VSync オフ、フレームレートの上限なし、解像度 1280×720
- ジョブのワーカースレッド数（`JobsUtility.JobWorkerCount`）：15
- `Unity7/` では、Play モードに入るときのドメインのリロードがオフになっています（`Unity6/` はオン）。プロジェクトを統合する前の `Unity7ECS/` の設定をそのまま使っています。

<details>
<summary>Burst と Jobs の設定、計測順、Editor の一時設定</summary>

- 1 つのプロジェクトの中で版ごとに Burst と Jobs の設定を変えないよう、すべての版を次の設定で測りました。
  - Burst：Enable Compilation オン、Safety Checks オフ、Synchronous Compilation オン
  - Jobs Debugger：オフ
  - Leak Detection：Enabled
- 計測後は、Burst と Jobs を元の設定に戻しています。
- プロジェクトを統合する前の GameObject 版は、Burst のないプロジェクトで既定の設定で測っていたので、条件が少し違います。
- ジョブが Burst で動いていることを確かめるため、`[BurstDiscard]` を付けたメソッドが呼ばれたかどうかを返す計測用のジョブを、計測のたびに実行しました。すべて Burst で動いていました。Editor.log に `blocked by a Windows code integrity policy` は出ていませんでした。
- Editor は 1 つずつ開き、Unity 6（GameObject 版 → Job 版 → ECS 版 → Compute Shader 版）、Unity 7（GameObject 版 → Job 版 → ECS 版 → ECS for All 版 → Compute Shader 版）の順に計測しました。
- Editor をバックグラウンドで動かすため、計測中は Pipeline パッケージの自動ティック（間隔 0 ms）と Run In Background をオンにし、計測後に戻しました。
- Unity 7 では Game ビューの解像度一覧に 1280×720 がないため、計測中だけ追加し、計測後に削除しました。
- 計測用の一時スクリプトは、計測後に削除しました。

</details>

<details>
<summary>GameObject・Job・Compute Shader 版で Entities の更新を止める仕組み（Assets/Bootstrap/）</summary>

プロジェクトに Entities を導入すると、どのシーンでも既定の World が作られ、Entities のシステムが毎フレーム動きます。この処理がほかの版の計測に影響しないように、`BoidsBootstrap`（`ICustomBootstrap`）で World の作り方を変えています。

- ECS 版と ECS for All 版のシーン（パスが `Assets/ECS` で始まるシーン）では、既定の World をそのまま作ります。
- ほかの版のシーンでは、`BoidsBootstrap` でシステムを追加せずに既定の World を作ります。この World は PlayerLoop に入りません。
  - Play 中に確かめると、Unity 6 ではシステム 0 個、Unity 7 ではシステム 5 個の World が 1 つだけあり、どちらも PlayerLoop に Entities の更新は入っていませんでした。ECS 版のシーンでは 3 つ入ります。Unity 7 の 5 個のシステムが何かは調べていません。

</details>

## 過去の計測記録

2026-12-26 に、実装ごとに分かれていた 6 つのプロジェクトを Unity 6 用と Unity 7 用の 2 つに統合しました。[統合前の計測記録](docs/benchmarks.md)には、当時のコードへのリンク、計測条件、グラフ、個別の計測値を掲載しています。

- [GameObject 版で Unity 6・6.7・7 を比較](docs/benchmarks.md#gameobject)
- [Job 版と Burst の効果](docs/benchmarks.md#job)
- [Unity 6 の ECS 版と Job 版を比較](docs/benchmarks.md#ecs)
- [Unity 7 の ECS for All 版と Unity 6 の ECS 版を比較](docs/benchmarks.md#ecs-for-all)
- [1000〜100000 体での性能の変化](docs/benchmarks.md#scale)
- [Android 実機での計測（Pixel 7a）](docs/benchmarks.md#android)

<details>
<summary>プロジェクト統合前後の計測値の比較</summary>

- Unity 6 の GameObject 版（18.0 fps、49.7 ms → 18.0 fps、51.2 ms）と Job 版（310.7 fps、0.43 ms → 319.6 fps、0.43 ms）は、ほぼ同じでした。
- Unity 6 の ECS 版は、フレームレートが 278.0 fps から 340.2 fps に、Unity 7 の ECS for All 版は 225.6 fps から 252.4 fps に上がりました。スクリプト処理時間は、ECS 版で 0.52 ms から 0.40 ms に、ECS for All 版で 0.60 ms から 0.62 ms に変わりました。原因は調べていません。計測日が異なり、どの版もプロジェクトの構成が変わっています。
- Unity 7 の GameObject 版は、統合前は 7000.0.0a12 で 156.7 fps、3.9 ms でした。今回は 7000.0.0b2 で 152.7 fps、3.85 ms です。

</details>

## 参考文献

Boids の実装にあたって参考にした資料です。

- 武者拓也 著『[Unreal Engine 5で学ぶビジュアルエフェクト実装 基本機能からNiagara、シミュレーションまで](https://www.shoeisha.co.jp/book/detail/9784798182193)』翔泳社, 2023（ISBN 978-4-7981-8219-3）
- ぷらずも「[【Unity】Boidsアルゴリズムを用いて魚の群集シミュレーションを実装する](https://elekibear.com/post/20240528_01_unity_boids)」都会のエレキベア, 2024-05-28
- Mat Buckland 著, 松田晃一 訳『[実例で学ぶゲームAIプログラミング](https://www.oreilly.co.jp/books/9784873113395/)』オライリー・ジャパン, 2007（ISBN 978-4-87311-339-5）
