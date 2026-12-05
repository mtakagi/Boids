# Boids

Unity 7 の ECS for All でどれだけパフォーマンスが向上するかを測るためのテストプロジェクトです。
比較の基準として、GameObject ベースの単純な Boids を Unity 6 と Unity 7 で同じ構成にしています。

## 構成

| フォルダ | Unity バージョン | 実装 |
|---|---|---|
| `Unity6/` | 6000.0.85f2 | GameObject 版 |
| `Unity7/` | 7000.0.0a12 | GameObject 版 |
| `Unity6Job/` | 6000.0.85f2 | Job + Burst 版（Entities は使わない） |
| `Unity6ECS/` | 6000.0.85f2 | ECS 版（Entities 1.5.0、Entities Graphics 1.5.0） |

どれも URP プロジェクトで、シーンは `Assets/Scenes/BoidsScene.unity` です。ECS 版では、Boids オブジェクトは SubScene（`Assets/Scenes/BoidsScene/BoidsSubScene.unity`）に入っています。シーンのパラメータは 4 つとも同じです。

## 実装

1000 個の Cube（GameObject）がそれぞれ `Update` を持つ、典型的な GameObject の作りです。

- `Assets/Scripts/Boids.cs`：Cube を `count` 個生成し、各 Cube にパラメータを渡します。毎フレーム最初に（`[DefaultExecutionOrder(-100)]`）、全 Cube の位置を配列に書き出し、速度の配列（読む用と書く用）を入れ替えます。
- `Assets/Scripts/Cube.cs`：前フレームの位置と速度を配列から読み、全 Cube との距離を調べて（O(N²)）、次の力を計算します。新しい速度は書く用の配列に、新しい位置は自分の Transform に書きます。
  - 分離：近いほど強く押し返す（差 ÷ 距離² の合計）
  - 整列：周りの平均速度と自分の速度の差
  - 結合：周りの平均位置へ向かう
  - 壁からの回避：移動範囲の外に出たら押し戻す
  - 速さは `minSpeed`〜`maxSpeed` の範囲に収める

全員が前フレームの値だけを読むので、結果は `Update` の実行順に左右されません。初速度は固定したシード（12345）で決めるランダムな向きです。

### Job 版（`Unity6Job/`）

GameObject 版と同じ計算を、Job System と Burst で並列に行います。Entities（ECS）は使っていません。Cube は GameObject のままですが、Cube に MonoBehaviour は付いていません。

- `Assets/Scripts/Boids.cs`：Cube を生成し、全 Cube の Transform を `TransformAccessArray` にまとめます。位置と速度は `NativeArray<float3>` で、読む用と書く用を 2 つずつ持ちます。毎フレーム、ジョブをスケジュールして `Complete` を待ち、読む用と書く用を入れ替えます。
- `Assets/Scripts/Cube.cs`：`IJobParallelForTransform` を実装した `CubeJob`（`[BurstCompile]`）です。1 体分の計算は GameObject 版の `Cube.Update` と同じで、新しい速度と位置を書く用の配列に、新しい位置を Transform に書きます。

### ECS 版（`Unity6ECS/`）

同じ計算を、Entities（ECS）のシステムとジョブで行います。Cube は Entity で、Entities Graphics で描画します。

- `Assets/Scripts/Boids.cs`：パラメータを持つ MonoBehaviour と、その Baker です。Baker が、パラメータと Cube のプレハブを `BoidsComponent` にして Entity に付けます。
- `Assets/Scripts/CubeSpawnSystem.cs`：`BoidsComponent` ができたら、Cube を `count` 個生成して格子状に置き、自分を止めます（1 回だけ動く）。
- `Assets/Scripts/BoidsSystem.cs`：最初の更新で、全 Cube の位置と速度を `NativeArray<float3>` に用意します（初速度は `Unity.Mathematics.Random` で決めます）。毎フレーム、`CubeJob` を `ScheduleParallel` でスケジュールし、読む用と書く用の配列を入れ替えます。
- `Assets/Scripts/Cube.cs`：`IJobEntity` を実装した `CubeJob`（`[BurstCompile]`）です。1 体分の計算は GameObject 版と同じで、新しい位置を `LocalTransform` に書きます。

## パラメータ（`BoidsScene` の Boids オブジェクト）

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

カメラは (0, 0, -160) から原点を向いていて、移動範囲全体が画面に入ります。

## 計測結果（GameObject 版）

どちらのプロジェクトも、まだ同じ GameObject 版の Boids です。
ECS 版と比べるときの基準値として残しています。

