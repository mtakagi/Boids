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

- `Assets/Scripts/Boids.cs`：Cube を `count` 個生成し、各 Cube にパラメータを渡します。
- `Assets/Scripts/Cube.cs`：毎フレーム、全 Cube との距離を調べて（O(N²)）、分離・整列・結合と壁からの回避を計算します。

## パラメータ（`BoidsScene` の Boids オブジェクト）

| 項目 | 値 | 内容 |
|---|---|---|
| count | 1000 | 個体数 |
| space | 2 | 初期配置の間隔 |
| separationDistance / Coefficient | 3 / 15 | 分離の範囲と強さ |
| alignmentDistance / Coefficient | 10 / 2 | 整列の範囲と強さ |
| cohesionDistance / Coefficient | 10 / 0.8 | 結合の範囲と強さ |
| wallAvoidanceCoefficient | 250 | 壁から押し戻す強さ |
| spaceScale | 50 | 移動範囲（中心から ±50） |
| maxSpeed | 20 | 最高速度 |

カメラは (0, 0, -160) から原点を向いていて、移動範囲全体が画面に入ります。

## 計測結果（GameObject 版）

どちらのプロジェクトも、まだ同じ GameObject 版の Boids です。
ECS 版と比べるときの基準値として残しています。

| 項目 | Unity 6（6000.0.85f2） | Unity 7（7000.0.0a12） | 比較 |
|---|---|---|---|
| スクリプトの実行環境 | Mono 6.13 | .NET 10（CoreCLR） | |
| フレームレート | 12.6 fps（79.4 ms/フレーム） | 18.5 fps（54.0 ms/フレーム） | 約 1.47 倍 |
| `Cube.Update` 1000 体分の処理時間（平均） | 72.4 ms | 48.9 ms | 約 1.48 倍 |
| それ以外の処理時間（差し引きの概算） | 約 7 ms | 約 5 ms | |

- フレーム時間の 9 割以上が、全 Cube 同士を比べる O(N²) の `Cube.Update` です。この時間には、Boids の計算そのものとエンジン API の呼び出しの両方が含まれていて、内訳はまだ分けて測っていません。
- **フレームレート**：Play 開始から 10 秒後に、20 秒ずつ 3 回計測した平均です（ばらつきは ±0.05 fps 以内）。
- **`Cube.Update` の処理時間**：1000 体分の `Cube.Update` を直接呼んで Stopwatch で測りました。30 フレーム分を 3 回繰り返した平均です。

### Unity 6 と Unity 7 の差の原因

Unity 7 の方が約 1.47 倍速い原因は、まだ確かめていません。候補は次のとおりです。

- スクリプトの実行環境の違い（Mono → CoreCLR）
- `transform.position` などエンジン API の呼び出しコストの違い。今の実装は内側のループでこれらを多数呼んでいます（[#1](https://github.com/mtakagi/Boids/issues/1)）
- ECS for All など、Unity 7 のエンジン側の変更

### 計測条件

- 2026-11-28 に計測
- Editor の Play モードで計測（Player ビルドではないため、Editor 自体の処理も含む）
- CPU：Intel Core Ultra 7 255H、GPU：NVIDIA GeForce RTX 4050 Laptop GPU
- VSync オフ、フレームレートの上限なし、解像度 1280×720
- 2 つの Editor が互いに影響しないよう、1 つずつ開いて計測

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
