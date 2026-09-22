using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Player;
using Whisper.Presentation;
using Whisper.Prototype;

namespace Whisper.Editor
{
    public static class Week1PrototypeBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Week1Prototype.unity";

        [MenuItem("Whisper/Build Week 1 Prototype")]
        public static void Build()
        {
            EnsureFolder("Assets/_Project/Scenes");
            var enemyLayer = EnsureLayer("Enemy");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Week1Prototype";

            CreateRoom();
            var player = CreatePlayer();
            var enemy = CreateEnemy(enemyLayer, player);
            CreateCamera(player.transform);
            CreateGlobalLight();
            CreateSession(player, enemy);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = player.gameObject;
            Debug.Log($"Built Week 1 prototype at {ScenePath}");
        }

        private static void CreateRoom()
        {
            CreateVisual("Floor", Vector2.zero, new Vector2(18f, 10f),
                new Color(0.11f, 0.15f, 0.22f), -10);

            CreateWall("Wall North", new Vector2(0f, 5f), new Vector2(18f, 0.5f));
            CreateWall("Wall South", new Vector2(0f, -5f), new Vector2(18f, 0.5f));
            CreateWall("Wall West", new Vector2(-9f, 0f), new Vector2(0.5f, 10f));
            CreateWall("Wall East", new Vector2(9f, 0f), new Vector2(0.5f, 10f));

            CreateVisual("Mist Marker A", new Vector2(-6.3f, 3.5f), new Vector2(2.4f, 0.08f),
                new Color(0.29f, 0.38f, 0.44f, 0.45f), -2);
            CreateVisual("Mist Marker B", new Vector2(5.6f, -3.2f), new Vector2(3.1f, 0.08f),
                new Color(0.29f, 0.38f, 0.44f, 0.35f), -2);
        }

        private static Health CreatePlayer()
        {
            var player = CreateVisual("Player", new Vector2(-4f, 0f), new Vector2(0.72f, 0.72f),
                new Color(0.85f, 0.82f, 0.75f), 5);
            player.tag = "Player";

            var collider = player.AddComponent<CircleCollider2D>();
            collider.radius = 0.48f;
            ConfigureDynamicBody(player.AddComponent<Rigidbody2D>());

            var health = player.AddComponent<Health>();
            SetInt(health, "maxHealth", 10);
            var controller = player.AddComponent<PlayerController>();
            var attack = player.AddComponent<PlayerAttack>();

            var indicator = CreateVisual("Facing Indicator", Vector2.zero, new Vector2(0.3f, 0.12f),
                new Color(0.95f, 0.78f, 0.48f), 6);
            indicator.transform.SetParent(player.transform, false);
            var facing = indicator.AddComponent<FacingIndicator>();
            SetObject(facing, "controller", controller);

            SetInt(attack, "enemyLayers", LayerMask.GetMask("Enemy"));
            return health;
        }

        private static Health CreateEnemy(int enemyLayer, Health player)
        {
            var enemy = CreateVisual("Drowned", new Vector2(4f, 0f), new Vector2(0.86f, 0.86f),
                new Color(0.77f, 0.19f, 0.42f), 5);
            enemy.layer = enemyLayer;

            var collider = enemy.AddComponent<CircleCollider2D>();
            collider.radius = 0.48f;
            ConfigureDynamicBody(enemy.AddComponent<Rigidbody2D>());

            var health = enemy.AddComponent<Health>();
            SetInt(health, "maxHealth", 6);
            var chaser = enemy.AddComponent<EnemyChaser>();
            SetObject(chaser, "target", player.transform);
            SetObject(chaser, "targetHealth", player);
            var contact = enemy.AddComponent<ContactDamage>();
            SetObject(contact, "targetHealth", player);
            return health;
        }

        private static void CreateCamera(Transform target)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.078f, 0.125f);
            cameraObject.AddComponent<AudioListener>();
            var follow = cameraObject.AddComponent<CameraFollow2D>();
            SetObject(follow, "target", target);
        }

        private static void CreateGlobalLight()
        {
            var lightObject = new GameObject("Global Light 2D");
            var light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 0.78f;
            light.color = new Color(0.55f, 0.66f, 0.78f);
        }

        private static void CreateSession(Health player, Health enemy)
        {
            var sessionObject = new GameObject("Prototype Session");
            var session = sessionObject.AddComponent<PrototypeSession>();
            SetObject(session, "playerHealth", player);
            SetObject(session, "enemyHealth", enemy);
            SetObject(session, "playerController", player.GetComponent<PlayerController>());
            SetObject(session, "playerAttack", player.GetComponent<PlayerAttack>());
            SetObject(session, "enemyChaser", enemy.GetComponent<EnemyChaser>());
            SetObject(session, "contactDamage", enemy.GetComponent<ContactDamage>());

            var hud = sessionObject.AddComponent<PrototypeHud>();
            SetObject(hud, "session", session);
        }

        public static GameObject CreateWall(string name, Vector2 position, Vector2 scale)
        {
            var wall = CreateVisual(name, position, scale, new Color(0.18f, 0.23f, 0.31f), 1);
            wall.AddComponent<BoxCollider2D>().size = Vector2.one;
            return wall;
        }

        private static GameObject CreateVisual(
            string name,
            Vector2 position,
            Vector2 scale,
            Color color,
            int sortingOrder)
        {
            var gameObject = new GameObject(name);
            gameObject.transform.position = position;
            gameObject.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            gameObject.AddComponent<SpriteRenderer>();
            var visual = gameObject.AddComponent<PrototypeVisual>();
            SetColor(visual, "color", color);
            SetInt(visual, "sortingOrder", sortingOrder);
            return gameObject;
        }

        private static void ConfigureDynamicBody(Rigidbody2D body)
        {
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private static int EnsureLayer(string layerName)
        {
            var existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0)
            {
                return existing;
            }

            var tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            var serialized = new SerializedObject(tagManager);
            var layers = serialized.FindProperty("layers");
            for (var index = 8; index < 32; index++)
            {
                var layer = layers.GetArrayElementAtIndex(index);
                if (!string.IsNullOrEmpty(layer.stringValue))
                {
                    continue;
                }

                layer.stringValue = layerName;
                serialized.ApplyModifiedProperties();
                return index;
            }

            throw new InvalidOperationException("No free Unity layer is available for the Enemy layer.");
        }

        private static void EnsureFolder(string path)
        {
            var parts = path.Split('/');
            var current = parts[0];
            for (var index = 1; index < parts.Length; index++)
            {
                var next = $"{current}/{parts[index]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }

                current = next;
            }
        }

        private static void EnsureBuildSettings(string scenePath)
        {
            if (EditorBuildSettings.scenes.Any(scene => scene.path == scenePath))
            {
                return;
            }

            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Concat(new[] { new EditorBuildSettingsScene(scenePath, true) })
                .ToArray();
        }

        private static void SetObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(UnityEngine.Object target, string propertyName, int value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetColor(UnityEngine.Object target, string propertyName, Color value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).colorValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
