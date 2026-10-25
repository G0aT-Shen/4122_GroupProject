using NUnit.Framework;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Tests
{
    /// <summary>Regression cases assembled by real HUD, shrine and surgery flows.</summary>
    public sealed class LocalizationCompositionTests
    {
        private bool _hadLanguage;
        private int _language;
        private const string Key = PresentationSettings.Prefix + "Language";

        [SetUp] public void Setup()
        {
            _hadLanguage = PlayerPrefs.HasKey(Key);
            _language = PlayerPrefs.GetInt(Key);
            PresentationSettings.SetLanguage(GameLanguage.English);
        }
        [TearDown] public void Teardown()
        {
            PresentationSettings.SetLanguage((GameLanguage)_language);
            if (!_hadLanguage) PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        [TestCase("冲刺  1 / 2   ·   回充 1.2s")]
        [TestCase("打捞铜币 6   ·   赐福 3\n燧日 / 缄夜 / 噬渊")]
        [TestCase("第 2 波 · 敌人 3 · 护盾 10 · 潜行 · 下击必暴击 · 闪避减伤")]
        [TestCase("灼印 · 普攻附加点燃：每秒3点伤害，持续3秒。（领取 0 理智）")]
        [TestCase("献祭 · 主动消耗10 San，本房攻击力+30%，可叠加3层。（领取 10 理智；主动另耗 10 / 次）")]
        [TestCase("领取代价    <color=#E8E1D1>10 San</color>\n主动发动    <color=#E5ADB6>10 San / 次</color>")]
        [TestCase("1  /  潮蚀干船坞  ·  后续：沉钟礼拜堂 / 封印圣所")]
        [TestCase("制作 Lv1 · 2 残渣")]
        [TestCase("升级 Lv3 · 8 残渣")]
        public void ComposedUiHasNoUntranslatedChinese(string source)
        {
            var rendered = GameLocalization.Translate(source);
            Assert.That(GameLocalization.ContainsChinese(rendered), Is.False, rendered);
        }

        [Test] public void RouteFloorIsNotTranslatedAsCombatWave()
        {
            var translated = GameLocalization.Translate("第 2 层：精英 / 休整");
            Assert.That(translated, Is.EqualTo("Floor 2: Elite / Rest"));
        }

        [Test] public void NumericCostTemplateDoesNotConsumeFollowingParagraphs()
        {
            const string source = "Lv1：普攻与冲刺攻击伤害 +15%。\nLv2：C / LB 释放撕裂，前方 110° 扇形，冷却 6 秒；Q 蓄力保留。\nLv3：普攻第三段命中范围扩展为周身回旋。\n\n装配代价：理智上限 −5。升级不重复增加上限代价。\n升级 Lv2：深潜残渣 ×5；现有 6。\n\n材料来源：真实击败精英获得 3 份深潜残渣，击败主教获得 5 份；归家时入柜。";
            var translated = GameLocalization.Translate(source);
            Assert.That(GameLocalization.ContainsChinese(translated), Is.False, translated);
            Assert.That(translated, Does.Contain("Deep Residue ×5; available: 6."));
            Assert.That(translated, Does.Contain("Materials: defeat an Elite to earn 3 Deep Residue"));
            Assert.That(translated, Does.Contain("−5 maximum Sanity"));
        }
    }
}
