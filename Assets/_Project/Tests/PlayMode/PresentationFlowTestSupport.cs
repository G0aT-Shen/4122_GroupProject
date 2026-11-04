using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    internal static class PresentationFlowTestSupport
    {
        // Wait for production components; never advance their clocks or invoke completion hooks.
        internal static IEnumerator WaitForSettled(float timeout = 2)
        {
            yield return null; // Let the host's LateUpdate start its latest requested panel.
            float deadline = Time.realtimeSinceStartup + timeout;
            bool Busy() => Object.FindObjectsByType<CanvasPanelTransition>(FindObjectsInactive.Include,
                FindObjectsSortMode.None).Any(transition => transition.IsTransitioning);
            int settledFrames = 0;
            while (Time.realtimeSinceStartup < deadline)
            {
                settledFrames = Busy() ? 0 : settledFrames + 1;
                // A close callback can schedule its next panel in the host's following LateUpdate.
                // Observe complete frames, including that handoff and the input-release gate.
                if (settledFrames >= 3) yield break;
                yield return null;
            }
            Assert.Fail("The actual unscaled panel transitions must reach their requested terminal states.");
        }
    }
}
