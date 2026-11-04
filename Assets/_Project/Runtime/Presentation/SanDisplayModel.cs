using System;
using Whisper.Core;

namespace Whisper.Presentation
{
    public sealed class SanDisplayModel : IDisposable
    {
        private readonly SanState _san;

        public event Action Changed;
        public event Action<SanChange> DetailedChanged;

        public int Current { get; private set; }
        public int Maximum { get; private set; }
        public float Percent => Maximum > 0 ? 100f * Current / Maximum : 0f;

        public SanDisplayModel(SanState san)
        {
            _san = san ?? throw new ArgumentNullException(nameof(san));
            _san.SanChanged += OnSanChanged;
            Current = san.Current;
            Maximum = san.Maximum;
        }

        public void Dispose()
        {
            _san.SanChanged -= OnSanChanged;
        }

        private void OnSanChanged(SanChange change)
        {
            Current = change.Current;
            Maximum = change.Maximum;
            Changed?.Invoke();
            DetailedChanged?.Invoke(change);
        }
    }
}
