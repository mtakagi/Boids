# AGENTS.md

AI エージェント向けの作業ガイドです。`CLAUDE.md` はこのファイルへのシンボリックリンクです。

## プロジェクト概要

Unity 7 の ECS for All でどれだけパフォーマンスが向上するかを測るためのテストプロジェクトです。
比較の基準として、GameObject ベースの単純な Boids を Unity 6 と Unity 7 で同じ構成にしています。
詳細と計測結果は `README.md` を参照してください。

| フォルダ | Unity バージョン |
|---|---|
| `Unity6/` | 6000.0.85f2 |
| `Unity7/` | 7000.0.0a12 |
| `Unity6Job/` | 6000.0.85f2 |
| `Unity6ECS/` | 6000.0.85f2 |
| `Unity7ECS/` | 7000.0.0b2 |

- `Unity6/` と `Unity7/` は GameObject 版、`Unity6Job/` は Job + Burst 版（Entities は使わない）、`Unity6ECS/` は ECS 版（Entities 1.5.0）、`Unity7ECS/` は ECS for All 版（Entities 7.0.0）です。
- `Unity6ECS/` のスクリプトは、ほかに `CubeSpawnSystem.cs`、`BoidsSystem.cs` があります。Boids オブジェクトは SubScene（`Assets/Scenes/BoidsScene/BoidsSubScene.unity`）に入っています。
- `Unity7ECS/` のスクリプトは、ほかに `BoidsSystem.cs` があります。SubScene と Baker は使わず、Cube は GameObject のまま `InstantiateAsync` で生成し、データコンポーネント（`CubeComponent`、`BoidsComponent`）を付けて Entity として扱います。
  - `TransformRef` は `IComponentData` ではないので、`ToComponentDataArray` や `SystemAPI.QueryBuilder().WithAll<TransformRef>()` は使えない（クエリは `EntityQueryBuilder` で作る）。
  - `InstantiateAsync` はデータコンポーネントの付いたプレハブを生成できないので、Cube のプレハブにはデータコンポーネントを付けない。
  - Enter Play Mode Options で、Play モードに入るときのドメインのリロードがオフになっている（ほかのプロジェクトはオン）。
- シーン：`Assets/Scenes/BoidsScene.unity`
- Boids の実装：`Assets/Scripts/Boids.cs`、`Assets/Scripts/Cube.cs`。Job 版の `Cube.cs` には、MonoBehaviour ではなくジョブ（`CubeJob`）が入っています。

## Boids の実装は自分で書く

Boids のアルゴリズムと実装（`Boids.cs`、`Cube.cs`、今後追加する ECS 版のコード）は、オーナーが理解するために自分で書きます。

- **エージェントはこれらのファイルを編集しない。** 明示的に頼まれた場合だけ編集する。
- 頼まれたときは、レビュー、説明、実装方針の提案、コード例の提示（チャット上）、動作確認、計測はしてよい。
- 改善点に気づいたら、コードを直すのではなく、指摘するか GitHub Issue にまとめる。

## プロジェクトをそろえる

- Unity 6 と Unity 7 は、同じ条件で比べられるようにそろえる。片方だけ変更したときは、その旨を伝える。
- シーンのパラメータを変えたら、5 つのプロジェクト（`Unity6Job/`、`Unity6ECS/`、`Unity7ECS/` を含む）のシーンと README の表を更新する。
  - `Unity6ECS/` のパラメータは、SubScene の Boids オブジェクトにある。
  - `Unity7ECS/` のパラメータは、`count` と `space` が Boids コンポーネントに、ほかが同じオブジェクトのデータコンポーネント `BoidsComponent` にある。

## 計測

- 2 つの Editor が互いに影響しないよう、1 つずつ開いて計測する。
- Editor の Play モードで、フレームレート（10 秒動かしてから 20 秒 × 3 回）と、1 フレーム分のスクリプト処理時間（30 フレーム × 3 回）を測る。スクリプト処理時間は、次のものを直接呼んで Stopwatch で測る。
  - GameObject 版（`Unity6/`、`Unity7/`）：`Boids.Update` と 1000 体分の `Cube.Update`
  - Job 版（`Unity6Job/`）：`Boids.Update`（ジョブのスケジュールから `Complete` まで）
  - ECS 版（`Unity6ECS/`、`Unity7ECS/`）：既定の World の `BoidsSystem` の `SystemHandle.Update` と、続けて呼ぶ `EntityManager.CompleteAllTrackedJobs()`。計測の直前にも `CompleteAllTrackedJobs()` を呼んで、ほかのジョブを終わらせておく
- Job 版と ECS 版は、Burst の Enable Compilation と Synchronous Compilation をオン、Safety Checks と Jobs Debugger をオフにして測る（Player ビルドに近い状態にするため）。次の値も計測条件として記録する。
  - Burst の設定（Enable Compilation、Safety Checks、Synchronous Compilation）、Jobs Debugger と Leak Detection の設定
  - ジョブのワーカースレッド数（`JobsUtility.JobWorkerCount`）
- Burst と Jobs の設定は Editor 全体の設定なので、計測のために変えたら計測後に元に戻す。
- Job 版と ECS 版を測る前に、Burst が実際に効いていることを確かめる。Editor.log に `blocked by a Windows code integrity policy` が出ていたら、Windows のスマート アプリ コントロールに Burst の DLL を止められていて、ジョブは Burst なしで動いている。
- Editor をバックグラウンドで動かすために一時的に変えた設定（自動ティック、Run In Background）は、計測後に元に戻す。
- 結果は README の「計測結果」に、計測条件と一緒に書く。原因は計測で確かめたことだけを書き、推測は推測と明記する。

## ファイルの形式

- 改行は LF、文字コードは UTF-8（BOM なし）。`.gitattributes` と `.editorconfig` に従う。
- `.cs` はスペース 4 でインデントし、行末に空白を残さない。
- Unity が書き出す YAML（シーン、プレハブ、`.meta` など）は手で整形しない。

## Git

- コミットとプッシュは頼まれたときだけ行う。
- 作業ツリーにあるオーナーの作業中の変更は、頼まれない限りコミットに含めない。
- `Library/`、`UserSettings/`、`Screenshots/` などは `.gitignore` で除外している。README に載せる画像は `docs/images/` に置く。