| 項目 | Unity 6（6000.0.85f2） | Unity 6.7（6000.7.0b9）※ | Unity 7（7000.0.0a12） |
|---|---|---|---|
| スクリプトの実行環境 | Mono 6.13 | Mono 6.13 | .NET 10（CoreCLR） |
| フレームレート | 18.0 fps（55.4 ms/フレーム） | 26.3 fps（38.0 ms/フレーム） | 156.7 fps（6.4 ms/フレーム） |
| 1 フレーム分のスクリプト処理時間（平均） | 49.7 ms | 33.0 ms | 3.9 ms |
| それ以外の処理時間（差し引きの概算） | 約 5.7 ms | 約 5.0 ms | 約 2.5 ms |

※ Unity 6.7 のプロジェクトはリポジトリにありません。`Unity6/` をコピーして 6.7 に変換したもので計測しました（Boids のコードとシーンは同じ）。

- Unity 6 → 6.7 でフレームレートは約 1.5 倍、Unity 6.7 → 7 で約 6 倍になりました。スクリプト処理時間だけで比べると、Unity 7 は 6.7 の約 8.4 倍速いです。
- **フレームレート**：Play 開始から 10 秒後に、20 秒ずつ 3 回計測した平均です。
- **スクリプト処理時間**：`Boids.Update` と 1000 体分の `Cube.Update` を直接呼んで Stopwatch で測りました。30 フレーム分を 3 回繰り返した平均です。近くにいる個体の数で計算量が少し変わるので、群れの状態によって値は多少変わります。
- Unity 6 では、フレーム時間の約 9 割がスクリプト処理です。

### Unity 6・6.7・7 の差の原因

差の内訳を調べるため、Play 中に次の計測もしました（1 フレーム分、100 万ペアの処理）。

| 計測項目 | Unity 6 | Unity 6.7 | Unity 7 |
|---|---|---|---|
| ① 実際のコード（Boids と Cube の Update。最適化ありでビルド） | 50.7 ms | 32.4 ms | 3.5 ms |
| ② ①の近傍ループを簡略化したもの（`UnityEngine.Vector3`。最適化なし） | 29.8 ms | 23.2 ms | 23.2 ms |
| ③ ②と同じ計算を float の配列だけで行う（最適化なし） | 17.0 ms | 18.3 ms | 7.3 ms |
| ④ `transform.position` の読み出し 100 万回 | 22.8 ms | 23.0 ms | 21.3 ms |

②〜④は Editor から実行した計測用スクリプトで、JIT の最適化が無効の状態でビルドされています。①はプロジェクトのコードで、最適化が有効です。

計測からわかったこと：

