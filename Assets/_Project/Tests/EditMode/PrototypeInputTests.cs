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

        [Test]
        public void GlobalCommandMapKeepsBindingsAndEnabledStateAcrossGameplayAndUi()
        {
            var owner = new GameObject("Global input owner");
            owner.SetActive(false);
            try
            {
                var input = PrototypeInputBuilder.Add(owner);
                owner.SetActive(true);
                InvokeLifecycle(input, "Awake");
                InvokeLifecycle(input, "OnEnable");
                var global = (InputActionMap)typeof(PrototypeInput)
                    .GetField("_global", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(input);
                Assert.That(global.enabled, Is.True, "Global commands start alongside gameplay.");
                AssertBindings(global.FindAction("Pause", true), "<Keyboard>/escape", "<Gamepad>/start");
                AssertBindings(global.FindAction("Archives", true), "<Keyboard>/tab", "<Gamepad>/select");
                AssertBindings(global.FindAction("Interact", true), "<Keyboard>/e", "<Gamepad>/buttonWest");
                AssertBindings(global.FindAction("Mist", true), "<Keyboard>/z", "<Gamepad>/dpad/left");
                AssertBindings(global.FindAction("Sacrifice", true), "<Keyboard>/x", "<Gamepad>/dpad/right");
                AssertBindings(global.FindAction("Owned", true), "<Keyboard>/i", "<Gamepad>/dpad/up");
                AssertBindings(global.FindAction("Restart", true), "<Keyboard>/r");
                input.SwitchToUi();
                Assert.That(global.enabled, Is.True, "UI must not disable global commands.");
                Assert.That(input.AttackPressed, Is.False);
                Assert.That(input.Move, Is.EqualTo(Vector2.zero));
                input.SwitchToGameplay();
                Assert.That(global.enabled, Is.True, "Returning to gameplay keeps global commands available.");
                InvokeLifecycle(input, "OnDisable");
                Assert.That(global.enabled, Is.False, "Disabling the component disables every global action.");
                Assert.That(input.GameplayActive || input.UiActive, Is.False);
                Assert.That(input.InteractPressed || input.PausePressed || input.MistPressed, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(owner);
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
