using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Whisper.Core;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Editor
{
    public static class Pseudo3DTechPrototypeBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Pseudo3DTechPrototype.unity";

        [MenuItem("Whisper/Build Pseudo 3D Tech Prototype")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Pseudo3DTechPrototype";
            Pseudo3DRoomBuilder.Build("Pseudo 3D Validation Room");
            var player = CreatePlayerProxy();
            CreateDepthActors();
            CreateCamera();
            CreateGlobalLight();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = player;
            Debug.Log($"Built pseudo 3D technical prototype at {ScenePath}");
        }

        private static GameObject CreatePlayerProxy()
        {
            var player = Pseudo3DRoomBuilder.CreateVisual(null, "Player Y-Sort Proxy", new Vector2(0f, -0.65f),
                new Vector2(0.72f, 1.08f), new Color(0.86f, 0.81f, 0.68f), 0);
            player.tag = "Player";
            var collider = player.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(0.72f, 1.02f);
            collider.offset = new Vector2(0f, 0.03f);
            var body = player.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            player.AddComponent<Health>();
            PrototypeInputBuilder.Add(player);
            player.AddComponent<PlayerController>();
            Pseudo3DRoomBuilder.AddYSort(player, -0.54f);
            return player;
        }

        private static void CreateDepthActors()
        {
            var rear = Pseudo3DRoomBuilder.CreateVisual(null, "Rear Y-Sort Actor", new Vector2(-1.6f, 2.2f),
                new Vector2(0.78f, 1.2f), new Color(0.64f, 0.25f, 0.34f), 0);
            Pseudo3DRoomBuilder.AddYSort(rear, -0.6f);

            var front = Pseudo3DRoomBuilder.CreateVisual(null, "Front Y-Sort Actor", new Vector2(1.6f, -2.2f),
                new Vector2(0.78f, 1.2f), new Color(0.84f, 0.63f, 0.28f), 0);
            Pseudo3DRoomBuilder.AddYSort(front, -0.6f);
        }

        private static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0.25f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.045f, 0.055f, 0.075f);
            cameraObject.AddComponent<AudioListener>();
        }

        private static void CreateGlobalLight()
        {
            var lightObject = new GameObject("Global Light 2D");
            var light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 0.82f;
            light.color = new Color(0.72f, 0.75f, 0.82f);
        }
    }
}
