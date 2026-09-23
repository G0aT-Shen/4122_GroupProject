using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;
using Whisper.Editor;

namespace Whisper.Tests.EditMode
{
    public sealed class PrototypeHudAssetTests
    {
        [Test]
        public void ImportedHudContainsAllRuntimeBindingsAndProjectTheme()
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PrototypeHudBuilder.UxmlPath);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PrototypeHudBuilder.PanelPath);
            Assert.That(tree, Is.Not.Null);
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.themeStyleSheet, Is.Not.Null);

            var root = tree.CloneTree();
            Assert.That(root.Q<ProgressBar>("healthBar"), Is.Not.Null);
            Assert.That(root.Q<ProgressBar>("sanBar"), Is.Not.Null);
            Assert.That(root.Q<Label>("healthValue"), Is.Not.Null);
            Assert.That(root.Q<Label>("sanValue"), Is.Not.Null);
            Assert.That(root.Q<Label>("endMessage"), Is.Not.Null);
            Assert.That(root.Q<VisualElement>("endScreen"), Is.Not.Null);
            Assert.That(root.styleSheets.count, Is.EqualTo(2));
        }
    }
}
