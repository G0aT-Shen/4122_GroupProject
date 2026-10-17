using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class CampaignHudAssetTests
    {
        [Test] public void CampaignResourcesHaveAllBindingsAndTheme()
        {
            var tree = Resources.Load<VisualTreeAsset>(CampaignHudController.ResourcePath);
            Assert.That(tree, Is.Not.Null);
            Assert.That(Resources.Load<StyleSheet>(CampaignHudController.ResourcePath), Is.Not.Null);
            Assert.That(Resources.Load<ThemeStyleSheet>("UI/CampaignTheme"), Is.Not.Null);
            var root = tree.CloneTree();
            foreach (var name in new[] { "roomName", "healthValue", "sanValue", "healthBar", "sanBar", "heldGods",
                "combatStatus", "mistAction", "sacrificeAction", "openSettings", "openOwned", "modalShade", "modalTitle",
                "modalBody", "modalCancel", "settingsBody", "masterVolume", "effectsVolume", "screenShake", "reducedMotion", "sanIntensity", "sanTint" })
                Assert.That(root.Q(name), Is.Not.Null, "Missing UXML binding: " + name);
            Assert.That(root.Q("sanTint").pickingMode, Is.EqualTo(PickingMode.Ignore));
            Assert.That(root.Q("sanTint").Children().All(edge => edge.pickingMode == PickingMode.Ignore), Is.True);
            Assert.That(root.Q<Button>("openSettings").focusable, Is.False, "Gameplay Space must not submit a focused toolbar button.");
        }
    }
}
