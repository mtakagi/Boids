# AGENTS.md

AI エージェント向けの作業ガイドです。`CLAUDE.md` はこのファイルへのシンボリックリンクです。

## プロジェクト概要

Unity 7 の ECS for All でどれだけパフォーマンスが向上するかを測るためのテストプロジェクトです。
比較の基準として、GameObject ベースの単純な Boids を Unity 6 と Unity 7 で同じ構成にしています。
詳細と計測結果は `README.md` を参照してください。

| フォルダ | Unity バージョン |
|---|---|
| `Unity6/` | 6000.0.85f2 |
| `Unity7/` | 7000.0.0b2 |

- 1 つのプロジェクトに、版ごとのフォルダ（`Assets/` の下）がある。版ごとに、スクリプト、Cube のプレハブ、シーン、asmdef が入っていて、名前空間とアセンブリで分けている（どの版もクラス名は `Boids` と `Cube`）。
  - `GameObject/`：GameObject 版（`GameObjectBoids`、シーン `GameObjectScene.unity`）
  - `Job/`：Job + Burst 版（`JobBoids`、`JobScene.unity`）。`Cube.cs` には、MonoBehaviour ではなくジョブ（`CubeJob`）が入っている
  - `ECS/`：ECS 版（`EcsBoids`、`ECSScene.unity`）。ほかに `CubeSpawnSystem.cs`、`BoidsSystem.cs` がある。Boids オブジェクトは SubScene（`ECSScene/BoidsSubScene.unity`）に入っている。Unity 6 は Entities 1.5.0、Unity 7 は Entities 7.0.0
  - `ECSForAll/`：ECS for All 版（`EcsForAllBoids`、`ECSForAllScene.unity`）。Unity 7 だけ。ほかに `BoidsSystem.cs` がある
  - `ComputeShader/`：Compute Shader 版（`ComputeShaderBoids`、`ComputeShaderScene.unity`）。ほかに `BoidsShader.compute` がある
- `Assets/Bootstrap/BoidsBootstrap.cs`（`ICustomBootstrap`）が、ECS 版と ECS for All 版のシーン（パスが `Assets/ECS` で始まる）でだけ既定の World にシステムを入れる。ほかのシーンでは、システムを持たず PlayerLoop に入らない World だけになる。シーンのフォルダ名を変えるときは、ここも合わせる。
- ECS for All 版について：
  - SubScene と Baker は使わず、Cube は GameObject のまま `InstantiateAsync` で生成し、データコンポーネント（`CubeComponent`、`BoidsComponent`）を付けて Entity として扱う。
  - `TransformRef` は `IComponentData` ではないので、`ToComponentDataArray` や `SystemAPI.QueryBuilder().WithAll<TransformRef>()` は使えない（クエリは `EntityQueryBuilder` で作る）。
  - `InstantiateAsync` はデータコンポーネントの付いたプレハブを生成できないので、Cube のプレハブにはデータコンポーネントを付けない。
  - シーンに保存したデータコンポーネントは、型の名前空間とアセンブリ名（`m_Type: {class: ..., ns: ..., asm: ...}`）で参照される。名前空間や asmdef を変えたら、シーンの参照も合わせる。
- `Unity7/` は、Enter Play Mode Options で、Play モードに入るときのドメインのリロードがオフになっている（`Unity6/` はオン）。

## Boids の実装は自分で書く

Boids のアルゴリズムと実装（各版の `Boids.cs`、`Cube.cs`、システム、Compute Shader）は、オーナーが理解するために自分で書きます。

- **エージェントはこれらのファイルを編集しない。** 明示的に頼まれた場合だけ編集する。
- 頼まれたときは、レビュー、説明、実装方針の提案、コード例の提示（チャット上）、動作確認、計測はしてよい。
- 改善点に気づいたら、コードを直すのではなく、指摘するか GitHub Issue にまとめる。

## プロジェクトをそろえる

- Unity 6 と Unity 7 は、同じ条件で比べられるようにそろえる。片方だけ変更したときは、その旨を伝える。
- シーンのパラメータを変えたら、2 つのプロジェクトのすべての版のシーンと README の表を更新する。
  - ECS 版のパラメータは、SubScene の Boids オブジェクトにある。
  - ECS for All 版のパラメータは、`count` と `space` が Boids コンポーネントに、ほかが同じオブジェクトのデータコンポーネント `BoidsComponent` にある。

## 計測

- 2 つの Editor が互いに影響しないよう、1 つずつ開いて計測する。
- `Unity7/` のビルドターゲットは Windows で、Game ビューの解像度の一覧に 1280×720 がない。計測中だけ追加して、計測後に消す。
- Editor の Play モードで、フレームレート（10 秒動かしてから 20 秒 × 3 回）と、1 フレーム分のスクリプト処理時間（30 フレーム × 3 回）を測る。スクリプト処理時間は、次のものを直接呼んで Stopwatch で測る。
  - GameObject 版：`Boids.Update` と 1000 体分の `Cube.Update`
  - Job 版：`Boids.Update`（ジョブのスケジュールから `Complete` まで）
  - ECS 版と ECS for All 版：既定の World の `BoidsSystem` の `SystemHandle.Update` と、続けて呼ぶ `EntityManager.CompleteAllTrackedJobs()`。計測の直前にも `CompleteAllTrackedJobs()` を呼んで、ほかのジョブを終わらせておく
  - Compute Shader 版：`Boids.Update`。CPU 側の時間だけで、GPU の計算と読み戻しのコールバックは入らないので、ほかの版とは比べられない
- Burst の Enable Compilation と Synchronous Compilation をオン、Safety Checks と Jobs Debugger をオフにして測る（Player ビルドに近い状態にするため）。1 つのプロジェクトの中では、すべての版を同じ設定で測る。次の値も計測条件として記録する。
  - Burst の設定（Enable Compilation、Safety Checks、Synchronous Compilation）、Jobs Debugger と Leak Detection の設定
  - ジョブのワーカースレッド数（`JobsUtility.JobWorkerCount`）
- Burst と Jobs の設定は Editor 全体の設定なので、計測のために変えたら計測後に元に戻す。
- 測る前に、Burst が実際に効いていることを確かめる。Editor.log に `blocked by a Windows code integrity policy` が出ていたら、Windows のスマート アプリ コントロールに Burst の DLL を止められていて、ジョブは Burst なしで動いている。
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

## 日本語の執筆・添削
- 日本語の執筆・添削には natural-japanese スキルと textlint MCP を必ず併用する。
- 両方の検査結果を統合し、文脈に応じて修正する。
- 原文の意味・事実・専門用語・確信の度合いを維持する。
- 修正後は両方の検査を再実行し、残存する指摘とその理由を報告する。
