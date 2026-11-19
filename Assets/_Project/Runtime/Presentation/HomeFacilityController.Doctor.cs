using System;
using System.Collections;
using UnityEngine;

namespace Whisper.Presentation
{
    public sealed partial class HomeFacilityController
    {
        private const int DoctorFrameCount = 121;
        private const float DoctorFramesPerSecond = 30;
        private Sprite[] _doctorFrames;
        private SpriteRenderer _animatedDoctor;
        private Sprite _doctorRestSprite;
        private HomeWhitebox _doctorHome;
        private Coroutine _doctorRoutine;
        private GameObject _doctorHint;
        private int _doctorFinishedFrame = -1;
        public bool DoctorAnimationPlaying { get; private set; }

        private bool DoctorContextValid => isActiveAndEnabled && _bridge != null && _bridge.isActiveAndEnabled &&
            _bridge.InHome && _bridge.Home != null && _bridge.Home == _doctorHome && !_bridge.Travelling &&
            _animatedDoctor != null && _animatedDoctor.gameObject.activeInHierarchy &&
            _bridge.Campaign != null && !_bridge.Campaign.PlayerHealth.IsDead;

        /// <summary>The durable clinic mutation has already succeeded. Playback never writes progress.</summary>
        private bool PlayDoctorAnimation()
        {
            if (!isActiveAndEnabled || _bridge == null || !_bridge.InHome || _bridge.Travelling ||
                _bridge.Home?.Doctor == null || _bridge.Campaign.PlayerHealth.IsDead) return false;
            if (_doctorFrames == null)
            {
                _doctorFrames = Resources.LoadAll<Sprite>("Home/DoctorAssembly");
                Array.Sort(_doctorFrames, (a, b) => string.CompareOrdinal(a.name, b.name));
            }
            if (_doctorFrames.Length != DoctorFrameCount) return false;
            for (var i = 0; i < DoctorFrameCount; i++)
                if (_doctorFrames[i] == null || _doctorFrames[i].name != "doctor_" + i.ToString("D4")) return false;
            _animatedDoctor = _bridge.Home.Doctor.GetComponent<SpriteRenderer>();
            if (_animatedDoctor == null) return false;
            _doctorHome = _bridge.Home;
            _doctorRestSprite = _animatedDoctor.sprite;
            DoctorAnimationPlaying = true;
            _dirty = false;
            EndNpcVoice();
            _clinic.Close();
            if (_doctorHint == null)
            {
                var hint = CanvasUi.Image("DoctorCalibration", transform, new Color(.04f, .07f, .09f, .9f));
                CanvasUi.Place(hint.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-250, 28), new Vector2(250, 104));
                var label = CanvasUi.Text("CalibrationStatus", hint.transform, "骸正在校准义体", 24, CanvasUi.Paper);
                CanvasUi.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(20, 12), new Vector2(-210, -12));
                var skip = CanvasUi.Button("SkipCalibration", hint.transform, "跳过 · Esc / B", SkipDoctorAnimation);
                CanvasUi.Place((RectTransform)skip.transform, new Vector2(1, 0), Vector2.one, new Vector2(-205, 12), new Vector2(-12, -12));
                _doctorHint = hint.gameObject;
            }
            _doctorHint.SetActive(true);
            _animatedDoctor.sprite = _doctorFrames[0];
            _bridge.Campaign.ConsumePresentationInput();
            MenuChanged?.Invoke();
            _doctorRoutine = StartCoroutine(AnimateDoctor());
            return true;
        }

        private IEnumerator AnimateDoctor()
        {
            // Clinic menus pause gameplay; authored frames advance on the unscaled clock.
            var elapsed = 0f;
            while (elapsed < DoctorFrameCount / DoctorFramesPerSecond)
            {
                if (!DoctorContextValid) { _doctorRoutine = null; Close(); yield break; }
                _animatedDoctor.sprite = _doctorFrames[Mathf.Min(DoctorFrameCount - 1, (int)(elapsed * DoctorFramesPerSecond))];
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            _doctorRoutine = null;
            FinishDoctorAnimation();
        }

        public void SkipDoctorAnimation()
        {
            if (!DoctorAnimationPlaying) return;
            if (_doctorRoutine != null) StopCoroutine(_doctorRoutine);
            _doctorRoutine = null;
            FinishDoctorAnimation();
        }

        private void FinishDoctorAnimation()
        {
            if (!DoctorContextValid) { Close(); return; }
            RestoreDoctor();
            Render(true);
            _doctorFinishedFrame = Time.frameCount;
            _openedFrame = Time.frameCount;
            _confirmReleased = false;
            _nextCommandTime = Time.unscaledTime + .18f;
            _bridge.Campaign.ConsumePresentationInput();
            MenuChanged?.Invoke();
        }

        private void CancelDoctorAnimation()
        {
            if (_doctorRoutine != null) StopCoroutine(_doctorRoutine);
            _doctorRoutine = null;
            RestoreDoctor();
        }

        private void RestoreDoctor()
        {
            if (_animatedDoctor != null) _animatedDoctor.sprite = _doctorRestSprite;
            _animatedDoctor = null;
            _doctorRestSprite = null;
            _doctorHome = null;
            DoctorAnimationPlaying = false;
            if (_doctorHint != null) _doctorHint.SetActive(false);
        }
    }
}
