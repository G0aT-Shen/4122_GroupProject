using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Whisper.Player;

namespace Whisper.Editor
{
    public static class PrototypeInputBuilder
    {
        public const string AssetPath = "Assets/_Project/Input/WhisperActions.inputactions";

        public static PrototypeInput Add(GameObject player)
        {
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetPath);
            if (actions == null)
            {
                throw new InvalidOperationException($"Missing input actions asset: {AssetPath}");
            }

            var input = player.AddComponent<PrototypeInput>();
            var serialized = new SerializedObject(input);
            serialized.FindProperty("actions").objectReferenceValue = actions;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return input;
        }
    }
}
