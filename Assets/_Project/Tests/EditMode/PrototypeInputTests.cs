using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Whisper.Editor;
using Whisper.Player;

namespace Whisper.Tests.EditMode
{
    public sealed class PrototypeInputTests
    {
        [Test]
        public void AssetKeepsPrototypeControlsInSeparateMaps()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(PrototypeInputBuilder.AssetPath);

            Assert.That(asset, Is.Not.Null);
            AssertBindings(asset.FindAction("Gameplay/Move", true),
                "<Keyboard>/w", "<Keyboard>/a", "<Keyboard>/s", "<Keyboard>/d",
                "<Keyboard>/upArrow", "<Keyboard>/leftArrow", "<Keyboard>/downArrow", "<Keyboard>/rightArrow");
            AssertBindings(asset.FindAction("Gameplay/Attack", true), "<Keyboard>/j", "<Mouse>/leftButton");
            AssertBindings(asset.FindAction("Gameplay/Dash", true), "<Keyboard>/space", "<Gamepad>/buttonSouth");
            AssertBindings(asset.FindAction("Gameplay/Skill", true), "<Keyboard>/q", "<Gamepad>/leftShoulder");
            AssertBindings(asset.FindAction("Gameplay/Attack", true), "<Gamepad>/rightShoulder");
            AssertBindings(asset.FindAction("UI/Restart", true), "<Keyboard>/r");
        }

        [Test]
        public void SwitchingToUiDisablesAttackAndKeepsRestartAvailable()
        {
            var owner = new GameObject("Input Test Owner");
            owner.SetActive(false);

            try
            {
                var input = PrototypeInputBuilder.Add(owner);
                owner.SetActive(true);
                InvokeLifecycle(input, "Awake");
                InvokeLifecycle(input, "OnEnable");

                Assert.That(input.GameplayActive, Is.True);
                Assert.That(input.UiActive, Is.False);

                input.SwitchToUi();

                Assert.That(input.GameplayActive, Is.False);
                Assert.That(input.UiActive, Is.True);
                Assert.That(input.Move, Is.EqualTo(Vector2.zero));
                Assert.That(input.AttackPressed, Is.False);

                input.SwitchToGameplay();

                Assert.That(input.GameplayActive, Is.True);
                Assert.That(input.UiActive, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        private static void AssertBindings(InputAction action, params string[] requiredPaths)
        {
            var paths = action.bindings.Select(binding => binding.path).ToArray();
            foreach (var requiredPath in requiredPaths)
            {
                Assert.That(paths, Does.Contain(requiredPath), $"Missing {requiredPath} in {action.name}");
            }
        }

        private static void InvokeLifecycle(PrototypeInput input, string methodName)
        {
            typeof(PrototypeInput)
                .GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(input, null);
        }
    }
}
