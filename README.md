# Boids

Unity 7 の ECS for All でどれだけパフォーマンスが向上するかを測るためのテストプロジェクトです。
比較の基準として、GameObject ベースの単純な Boids を Unity 6 と Unity 7 で同じ構成にしています。

## 構成

| フォルダ | Unity バージョン |
|---|---|
| `Unity6/` | 6000.0.85f2 |
| `Unity7/` | 7000.0.0a12 |

どちらも URP プロジェクトで、シーンは `Assets/Scenes/BoidsScene.unity` です。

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
  - Player ビルドでの差は測っていません。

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

## 参考文献

Boids の実装にあたって参考にした資料です。

- 武者拓也 著『[Unreal Engine 5で学ぶビジュアルエフェクト実装 基本機能からNiagara、シミュレーションまで](https://www.shoeisha.co.jp/book/detail/9784798182193)』翔泳社, 2023（ISBN 978-4-7981-8219-3）
- ぷらずも「[【Unity】Boidsアルゴリズムを用いて魚の群集シミュレーションを実装する](https://elekibear.com/post/20240528_01_unity_boids)」都会のエレキベア, 2024-05-28
- Mat Buckland 著, 松田晃一 訳『[実例で学ぶゲームAIプログラミング](https://www.oreilly.co.jp/books/9784873113395/)』オライリー・ジャパン, 2007（ISBN 978-4-87311-339-5）

## 実行方法

1. Unity Hub で `Unity6/` または `Unity7/` を、表のバージョンの Unity で開きます。
2. `Assets/Scenes/BoidsScene.unity` を開いて Play します。
