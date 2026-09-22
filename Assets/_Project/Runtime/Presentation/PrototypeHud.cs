using UnityEngine;
using Whisper.Prototype;

namespace Whisper.Presentation
{
    public sealed class PrototypeHud : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;

        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _centerStyle;

        private void OnGUI()
        {
            if (session == null || session.PlayerHealth == null)
            {
                return;
            }

            EnsureStyles();

            DrawRect(new Rect(18f, 18f, 350f, 112f), new Color(0.055f, 0.078f, 0.125f, 0.94f));
            GUI.Label(new Rect(34f, 28f, 320f, 24f), "WHISPER OF THE DROWNED PORT", _titleStyle);

            var health = session.PlayerHealth;
            var ratio = health.Max == 0 ? 0f : (float)health.Current / health.Max;
            DrawRect(new Rect(34f, 60f, 220f, 16f), new Color(0.08f, 0.1f, 0.14f, 1f));
            DrawRect(new Rect(34f, 60f, 220f * ratio, 16f), new Color(0.55f, 0.23f, 0.23f, 1f));
            GUI.Label(new Rect(264f, 56f, 90f, 24f), $"HP {health.Current}/{health.Max}", _bodyStyle);
            GUI.Label(new Rect(34f, 84f, 320f, 22f), "Move: WASD / Arrows    Attack: J / Left Click", _bodyStyle);
            GUI.Label(new Rect(34f, 105f, 320f, 22f), "Objective: silence the Drowned", _bodyStyle);

            if (session.State == PrototypeState.Playing)
            {
                return;
            }

            var message = session.State == PrototypeState.Victory
                ? "THE WHISPER FALLS SILENT\nPress R to restart"
                : "THE FOG CLAIMS YOU\nPress R to restart";
            DrawRect(new Rect(Screen.width * 0.5f - 220f, Screen.height * 0.5f - 70f, 440f, 140f),
                new Color(0.055f, 0.078f, 0.125f, 0.96f));
            GUI.Label(new Rect(Screen.width * 0.5f - 200f, Screen.height * 0.5f - 48f, 400f, 100f),
                message, _centerStyle);
        }

        private void EnsureStyles()
        {
            _titleStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.949f, 0.784f, 0.475f) }
            };
            _bodyStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal = { textColor = new Color(0.851f, 0.824f, 0.753f) }
            };
            _centerStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.949f, 0.784f, 0.475f) }
            };
        }

        private static void DrawRect(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
