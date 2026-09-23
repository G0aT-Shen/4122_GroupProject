using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Whisper.Core;
using Whisper.Presentation;
using Whisper.Prototype;

namespace Whisper.Editor
{
    public static class PrototypeHudBuilder
    {
        public const string PanelPath = "Assets/_Project/UI/PanelSettings.asset";
        public const string UxmlPath = "Assets/_Project/UI/Hud/PrototypeHud.uxml";
        private const string ThemePath = "Assets/_Project/UI/Shared/Theme.tss";

        public static void Add(GameObject owner, PrototypeSession session, SanState san)
        {
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, PanelPath);
            }

            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (theme == null)
            {
                throw new InvalidOperationException($"Missing prototype UI theme: {ThemePath}");
            }

            panel.themeStyleSheet = theme;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1600, 900);
            EditorUtility.SetDirty(panel);

            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            if (tree == null)
            {
                throw new InvalidOperationException($"Missing prototype HUD UXML: {UxmlPath}");
            }

            var document = owner.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = tree;

            var controller = owner.AddComponent<PrototypeHudController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("session").objectReferenceValue = session;
            serialized.FindProperty("playerSan").objectReferenceValue = san;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
