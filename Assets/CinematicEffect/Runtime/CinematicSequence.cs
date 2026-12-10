using System;
using System.Collections.Generic;

namespace Void2610.CinematicEffect
{
    /// <summary>
    /// 映画的演出の手順を記述する純粋なデータクラス。
    /// エフェクトのインスタンスを持たず、型情報と操作種別のみを保持する。
    /// 実行は <see cref="CinematicDirector.RunAsync"/> が担当する。
    /// </summary>
    public sealed class CinematicSequence
    {
        /// <summary>ステップの操作種別。</summary>
        public enum StepKind
        {
            /// <summary>Fire-and-Forget で開始。</summary>
            Play,

            /// <summary>完了を待機して開始。</summary>
            PlayAndAwait,

            /// <summary>停止を待機。</summary>
            Stop,

            /// <summary>指定秒数だけ待機。</summary>
            Delay,
        }

        /// <summary>シーケンスの1ステップ。record struct は C# 10 構文で Unity (C# 9) でコンパイルできないため使わない。</summary>
        internal readonly struct Step
        {
            public StepKind Kind { get; }
            public Type EffectType { get; }
            public float DelaySeconds { get; }
            public CinematicEffectConfig Config { get; }

            /// <summary>掛かり始めと解けの時間を 0 にして、即座に終わった後の見た目にするか。</summary>
            public bool Instant { get; }

            public Step(StepKind kind, Type effectType = null, float delaySeconds = 0f, CinematicEffectConfig config = null, bool instant = false)
            {
                Kind = kind;
                EffectType = effectType;
                DelaySeconds = delaySeconds;
                Config = config;
                Instant = instant;
            }
        }

        private readonly List<Step> _steps = new();

        private CinematicSequence() { }

        /// <summary>新しいシーケンスを生成する。</summary>
        public static CinematicSequence Create() => new();

        /// <summary>演出を Fire-and-Forget で開始する（ループ型エフェクト向け）。</summary>
        public CinematicSequence Play<T>(CinematicEffectConfig config = null) where T : class, ICinematicEffect
        {
            _steps.Add(new Step(StepKind.Play, typeof(T), config: config));
            return this;
        }

        /// <summary>演出を開始し、完了を待機する（1回完結型エフェクト向け）。</summary>
        public CinematicSequence PlayAndAwait<T>(CinematicEffectConfig config = null) where T : class, ICinematicEffect
        {
            _steps.Add(new Step(StepKind.PlayAndAwait, typeof(T), config: config));
            return this;
        }

        /// <summary>演出を停止し、停止アニメーションの完了を待機する。</summary>
        public CinematicSequence Stop<T>(CinematicEffectConfig config = null) where T : class, ICinematicEffect
        {
            _steps.Add(new Step(StepKind.Stop, typeof(T), config: config));
            return this;
        }

        /// <summary>演出を Fire-and-Forget で開始する（ランタイム型解決用）。</summary>
        public CinematicSequence Play(Type effectType, CinematicEffectConfig config = null)
        {
            _steps.Add(new Step(StepKind.Play, effectType, config: config));
            return this;
        }

        /// <summary>演出を開始し、完了を待機する（ランタイム型解決用）。</summary>
        public CinematicSequence PlayAndAwait(Type effectType, CinematicEffectConfig config = null)
        {
            _steps.Add(new Step(StepKind.PlayAndAwait, effectType, config: config));
            return this;
        }

        /// <summary>演出を停止し、停止アニメーションの完了を待機する（ランタイム型解決用）。</summary>
        public CinematicSequence Stop(Type effectType, CinematicEffectConfig config = null)
        {
            _steps.Add(new Step(StepKind.Stop, effectType, config: config));
            return this;
        }

        /// <summary>指定秒数だけ待機する。</summary>
        public CinematicSequence Delay(float seconds)
        {
            _steps.Add(new Step(StepKind.Delay, delaySeconds: seconds));
            return this;
        }

        /// <summary>
        /// 待つ段 (PlayAndAwait と Delay) を落とし、残す演出の開始 (Play) と停止 (Stop) だけを並べた新しいシーケンスを作る。
        /// 残す段も掛かり始めと解けの時間を 0 にして即座に済ませる。
        /// 一度きりの演出を飛ばしつつ、最後まで再生したときに残る見た目へ揃えたいとき (スキップ等) に使う
        /// </summary>
        public CinematicSequence WithoutWaits()
        {
            var result = new CinematicSequence();
            foreach (var step in _steps)
            {
                if (step.Kind is StepKind.Play or StepKind.Stop) result._steps.Add(new Step(step.Kind, step.EffectType, config: step.Config, instant: true));
            }
            return result;
        }

        /// <summary><see cref="CinematicDirector"/> がステップを読み取るための公開プロパティ。</summary>
        internal IReadOnlyList<Step> Steps => _steps;
    }
}
