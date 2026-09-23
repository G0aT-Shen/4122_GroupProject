using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Whisper.Presentation;

namespace Whisper.Editor
{
    public static class Pseudo3DRoomBuilder
    {
        public static GameObject Build(string rootName = "Pseudo 3D Room")
        {
            var root = new GameObject(rootName);

            CreateVisual(root.transform, "Diamond Floor", Vector2.zero, new Vector2(17f, 9f),
                new Color(0.10f, 0.14f, 0.20f), -100, PrototypeVisual.VisualShape.Diamond);
            CreateVisual(root.transform, "Floor Inlay", new Vector2(0f, 0.05f), new Vector2(14.4f, 7.25f),
                new Color(0.19f, 0.24f, 0.28f), -99, PrototypeVisual.VisualShape.Diamond);
            CreateVisual(root.transform, "Floor Shrine", new Vector2(0f, 0.15f), new Vector2(4.4f, 2.2f),
                new Color(0.27f, 0.25f, 0.25f), -98, PrototypeVisual.VisualShape.Diamond);

            CreateAngledWall(root.transform, "Rear Wall West", new Vector2(-4.15f, 2.25f), 9.1f, 28f);
            CreateAngledWall(root.transform, "Rear Wall East", new Vector2(4.15f, 2.25f), 9.1f, -28f);
            CreateVisual(root.transform, "Rear Crown", new Vector2(0f, 4.45f), new Vector2(1.25f, 1.9f),
                new Color(0.33f, 0.22f, 0.29f), 450, PrototypeVisual.VisualShape.Diamond);

            CreateTallProp(root.transform, "West Pillar", new Vector2(-4.35f, 1.1f),
                new Color(0.32f, 0.38f, 0.43f), false);
            CreateTallProp(root.transform, "East Pillar", new Vector2(4.35f, 1.1f),
                new Color(0.32f, 0.38f, 0.43f), false);
            CreateTallProp(root.transform, "West Foreground Pillar", new Vector2(-5.15f, -2.1f),
                new Color(0.28f, 0.34f, 0.39f), true);
            CreateTallProp(root.transform, "East Foreground Pillar", new Vector2(5.15f, -2.1f),
                new Color(0.28f, 0.34f, 0.39f), true);

            CreateVisual(root.transform, "Depth Marker Back", new Vector2(0f, 2.55f), new Vector2(1.15f, 0.58f),
                new Color(0.54f, 0.25f, 0.32f), 0, PrototypeVisual.VisualShape.Diamond);
            var marker = CreateVisual(root.transform, "Depth Marker Front", new Vector2(0f, -2.55f),
                new Vector2(1.15f, 0.58f), new Color(0.87f, 0.68f, 0.34f), 0,
                PrototypeVisual.VisualShape.Diamond);
            AddYSort(marker, 0f, 1000, 100f);

            var boundary = new GameObject("Room Boundary");
            boundary.transform.SetParent(root.transform, false);
            var edge = boundary.AddComponent<EdgeCollider2D>();
            edge.points = new[]
            {
                new Vector2(-8.05f, 0f),
                new Vector2(0f, 4.3f),
                new Vector2(8.05f, 0f),
                new Vector2(0f, -4.3f),
                new Vector2(-8.05f, 0f)
            };

            return root;
        }

        public static GameObject CreateVisual(
            Transform parent,
            string name,
            Vector2 position,
            Vector2 scale,
            Color color,
            int sortingOrder,
            PrototypeVisual.VisualShape shape = PrototypeVisual.VisualShape.Square,
            float rotation = 0f)
        {
            var gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.position = position;
            gameObject.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            gameObject.transform.rotation = Quaternion.Euler(0f, 0f, rotation);
            gameObject.AddComponent<SpriteRenderer>();
            var visual = gameObject.AddComponent<PrototypeVisual>();
            SetColor(visual, "color", color);
            SetInt(visual, "sortingOrder", sortingOrder);
            SetEnum(visual, "shape", (int)shape);
            return gameObject;
        }

        public static YSortRenderer AddYSort(
            GameObject gameObject,
            float footOffsetY,
            int baseOrder = 1000,
            float ordersPerWorldUnit = 100f)
        {
            if (gameObject.GetComponent<SortingGroup>() == null)
            {
                gameObject.AddComponent<SortingGroup>();
            }

            var sorter = gameObject.AddComponent<YSortRenderer>();
            SetFloat(sorter, "footOffsetY", footOffsetY);
            SetInt(sorter, "baseOrder", baseOrder);
            SetFloat(sorter, "ordersPerWorldUnit", ordersPerWorldUnit);
            return sorter;
        }

        private static void CreateAngledWall(Transform parent, string name, Vector2 position, float length, float rotation)
        {
            CreateVisual(parent, name, position, new Vector2(length, 0.72f),
                new Color(0.23f, 0.28f, 0.34f), 350, PrototypeVisual.VisualShape.Square, rotation);
            CreateVisual(parent, $"{name} Highlight", position + Vector2.up * 0.26f, new Vector2(length, 0.10f),
                new Color(0.53f, 0.45f, 0.43f), 351, PrototypeVisual.VisualShape.Square, rotation);
        }

        private static void CreateTallProp(
            Transform parent,
            string name,
            Vector2 footPosition,
            Color color,
            bool fadesWhenOccluding)
        {
            var collisionBase = CreateVisual(parent, $"{name} Collision Base", footPosition,
                new Vector2(1.35f, 0.64f), new Color(0.16f, 0.18f, 0.21f), 0,
                PrototypeVisual.VisualShape.Diamond);
            collisionBase.AddComponent<CircleCollider2D>().radius = 0.43f;
            AddYSort(collisionBase, 0f, 1000, 100f);

            const float height = 2.8f;
            var body = CreateVisual(parent, $"{name} Foreground Art", footPosition + Vector2.up * (height * 0.5f),
                new Vector2(1.15f, height), color, 0);
            AddYSort(body, -height * 0.5f, 1000, 100f);

            var cap = CreateVisual(body.transform, $"{name} Cap", new Vector2(body.transform.position.x, body.transform.position.y + 0.98f),
                new Vector2(1.42f, 0.62f), new Color(color.r + 0.10f, color.g + 0.08f, color.b + 0.07f),
                1, PrototypeVisual.VisualShape.Diamond);
            cap.transform.localScale = new Vector3(1.23f, 0.22f, 1f);

            if (!fadesWhenOccluding)
            {
                return;
            }

            var trigger = body.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.offset = new Vector2(0f, -0.43f);
            trigger.size = new Vector2(1.35f, 0.32f);
            var occluder = body.AddComponent<ForegroundOccluder2D>();
            occluder.Configure(1f, 0.30f, 6f);
        }

        private static void SetInt(Object target, string propertyName, int value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string propertyName, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetColor(Object target, string propertyName, Color value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).colorValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnum(Object target, string propertyName, int value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).enumValueIndex = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
