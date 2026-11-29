#nullable enable
using System;

namespace App
{
    /// <summary>
    /// 周期発動型の敵スキル基底クラス。
    /// 一定間隔（GetInterval）ごとに Execute を呼ぶタイマー処理を共通化する。
    /// レベルによる間隔・強度の変化は派生クラスで GetInterval / GetPower をオーバーライドする。
    /// </summary>
    public abstract class EnemySkillBase : IEnemySkill
    {
        public abstract EnemySkillType Type { get; }

        /// <summary>スキルレベル（1始まり）。高いほど発動頻度・強度が上がる</summary>
        public int Level { get; }

        /// <summary>発動の何秒前に予告を出すか（気づいてから身構える余裕を持たせる）</summary>
        public const float WarnLeadSeconds = 1.0f;

        private float _elapsed;
        private bool  _warnedThisCycle;
        private float _intervalScale = 1f;
        private float _startProgress;

        /// <summary>
        /// 技を複数持つ敵のバランス補正（EnemySkillRule.IntervalScaleFor / StartProgressFor）。
        /// intervalScale で発動間隔をのばし、startProgress（0〜1）だけタイマーを進めた状態から始める。OnEnter より前に呼ぶ。
        /// </summary>
        public void SetMultiSkill(float intervalScale, float startProgress)
        {
            _intervalScale = Math.Max(0.01f, intervalScale);
            _startProgress = Math.Clamp(startProgress, 0f, 0.99f);
        }

        /// <summary>補正込みの今の発動間隔（秒）</summary>
        public float CurrentInterval => GetInterval(Level) * _intervalScale;

        protected EnemySkillBase(int level)
        {
            Level = level;
        }

        /// <summary>ステージ開始時に呼ばれる。経過時間をリセットする</summary>
        public virtual void OnEnter(GameContext ctx)
        {
            _elapsed         = CurrentInterval * _startProgress;
            _warnedThisCycle = false;
        }

        /// <summary>毎フレーム呼ばれる。発動の少し前に予告を出し、間隔に達したら Execute を発動する</summary>
        public void Tick(float deltaTime, GameContext ctx)
        {
            var interval = CurrentInterval;
            if (interval <= 0f) return;

            _elapsed += deltaTime;

            // 予告：1周期に1回だけ、発動の WarnLeadSeconds 秒前を過ぎたら出す
            if (!_warnedThisCycle && _elapsed >= interval - WarnLeadSeconds)
            {
                _warnedThisCycle = true;
                ctx.ShowEnemySkillWarning?.Invoke(Type);
            }

            if (_elapsed < interval) return;

            _elapsed         = 0f;
            _warnedThisCycle = false;
            Execute(ctx);
        }

        /// <summary>次の発動までの残り秒数（デバッグ表示用）</summary>
        public float SecondsUntilNext => Math.Max(0f, CurrentInterval - _elapsed);

        /// <summary>
        /// 間隔を待たずに今すぐ発動し、タイマーを0から数え直す（デバッグウィンドウ用）。
        /// </summary>
        public void TriggerNow(GameContext ctx)
        {
            _elapsed         = 0f;
            _warnedThisCycle = false;
            Execute(ctx);
        }

        /// <summary>ステージ終了・敵切替時に呼ばれる</summary>
        public virtual void OnRelease(GameContext ctx) { }

        /// <summary>レベルに応じた発動間隔（秒）を返す</summary>
        protected abstract float GetInterval(int level);

        /// <summary>レベルに応じた効果量（消去数・回復量など）を返す。使わないスキルはデフォルト(1)のままでよい</summary>
        protected virtual int GetPower(int level) => 1;

        /// <summary>発動間隔に達したときの実際の処理</summary>
        protected abstract void Execute(GameContext ctx);
    }
}
#nullable disable
