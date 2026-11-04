using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Whisper.Presentation
{
    /// <summary>Connects pointer/native focus to a host's existing explicit navigation index.</summary>
    [DisallowMultipleComponent]
    public sealed class CanvasPanelFocusRelay : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, ISelectHandler
    {
        private Selectable _control;
        private Action _focus;
        public static void Bind(Selectable control, Action focus)
        {
            if (control == null) return;
            var relay = control.GetComponent<CanvasPanelFocusRelay>();
            if (relay == null) relay = control.gameObject.AddComponent<CanvasPanelFocusRelay>();
            relay._control = control;
            relay._focus = focus;
        }
        private void Focus()
        {
            if (_control != null && _control.IsActive() && _control.IsInteractable()) _focus?.Invoke();
        }
        public void OnPointerEnter(PointerEventData eventData) => Focus();
        public void OnPointerDown(PointerEventData eventData) => Focus();
        public void OnSelect(BaseEventData eventData) => Focus();
    }
}
