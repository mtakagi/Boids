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

## 実行方法

1. Unity Hub で `Unity6/` または `Unity7/` を、表のバージョンの Unity で開きます。
2. `Assets/Scenes/BoidsScene.unity` を開いて Play します。
