using UnityEngine;
using UnityEngine.InputSystem;

namespace Whisper.Presentation
{
    /// <summary>Controls are confined to the dedicated asset review scene.</summary>
    public sealed class CA01AnimationPreview : MonoBehaviour
    {
        public CA01CharacterVisual character;
        private Vector2 _facing = Vector2.down;
        private string _action = "Idle";
        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || character == null) return;
            var direction = new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0),
                (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
            if (direction.sqrMagnitude > 0) _facing = direction.normalized;
            character.SetLocomotion(_facing, direction.sqrMagnitude > 0 ? (kb.leftShiftKey.isPressed ? 7f : 3f) : 0f);
            character.GetComponent<CA01VideoMotionTrial>()?.SetPreviewFacing(_facing);
            if (kb.jKey.wasPressedThisFrame) { character.PlayAttack(); _action = "Attack 1"; }
            if (kb.kKey.wasPressedThisFrame) { character.PlayAttack(1); _action = "Attack 2"; }
            if (kb.lKey.wasPressedThisFrame) { character.PlayAttack(2); _action = "Attack 3"; }
            if (kb.spaceKey.wasPressedThisFrame) { character.PlayDash(); _action = "Dash"; }
            if (kb.hKey.wasPressedThisFrame) { character.PlayHit(); _action = "Hit"; }
            if (kb.xKey.wasPressedThisFrame) { character.PlayDeath(); _action = "Death"; }
            if (kb.eKey.wasPressedThisFrame) { character.PlayInteract(); _action = "Interact"; }
            if (kb.rKey.wasPressedThisFrame) { character.ResetPreview(); _action = "Idle"; }
        }
        private void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(14, Screen.height / 45) };
            style.normal.textColor = new Color(0.85f, 0.76f, 0.58f);
            GUI.Label(new Rect(24, 18, Screen.width - 48, 50), "CA-01 / THE HUSHED — " + _action, style);
            GUI.Label(new Rect(24, Screen.height - 86, Screen.width - 48, 75),
                "WASD: face / walk   Shift: run   J K L: attacks   Space: dash\nH: hit   X: death   E: interact   R: reset", style);
        }
    }
}