- **差の大部分は、CoreCLR が最適化済みのコードを速く実行できることによるもの**：Unity 7 では、①（実際の処理は②より多い）が②の約 7 分の 1 の時間で終わります。Unity 6 と 6.7（Mono）では①の方が遅く、最適化による速度向上は見られません。
- **Unity 6 → 6.7 の改善は、`UnityEngine.Vector3` の実装の変更によるもの**：ランタイムは同じ Mono ですが、6.7 では②が速くなっています。`Vector3` の演算子の IL のサイズは Unity 6 が 50 バイト、6.7 と 7 が 70 バイトで、6.7 と 7 で共通の実装です。最適化なしの②では 6.7 と 7 が同じ速さなので、6.7 → 7 の差はエンジンではなくランタイムの差です。
- **エンジン API の呼び出しコストは変わっていない**：`transform.position` の読み出しは、3 つとも 100 万回で約 21〜23 ms です。元の実装は内側のループでこれを多数呼んでいたので、Unity 6 と Unity 7 の差が約 1.5 倍しかありませんでした（[#1](https://github.com/mtakagi/Boids/issues/1)）。
- **まだ確かめていないこと**：
  - `UnityEngine.Vector3` の実装の変更が、CoreCLR の最適化ありの状態でどれだけ効いているかは、分けて測っていません。
  - ECS for All がこの結果にどう関わっているかは、わかっていません。少なくとも、`transform.position` の読み出しは速くなっていません。
  - Windows の Player ビルドでの差は測っていません（Android は下の「計測結果（Android）」を参照）。

### 計測条件

- 2026-11-28 に計測
- Editor の Play モードで計測（Player ビルドではないため、Editor 自体の処理も含む）。Editor のコード最適化はいずれも Release
- CPU：Intel Core Ultra 7 255H、GPU：NVIDIA GeForce RTX 4050 Laptop GPU
- VSync オフ、フレームレートの上限なし、解像度 1280×720
- 複数の Editor が互いに影響しないよう、1 つずつ開いて計測
- Unity 6.7 は 2026-11-29 に、同じ手順で計測。変換したコピーには個人設定（`UserSettings`）を含めていないため、Game ビューの大きさがほかと違う可能性があります

元の実装（[e37552a](https://github.com/mtakagi/Boids/tree/e37552a)）での計測結果は、Unity 6 が 12.6 fps、Unity 7 が 18.5 fps でした。その後、[#1](https://github.com/mtakagi/Boids/issues/1)・[#3](https://github.com/mtakagi/Boids/issues/3)・[#4](https://github.com/mtakagi/Boids/issues/4)・[#5](https://github.com/mtakagi/Boids/issues/5) で実装とパラメータを変えているので、動きも含めて今の結果とは直接比べられません。

### スクリーンショット（Play 開始から約 25 秒後）

| Unity 6 | Unity 7 |
|---|---|
| ![Unity 6 の Boids](docs/images/unity6.png) | ![Unity 7 の Boids](docs/images/unity7.png) |

## 計測結果（Job 版）

Unity 6 の Job 版（`Unity6Job/`）の結果です。同じ Unity 6 の GameObject 版と並べています。

| 項目 | GameObject 版（Unity 6） | Job 版（Unity 6） |
|---|---|---|
| 処理の方法 | Mono、メインスレッドだけ | Job（`IJobParallelForTransform`）+ Burst、ワーカースレッド 15 本 |
| フレームレート | 18.0 fps（55.4 ms/フレーム） | 310.7 fps（3.22 ms/フレーム） |
| 1 フレーム分のスクリプト処理時間（平均） | 49.7 ms | 0.43 ms |

- Job 版は、GameObject 版に比べてフレームレートが約 17 倍、スクリプト処理時間が約 115 倍速くなりました。Unity 7 の GameObject 版（156.7 fps、3.9 ms）と比べても、フレームレートで約 2 倍、スクリプト処理時間で約 9 倍速いです。
- 3 回の計測値は、フレームレートが 298.3 / 315.6 / 318.1 fps、スクリプト処理時間が 0.451 / 0.433 / 0.415 ms です。
- Job 版では、フレーム時間（3.2 ms）のうちスクリプト処理は 1 割強です。残りはレンダリングなど、スクリプト以外の処理です。
- **Burst の効果**：Play 中に `Boids.Update` を同じフレームで 30 回続けて呼ぶと、Burst ありでは 1 回あたり約 0.4〜1.0 ms、Burst なし（Enable Compilation をオフ）では約 6.3〜6.9 ms でした。並列化だけでなく、Burst によって約 15 倍速くなっています。
- 並列化と Burst のどちらがどれだけ効いているかは、ワーカースレッドの数を変えて測っていないので、分けられていません。

### 計測方法と計測条件（Job 版）

- 2026-12-03 に計測。PC と Editor の条件は、GameObject 版の「計測条件」と同じです（Game ビューは 1280×720）。
- **フレームレート**：GameObject 版と同じく、Play 開始から 10 秒以上たってから、20 秒ずつ 3 回計測した平均です。
- **スクリプト処理時間**：Job 版には `Cube.Update` がないので、`Boids.Update` を直接呼んで Stopwatch で測りました。ジョブのスケジュールから `Complete` までの時間で、1000 体分の計算がすべて含まれます。30 フレーム分を 3 回繰り返した平均です。
- **Burst と Jobs の設定**：Player ビルドに近い状態にするため、次の設定で測りました。計測後は元の設定に戻しています。
  - Burst：Enable Compilation オン、Safety Checks オフ、Synchronous Compilation オン
  - Jobs Debugger：オフ
  - Leak Detection：Enabled（毎フレームの確保はしていないので、影響は小さいと考えています（推測））
- ジョブのワーカースレッド数（`JobsUtility.JobWorkerCount`）：15
- Burst（1.8.30）と Mathematics（1.3.2）は、ほかのパッケージの間接依存として入っていただけでした。バージョンが勝手に変わらないように、`Packages/manifest.json` に直接書いています。
- Windows のスマート アプリ コントロールがオンだと、Burst が作る DLL の読み込みが止められ、ジョブは Burst なしで動きます（Editor.log に `blocked by a Windows code integrity policy` と出ます）。今回は、スマート アプリ コントロールをオフにして PC を再起動してから計測しました。

## 計測結果（ECS 版）

Unity 6 の ECS 版（`Unity6ECS/`、Entities 1.5.0 と Entities Graphics 1.5.0）の結果です。Job 版と並べています。

| 項目 | Job 版（Unity 6） | ECS 版（Unity 6） |
|---|---|---|
| 処理の方法 | `IJobParallelForTransform` + Burst | `ISystem` と `IJobEntity`（`ScheduleParallel`）+ Burst |
| Cube | GameObject | Entity（Entities Graphics で描画） |
| フレームレート | 310.7 fps（3.22 ms/フレーム） | 278.0 fps（3.60 ms/フレーム） |
| 1 フレーム分のスクリプト処理時間（平均） | 0.43 ms | 0.52 ms |

- ECS 版は、Job 版よりフレームレートが約 1 割低く、スクリプト処理時間が約 2 割長くなりました。どちらも原因は調べていません。
  - フレームレートの差には、描画の方法（GameObject と Entities Graphics）の違いや、Entities のほかのシステム（Transform の計算など）が含まれます（推測）。
  - Job 版の計測は 2026-12-03、ECS 版は 2026-12-05 で、日が違います。
- 3 回の計測値は、フレームレートが 272.7 / 281.4 / 279.8 fps、スクリプト処理時間が 0.528 / 0.516 / 0.507 ms です。
- **Burst の効果**：Play 中に `BoidsSystem` を同じフレームで 30 回続けて更新すると、Burst ありでは 1 回あたり約 0.45〜0.91 ms、Burst なし（Enable Compilation をオフ）では約 10.7〜18.6 ms でした。
- 初速度は `Unity.Mathematics.Random` で決めているので、GameObject 版や Job 版とは初期状態が違います。計算式とパラメータは同じです。

### 計測方法と計測条件（ECS 版）

- 2026-12-05 に計測。PC、Editor、Burst と Jobs の設定は、Job 版と同じです（Game ビューは 1280×720、ワーカースレッド 15 本）。
- **フレームレート**：Job 版と同じく、Play 開始から 10 秒以上たってから、20 秒ずつ 3 回計測した平均です。
- **スクリプト処理時間**：既定の World の `BoidsSystem` を直接更新し（`SystemHandle.Update`）、続けて `EntityManager.CompleteAllTrackedJobs()` でジョブの完了を待つまでの時間を、Stopwatch で測りました。Job 版の「スケジュールから `Complete` まで」に当たります。計測の直前にも `CompleteAllTrackedJobs()` を呼び、ほかのジョブの待ち時間が入らないようにしています。30 フレーム分を 3 回繰り返した平均です。
- Entities Journaling はオフでした。

## 計測結果（Android、GameObject 版）

同じ GameObject 版を Android 向けにビルドし、実機で計測しました。

| 項目 | Unity 6（6000.0.85f2） | Unity 7（7000.0.0a12） |
|---|---|---|
| スクリプトの実行環境 | IL2CPP | IL2CPP |
| フレームレート | 60.0 fps（16.7 ms/フレーム） | 60.0 fps（16.7 ms/フレーム） |
| 1 フレーム分のスクリプト処理時間（平均） | 5.5 ms | 5.5 ms |
| メインスレッドの処理時間（VSync 待ちを除く） | 8.5 ms | 9.1 ms |
| レンダースレッドの処理時間 | 3.1 ms | 3.0 ms |
| GPU の処理時間 | 9.7 ms | 9.7 ms |

- **どちらも画面のリフレッシュレート（60 Hz）で頭打ち**になったので、フレームレートでは差がつきません。CPU も GPU も 1 フレーム 16.7 ms に対して余裕があります。
- **スクリプト処理時間は同じ**です（Unity 6 は 4 回の計測で 5.37〜5.60 ms、Unity 7 は 5.45〜5.72 ms）。Unity 7 の Android には IL2CPP しかなく、CoreCLR は使われないので、Editor で見えた CoreCLR による差は Android では出ません。
- メインスレッドの処理時間は Unity 7 の方が約 0.6 ms 長いです。スクリプト処理時間は同じなので、差はエンジン側の処理と考えられますが、内訳は調べていません（推測）。
- Unity 6 の Mono は、Android では ARMv7（32 ビット）向けにしかビルドできません。Pixel 7a は 64 ビットのアプリしか動かせないので、Mono 版は計測していません。

### 10000 体の場合

1000 体ではフレームレートの上限に当たって差が出なかったので、`count` を 10000 にしてビルドし、同じ方法で計測しました。

| 項目 | Unity 6（6000.0.85f2） | Unity 7（7000.0.0a12） |
|---|---|---|
| フレームレート | 3.87 fps（259.0 ms/フレーム） | 3.75 fps（266.6 ms/フレーム） |
| 1 フレーム分のスクリプト処理時間（平均） | 244.8 ms | 257.1 ms |
| メインスレッドの処理時間（VSync 待ちを除く） | 258.9 ms | 266.4 ms |
| レンダースレッドの処理時間 | 16.0 ms | 17.3 ms |
| GPU の処理時間 | 13.3 ms | 13.3 ms |

- フレーム時間のほとんどはメインスレッドのスクリプト処理です（O(N²) なので、1000 体のときの約 45 倍）。GPU は 13 ms で、ボトルネックではありません。
- **Unity 7 の方が約 3% 遅く**なりました（フレームレート 3.75 fps 対 3.87 fps）。スクリプト処理時間は Unity 7 が約 5% 長いです。6 回ずつの計測値の範囲が重ならない（Unity 6 は 243.5〜245.8 ms、Unity 7 は 255.5〜259.0 ms）ので、ばらつきではない差です。
- 1000 体ではこの差は見えませんでした（5.5 ms 同士）。原因は調べていません。IL2CPP のバージョンや、`UnityEngine.Vector3` の実装の変更（上の「Unity 6・6.7・7 の差の原因」を参照）が関わっているかもしれませんが、推測です。
- シーンの `count` はビルドのときだけ 10000 にして、計測後に 1000 に戻しました。リポジトリのシーンは 1000 体のままです。

### 計測方法（Android）

- 計測用の一時スクリプトをビルドのときだけプロジェクトに入れ、計測後に消しました（Boids のコードとシーンは変えていません）。
- **フレームレート**：起動から 10 秒後に、20 秒ずつ 3 回計測しました。`QualitySettings.vSyncCount = 0`、`Application.targetFrameRate = 1000` にしていますが、Android では画面のリフレッシュレートが上限になります。
- **スクリプト処理時間**：Editor での計測と同じく、`Boids.Update` と 1000 体分の `Cube.Update` を直接呼んで Stopwatch で測り、30 フレーム分を 3 回繰り返した平均です。
- **メインスレッド・レンダースレッド・GPU の処理時間**：フレームレートの計測中に `FrameTimingManager` で取りました。メインスレッドの値は `cpuMainThreadFrameTime` から `cpuMainThreadPresentWaitTime` を引いたものです。
- アプリを 1 回起動するごとに上のすべてを計測し、Unity 6 → 7 → 6 → 7 の順に交互に 4 回ずつ起動しました。表の値は 4 回の平均です。

### 計測条件（Android）

- 2026-11-29 に計測
- 端末：Google Pixel 7a（Mali-G710、Vulkan、1080×2400、60 Hz）
- リリースビルド（Development Build ではない）、IL2CPP（Release）、ARM64、APK
- 端末の発熱による制限（Thermal Status）は、計測中ずっと 0（制限なし）。バッテリーの温度は 28.0 ℃ から 32.5 ℃ まで上がりました
- 後半の 2 回は端末の設定でリフレッシュレートを 90 Hz にしましたが、アプリは 60 Hz のまま動いたので、前半と同じ条件として扱っています
- 10000 体の計測では、起動の合間に 3 分ずつ休ませ、Unity 6 → 7 → 6 → 7 の順に 2 回ずつ起動しました。Thermal Status はずっと 0 で、バッテリーの温度は 24.8 ℃ から 28.3 ℃ まで上がりました。途中で端末が操作されてアプリがバックグラウンドに回った回は、結果に含めていません

## 参考文献

Boids の実装にあたって参考にした資料です。

- 武者拓也 著『[Unreal Engine 5で学ぶビジュアルエフェクト実装 基本機能からNiagara、シミュレーションまで](https://www.shoeisha.co.jp/book/detail/9784798182193)』翔泳社, 2023（ISBN 978-4-7981-8219-3）
- ぷらずも「[【Unity】Boidsアルゴリズムを用いて魚の群集シミュレーションを実装する](https://elekibear.com/post/20240528_01_unity_boids)」都会のエレキベア, 2024-05-28
- Mat Buckland 著, 松田晃一 訳『[実例で学ぶゲームAIプログラミング](https://www.oreilly.co.jp/books/9784873113395/)』オライリー・ジャパン, 2007（ISBN 978-4-87311-339-5）

## 実行方法

1. Unity Hub で `Unity6/`、`Unity7/`、`Unity6Job/`、`Unity6ECS/` のどれかを、表のバージョンの Unity で開きます。
2. `Assets/Scenes/BoidsScene.unity` を開いて Play します。
