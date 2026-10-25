using NUnit.Framework;
using Whisper.Narrative;

namespace Whisper.Tests.PlayMode
{
    /// <summary>
    /// Existing combat, artwork and UI fixtures exercise the original immediate-run entry.
    /// Narrative fixtures opt in with disposable profile paths before loading a scene.
    /// </summary>
    [SetUpFixture]
    public sealed class NarrativeBaselineIsolation
    {
        private bool _previousEnabled, _previousShowStartMenu;
        private string _previousPath;

        [OneTimeSetUp]
        public void KeepExistingFixturesIndependentOfPlayerProgress()
        {
            _previousEnabled = NarrativeRuntimeOptions.Enabled;
            _previousShowStartMenu = NarrativeRuntimeOptions.ShowStartMenu;
            NarrativeRuntimeOptions.ShowStartMenu = false;
            _previousPath = NarrativeRuntimeOptions.ProfilePathOverride;
            NarrativeRuntimeOptions.Enabled = false;
            NarrativeRuntimeOptions.ProfilePathOverride = null;
        }

        [OneTimeTearDown]
        public void RestoreRuntimeDefaults()
        {
            NarrativeRuntimeOptions.Enabled = _previousEnabled;
            NarrativeRuntimeOptions.ShowStartMenu = _previousShowStartMenu;
            NarrativeRuntimeOptions.ProfilePathOverride = _previousPath;
        }
    }
}
