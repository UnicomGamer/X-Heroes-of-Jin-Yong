using System;
using Game.Combat;
using Game.Core;
using Game.Save;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// 战斗数值独立测试（R5 / D-002）：不创建 MonoBehaviour、不初始化战斗场景，
    /// 直接锁 BattleSimulation 纯函数的原版公式数值。
    /// </summary>
    public class BattleSimulationTests
    {
        private const double Tol = 1e-9;
        private ModInfo _previousMod;

        [SetUp]
        public void SetUp()
        {
            _previousMod = GlobalData.CurrentMod;
            GlobalData.CurrentMod = null;
            LuaManager.Reload();
        }

        [TearDown]
        public void TearDown()
        {
            GlobalData.CurrentMod = _previousMod;
            LuaManager.Reload();
        }

        private static BattleSimulation.AttackCoreInput GoldenInput()
        {
            BattleSimulation.AttackCoreInput input = default(BattleSimulation.AttackCoreInput);
            input.SkillPower = 2.0f;
            input.SkillTiaohe = false;
            input.SkillSuit = 0.5f;
            input.SourceSkillAttribute = 120;
            input.SourceBili = 80;
            input.SourceFuyuan = 60;
            input.SourceCriticalProbabilityAdd = 0.05;
            input.SourceInternalYin = 20;
            input.SourceInternalYang = 40;
            input.SourceInternalAttack = 0.3f;
            input.SourceInternalCritical = 0.25f;
            input.TargetDingli = 90;
            input.TargetGengu = 70;
            input.TargetInternalDefence = 0.2f;
            input.SourceTeam = 2;
            input.TargetTeam = 2;
            input.Round = 3;
            input.IsZhenlongqijuBattle = false;
            return input;
        }

        [Test]
        public void SkillTypeAttributeNameMapsFiveSkillTypes()
        {
            Assert.That(BattleSimulation.SkillTypeAttributeName(0), Is.EqualTo("quanzhang"));
            Assert.That(BattleSimulation.SkillTypeAttributeName(1), Is.EqualTo("jianfa"));
            Assert.That(BattleSimulation.SkillTypeAttributeName(2), Is.EqualTo("daofa"));
            Assert.That(BattleSimulation.SkillTypeAttributeName(3), Is.EqualTo("qimen"));
            Assert.That(BattleSimulation.SkillTypeAttributeName(4), Is.EqualTo("gengu"));
            Assert.That(BattleSimulation.SkillTypeAttributeName(-1), Is.Null);
            Assert.That(BattleSimulation.SkillTypeAttributeName(5), Is.Null);
        }

        [Test]
        public void ElementBonusCoversTiaoheAndSuitRules()
        {
            Assert.That(BattleSimulation.ElementBonus(true, -0.5f, 40, 70), Is.EqualTo(0.7).Within(1e-6));
            Assert.That(BattleSimulation.ElementBonus(true, -0.5f, 40, 10), Is.EqualTo(0.4).Within(1e-6));
            Assert.That(BattleSimulation.ElementBonus(false, 0.2f, 20, 50), Is.EqualTo(0.1).Within(1e-6));
            Assert.That(BattleSimulation.ElementBonus(false, -0.3f, 40, 50), Is.EqualTo(0.12).Within(1e-6));
            Assert.That(BattleSimulation.ElementBonus(false, 0f, 40, 50), Is.EqualTo(0.0).Within(1e-9));
            Assert.That(BattleSimulation.ElementBonus(false, 0.2f, 20, 0), Is.EqualTo(0.0).Within(1e-9));
        }

        [Test]
        public void RoundMultipliersFollowZhoumuDefaultsAndSkipZhenlongqiju()
        {
            double attack;
            double defence;

            BattleSimulation.RoundMultipliers(false, 1, out attack, out defence);
            Assert.That(attack, Is.EqualTo(1.0).Within(Tol));
            Assert.That(defence, Is.EqualTo(1.0).Within(Tol));

            BattleSimulation.RoundMultipliers(false, 3, out attack, out defence);
            Assert.That(attack, Is.EqualTo(1.2).Within(Tol));
            Assert.That(defence, Is.EqualTo(1.16).Within(Tol));

            BattleSimulation.RoundMultipliers(true, 3, out attack, out defence);
            Assert.That(attack, Is.EqualTo(1.0).Within(Tol));
            Assert.That(defence, Is.EqualTo(1.0).Within(Tol));
        }

        [Test]
        public void ComputeAttackCoreMatchesLegacyGoldenValues()
        {
            BattleSimulation.AttackCoreResult result = BattleSimulation.ComputeAttackCore(GoldenInput());

            Assert.That(result.ElementBonus, Is.EqualTo(0.2).Within(Tol));
            Assert.That(result.RoundAttackMultiplier, Is.EqualTo(1.2).Within(Tol));
            Assert.That(result.RoundDefenceMultiplier, Is.EqualTo(1.16).Within(Tol));
            Assert.That(result.MinAttack, Is.EqualTo(87.36).Within(Tol));
            Assert.That(result.MaxAttack, Is.EqualTo(113.56800104141234).Within(Tol));
            Assert.That(result.CriticalRate, Is.EqualTo(0.14).Within(Tol));
            Assert.That(result.TargetDefence, Is.EqualTo(321.55200036644931).Within(Tol));
        }

        [Test]
        public void ComputeAttackCoreAppliesTeamScalingOnlyToTeamTwo()
        {
            BattleSimulation.AttackCoreInput input = GoldenInput();

            // 双方均非 Team 2：周目倍率算出但不套用。
            input.SourceTeam = 1;
            input.TargetTeam = 1;
            BattleSimulation.AttackCoreResult neutral = BattleSimulation.ComputeAttackCore(input);
            Assert.That(neutral.MinAttack, Is.EqualTo(72.8).Within(Tol));
            Assert.That(neutral.MaxAttack, Is.EqualTo(94.640000867843625).Within(Tol));
            Assert.That(neutral.TargetDefence, Is.EqualTo(277.20000031590462).Within(Tol));

            // 仅目标为 Team 2：只缩放防御。
            input.SourceTeam = 1;
            input.TargetTeam = 2;
            BattleSimulation.AttackCoreResult defenceOnly = BattleSimulation.ComputeAttackCore(input);
            Assert.That(defenceOnly.MinAttack, Is.EqualTo(72.8).Within(Tol));
            Assert.That(defenceOnly.MaxAttack, Is.EqualTo(94.640000867843625).Within(Tol));
            Assert.That(defenceOnly.TargetDefence, Is.EqualTo(321.55200036644931).Within(Tol));

            // 仅来源为 Team 2：只缩放攻击。
            input.SourceTeam = 2;
            input.TargetTeam = 1;
            BattleSimulation.AttackCoreResult attackOnly = BattleSimulation.ComputeAttackCore(input);
            Assert.That(attackOnly.MinAttack, Is.EqualTo(87.36).Within(Tol));
            Assert.That(attackOnly.MaxAttack, Is.EqualTo(113.56800104141234).Within(Tol));
            Assert.That(attackOnly.TargetDefence, Is.EqualTo(277.20000031590462).Within(Tol));
        }

        [Test]
        public void ComputeAttackCoreSkipsZhoumuScalingInZhenlongqiju()
        {
            BattleSimulation.AttackCoreInput input = GoldenInput();
            input.IsZhenlongqijuBattle = true;
            BattleSimulation.AttackCoreResult result = BattleSimulation.ComputeAttackCore(input);

            Assert.That(result.RoundAttackMultiplier, Is.EqualTo(1.0).Within(Tol));
            Assert.That(result.RoundDefenceMultiplier, Is.EqualTo(1.0).Within(Tol));
            Assert.That(result.MinAttack, Is.EqualTo(72.8).Within(Tol));
            Assert.That(result.MaxAttack, Is.EqualTo(94.640000867843625).Within(Tol));
            Assert.That(result.TargetDefence, Is.EqualTo(277.20000031590462).Within(Tol));
        }

        [Test]
        public void ComputeAttackCoreTiaoheAndNegativeSuitAffectElementBonus()
        {
            BattleSimulation.AttackCoreInput input = GoldenInput();
            input.SkillTiaohe = true;
            BattleSimulation.AttackCoreResult tiaohe = BattleSimulation.ComputeAttackCore(input);
            // Max(Yin=20, Yang=40) / 100 = 0.4；来源 Team 2 时叠加周目攻击倍率 1.2。
            Assert.That(tiaohe.ElementBonus, Is.EqualTo(0.4).Within(Tol));
            Assert.That(tiaohe.MinAttack, Is.EqualTo(101.92).Within(Tol));

            input.SkillTiaohe = false;
            input.SkillSuit = -0.5f;
            BattleSimulation.AttackCoreResult negative = BattleSimulation.ComputeAttackCore(input);
            // Yin=20 → 0.5 * 20 / 100 = 0.1。
            Assert.That(negative.ElementBonus, Is.EqualTo(0.1).Within(Tol));
            Assert.That(negative.MinAttack, Is.EqualTo(80.080000000000013).Within(Tol));
        }

        [Test]
        public void DamageReductionMatchesLegacyFormula()
        {
            Assert.That(BattleSimulation.DamageReduction(150.0), Is.EqualTo(0.2439).Within(1e-12));
            Assert.That(BattleSimulation.DamageReduction(0.0), Is.EqualTo(0.9 - Math.Pow(0.9, 1.0)).Within(1e-12));
            Assert.That(BattleSimulation.DamageReduction(150.0), Is.EqualTo(Game.Roles.Role.DefenceDescAttack(150.0)).Within(Tol));
            Assert.That(BattleSimulation.DamageReduction(300.0), Is.GreaterThan(BattleSimulation.DamageReduction(150.0)));
        }
    }
}
