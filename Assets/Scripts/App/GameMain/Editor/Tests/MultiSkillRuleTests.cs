#nullable enable
using NUnit.Framework;

namespace App.Tests
{
    /// <summary>
    /// 技を複数持つ敵のバランスの決まり（2026-11-29 ユーザー決定）。
    /// どの組み合わせでも自動でかかるよう、技の数だけで決める：
    /// ・各技の発動間隔を、技1つ=1倍・2つ=1.25倍・3つ=1.5倍・4つ以上=1.75倍にのばす（1回の強さは変えない）
    /// ・同じ敵の技は最初のタイマーを技の数で等分した分ずつ進めて始め、同時に発動しにくくする
    /// </summary>
    public sealed class MultiSkillRuleTests
    {
        [Test]
        public void IntervalScale_GrowsWithSkillCount()
        {
            Assert.That(EnemySkillRule.IntervalScaleFor(0), Is.EqualTo(1f));
            Assert.That(EnemySkillRule.IntervalScaleFor(1), Is.EqualTo(1f));
            Assert.That(EnemySkillRule.IntervalScaleFor(2), Is.EqualTo(1.25f));
            Assert.That(EnemySkillRule.IntervalScaleFor(3), Is.EqualTo(1.5f));
            Assert.That(EnemySkillRule.IntervalScaleFor(4), Is.EqualTo(1.75f));
            Assert.That(EnemySkillRule.IntervalScaleFor(6), Is.EqualTo(1.75f), "4つ以上は同じ");
        }

        [Test]
        public void StartProgress_SpreadsEvenly()
        {
            Assert.That(EnemySkillRule.StartProgressFor(0, 1), Is.EqualTo(0f));
            Assert.That(EnemySkillRule.StartProgressFor(0, 3), Is.EqualTo(0f));
            Assert.That(EnemySkillRule.StartProgressFor(1, 3), Is.EqualTo(1f / 3f).Within(1e-5f));
            Assert.That(EnemySkillRule.StartProgressFor(2, 3), Is.EqualTo(2f / 3f).Within(1e-5f));
        }

        /// <summary>発動間隔10秒・発動回数を数えるだけのテスト用スキル</summary>
        private sealed class CountingSkill : EnemySkillBase
        {
            public int ExecuteCount;
            public CountingSkill() : base(1) { }
            public override EnemySkillType Type => EnemySkillType.Clock;
            protected override float GetInterval(int level) => 10f;
            protected override void Execute(GameContext ctx) => ExecuteCount++;
        }

        // 間隔の補正がかかると、その分だけ発動が遅れる
        [Test]
        public void Skill_UsesScaledInterval()
        {
            var skill = new CountingSkill();
            var ctx   = new GameContext(null!, null, null!, _ => { });
            skill.SetMultiSkill(intervalScale: 1.5f, startProgress: 0f);
            skill.OnEnter(ctx);
            Assert.That(skill.CurrentInterval, Is.EqualTo(15f));
            skill.Tick(14.9f, ctx);
            Assert.That(skill.ExecuteCount, Is.EqualTo(0));
            skill.Tick(0.2f, ctx);
            Assert.That(skill.ExecuteCount, Is.EqualTo(1));
        }

        // 開始位置をずらすと、その分早く最初の発動が来る
        [Test]
        public void Skill_StartsPartwayThroughInterval()
        {
            var skill = new CountingSkill();
            skill.SetMultiSkill(intervalScale: 1f, startProgress: 0.5f);
            skill.OnEnter(new GameContext(null!, null, null!, _ => { }));
            Assert.That(skill.SecondsUntilNext, Is.EqualTo(5f).Within(1e-4f));
        }
    }
}
#nullable disable
