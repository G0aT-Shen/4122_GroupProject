using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Editor
{
    public static class Week2CombatRoomBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Week2CombatRoom.unity";
        public const string UxmlPath = "Assets/_Project/UI/Hud/Week2CombatHud.uxml";

        [MenuItem("Whisper/Build Week 2 Combat Room")]
        public static void Build()
        {
            CA01LibreSpriteBuilder.Build();
            CombatUpgradeBuilder.EnsureAssets();
            Week1PrototypeBuilder.BuildScene(ScenePath, "Week2CombatRoom", Configure);
        }

        private static void Configure(GameObject roomTemplate, Health player, Health enemy)
        {
            CA01LibreSpriteBuilder.ConfigurePlayer(player.gameObject);
            CombatUpgradeBuilder.ConfigurePlayer(player.gameObject);
            var camera = Camera.main;
            camera.orthographicSize = 5.625f;
            var pixelCamera = camera.gameObject.AddComponent<PixelPerfectCamera>();
            pixelCamera.assetsPPU = 48;
            pixelCamera.refResolutionX = 960;
            pixelCamera.refResolutionY = 540;
            pixelCamera.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            var cameraData = new SerializedObject(pixelCamera);
            cameraData.FindProperty("m_FilterMode").enumValueIndex = 1;
            cameraData.ApplyModifiedPropertiesWithoutUndo();
            SetInt(player, "maxHealth", 20);
            SetFloat(enemy.GetComponent<EnemyChaser>(), "moveSpeed", 1.5f);
            SetFloat(enemy.GetComponent<ContactDamage>(), "damageInterval", 1.5f);
            roomTemplate.name = "Combat Room Template";
            roomTemplate.SetActive(false);
            enemy.gameObject.name = "Drowned Template";
            enemy.gameObject.SetActive(false);

            var owner = new GameObject("Combat Room Flow");
            var flow = owner.AddComponent<CombatRoomFlow>();
            var serialized = new SerializedObject(flow);
            SetObject(serialized, "roomTemplate", roomTemplate);
            SetObject(serialized, "enemyTemplate", enemy.gameObject);
            SetObject(serialized, "playerHealth", player);
            SetObject(serialized, "playerSan", player.GetComponent<SanState>());
            SetObject(serialized, "playerController", player.GetComponent<PlayerController>());
            SetObject(serialized, "playerAttack", player.GetComponent<PlayerAttack>());
            SetObject(serialized, "playerInput", player.GetComponent<PrototypeInput>());
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PrototypeHudBuilder.PanelPath);
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            if (panel == null || tree == null)
            {
                throw new InvalidOperationException("Week 2 combat room needs the shared panel and HUD UXML.");
            }

            var document = owner.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = tree;

            var hud = owner.AddComponent<Week2CombatHudController>();
            serialized = new SerializedObject(hud);
            SetObject(serialized, "flow", flow);
            SetObject(serialized, "playerHealth", player);
            SetObject(serialized, "playerSan", player.GetComponent<SanState>());
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObject(SerializedObject serialized, string propertyName, UnityEngine.Object value)
        {
            serialized.FindProperty(propertyName).objectReferenceValue = value;
        }

        private static void SetInt(UnityEngine.Object target, string propertyName, int value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(UnityEngine.Object target, string propertyName, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
