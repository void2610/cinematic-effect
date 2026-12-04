using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LitMotion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Void2610.CinematicEffect
{
    /// <summary>
    /// LitMotionを使用したシンプルなカメラ振動システム
    ///
    /// 既定では <see cref="Camera.main"/> の transform を揺らすため、 シーンに本コンポーネントを
    /// 事前配置する必要はない (Singleton が自動生成し、 都度 Camera.main を解決する)。
    /// 特定カメラを揺らしたい場合は <see cref="TargetCamera"/> に明示セットするか、
    /// Inspector の <c>targetCamera</c> に割り当てる。
    /// UI をカメラに付けた Canvas (Screen Space - Camera) はカメラと一緒に動いて揺れて見えないため、
    /// そうした構成では <see cref="SetShakeTargets"/> で揺らす Transform をプロジェクト側が指定する。
    /// </summary>
    public class CameraShake : CinematicSingletonBehaviour<CameraShake>
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Transform[] shakeTargets;
        protected MotionHandle ShakeHandle;

        /// <summary>揺らす対象のカメラ。 未設定なら <see cref="Camera.main"/> を都度解決する。</summary>
        public Camera TargetCamera
        {
            get
            {
                if (targetCamera == null) targetCamera = Camera.main;
                return targetCamera;
            }
            set => targetCamera = value;
        }

        /// <summary>カメラの代わりに揺らす Transform を指定する。空にするとカメラを揺らす既定に戻る</summary>
        public void SetShakeTargets(params Transform[] targets) => shakeTargets = targets;

        /// <summary>いま揺らす対象。指定があればそれ (破棄済みは除く)、無ければカメラ</summary>
        public IReadOnlyList<Transform> ResolveShakeTargets()
        {
            var resolved = new List<Transform>();
            if (shakeTargets != null)
            {
                foreach (var target in shakeTargets)
                {
                    if (target != null) resolved.Add(target);
                }
            }
            if (resolved.Count > 0) return resolved;
            var cam = TargetCamera;
            if (cam != null) resolved.Add(cam.transform);
            return resolved;
        }

        /// <summary>
        /// カメラを振動させる（非同期実行）
        /// </summary>
        public void ShakeCamera(float magnitude, float duration, int frequency = 10, float dampingRatio = 0.5f) => ShakeCameraAsync(magnitude, duration, frequency, dampingRatio).Forget();

        /// <summary>
        /// カメラの振動を止める
        /// </summary>
        public void StopShake() => ShakeHandle.TryComplete();

        /// <summary>
        /// シェイク中かどうか
        /// </summary>
        public bool IsShaking() => ShakeHandle.IsActive();

        /// <summary>
        /// 揺らす対象を一定時間揺らし、完了後に await できる
        /// </summary>
        public virtual async UniTask ShakeCameraAsync(float magnitude, float duration, int frequency = 10, float dampingRatio = 0.5f)
        {
            var targets = ResolveShakeTargets();
            if (targets.Count == 0) return; // 揺らす対象が無ければ静かに無視する

            ShakeHandle.TryComplete();

            var startPositions = new Vector3[targets.Count];
            for (var i = 0; i < targets.Count; i++) startPositions[i] = targets[i].position;

            ShakeHandle = LMotion.Shake.Create(startValue: Vector3.zero, strength: Vector3.one * magnitude, duration: duration)
                .WithFrequency(frequency)
                .WithDampingRatio(dampingRatio)
                .Bind(v => MoveTargets(targets, startPositions, v))
                .AddTo(this);

            await ShakeHandle.ToUniTask();
            MoveTargets(targets, startPositions, Vector3.zero);
        }

        /// <summary>対象をそれぞれの基準位置から同じだけずらす (破棄済みは飛ばす)</summary>
        public static void MoveTargets(IReadOnlyList<Transform> targets, Vector3[] startPositions, Vector3 offset)
        {
            for (var i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null) targets[i].position = startPositions[i] + offset;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            // DontDestroyOnLoadを解除してシーン固有で使用
            SceneManager.MoveGameObjectToScene(gameObject, SceneManager.GetActiveScene());
        }

        protected override void OnDestroy()
        {
            ShakeHandle.TryCancel();
            base.OnDestroy();
        }
    }
}
