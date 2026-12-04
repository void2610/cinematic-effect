using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Void2610.CinematicEffect
{
    /// <summary>
    /// パーリンノイズを使ったゆっくりとした滑らかなカメラ揺れ演出。
    /// 揺らす対象は <see cref="CameraShake.ResolveShakeTargets"/> に従う (既定はカメラ)。
    /// </summary>
    public sealed class CameraPerlinShakeEffect : ConfigurableCinematicEffectBase<CameraPerlinShakeConfig>
    {
        public override string EffectName => "カメラ揺れ（パーリンノイズ）";

        private IReadOnlyList<Transform> _targets;
        private Vector3[] _startPositions;
        private Vector3 _offset;

        public CameraPerlinShakeEffect() : base()
        {
            OnResetImmediate();
        }

        protected override async UniTask OnStopAsync(CancellationToken ct)
        {
            if (_targets == null) return;

            // 現在のずれから基準位置へスムーズに補間して戻す
            var currentOffset = _offset;
            await AnimateBlendAsync(0f, 1f, CurrentConfig.ExitDuration, CurrentConfig.Ease, t =>
            {
                _offset = Vector3.Lerp(currentOffset, Vector3.zero, t);
                CameraShake.MoveTargets(_targets, _startPositions, _offset);
            }, ct);

            OnResetImmediate();
        }

        protected override async UniTask OnPlayAsync(CancellationToken ct)
        {
            _targets = CameraShake.Instance.ResolveShakeTargets();
            if (_targets.Count == 0) return;

            _startPositions = new Vector3[_targets.Count];
            for (var i = 0; i < _targets.Count; i++) _startPositions[i] = _targets[i].position;
            // サンプリング開始位置をランダムにして単調にならないようにする
            var seed = Random.value * 1000f;
            // 開始時点のノイズ値を基準にすることで elapsed=0 のオフセットが必ず 0 になる
            var baseX = Mathf.PerlinNoise(seed, 0f);
            var baseY = Mathf.PerlinNoise(0f, seed);
            var elapsed = 0f;

            while (!ct.IsCancellationRequested)
            {
                var x = (Mathf.PerlinNoise(seed + elapsed * CurrentConfig.Speed, 0f) - baseX) * 2f * CurrentConfig.Magnitude;
                var y = (Mathf.PerlinNoise(0f, seed + elapsed * CurrentConfig.Speed) - baseY) * 2f * CurrentConfig.Magnitude;
                _offset = new Vector3(x, y, 0f);
                CameraShake.MoveTargets(_targets, _startPositions, _offset);

                elapsed += Time.deltaTime;
                await UniTask.Yield(ct);
            }
        }

        protected override void OnResetImmediate()
        {
            if (_targets == null) return;
            _offset = Vector3.zero;
            CameraShake.MoveTargets(_targets, _startPositions, _offset);
            _targets = null;
        }
    }
}
