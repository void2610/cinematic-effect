# Changelog

## [Unreleased]

### Added

- `CameraShake.SetShakeTargets` を追加。カメラの代わりに揺らす Transform を指定できる。
  UI をカメラに付けた Canvas (Screen Space - Camera) はカメラと一緒に動き、カメラを揺らしても画面が揺れて見えないため、
  何を揺らすかをプロジェクト側で選べるようにする。`CameraShakeEffect` と `CameraPerlinShakeEffect` の両方がこの指定に従う
- `CinematicSequence.WithoutWaits` を追加。待つ段 (PlayAndAwait / Delay) を落とし、
  残す演出の開始と停止だけを並べたシーケンスを作る (スキップ中に演出を待たず、終わった後の見た目へ揃える用途)。
  残す段も掛かり始めと解けの時間を 0 にして、抜けた直後から終わった後の見た目になる
- `IConfigurableCinematicEffect.DropTransitions` と `CinematicEffectConfig.WithoutTransitions` を追加。
  いまの設定の掛かり始めと解けの時間を 0 にする
- `ICinematicEffect.IsPlayingChanged` / `CinematicEffectDirector.EffectPlayingChanged` を追加。
  再生状態をポーリングせずに追えるようにするためのイベント

### Fixed

- `CinematicSequence.Play` で起動した演出が `RunAsync` の ct キャンセルで打ち切られ、
  見た目 (暗転・彩度等) を残したまま `IsPlaying` が false になる不整合を修正。
  `Play` の演出は Director の破棄まで生き、`Stop` / `ResetAll` / 再 Play で終わる
- `CinematicRendererFeatureInjector` が注入したフィーチャを Play 終了後もレンダラ資産のリストに残し、
  その後に資産を保存すると `{fileID: 0}` として焼き込まれ、URP の「missing RendererFeatures」エラーになる不具合を修正。
  エディタの Play 終了時に注入分を外して破棄し、ドメインリロード無効でも次の Play で注入し直す

## [0.1.0] - 2026-07-19

### Added

- my-unity-utils の `CinematicEffect/` を独立 UPM パッケージとして切り出し
- 全クラスを `Void2610.CinematicEffect` 名前空間へ移動
- my-unity-utils (`Void2610.UnityTemplate`) への依存を除去 (`CinematicSingletonBehaviour<T>` を同梱)
