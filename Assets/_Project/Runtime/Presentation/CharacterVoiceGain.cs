using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Applies the character mix gain after AudioSource's clamped volume control.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class CharacterVoiceGain : MonoBehaviour
    {
        private void OnAudioFilterRead(float[] data, int channels)
        {
            for (int i = 0; i < data.Length; i++) data[i] *= 2f;
        }
    }
}
