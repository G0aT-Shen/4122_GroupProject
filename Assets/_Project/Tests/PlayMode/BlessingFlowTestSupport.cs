using System.Collections;
using NUnit.Framework;
using UnityEngine;
using Whisper.Blessings;
using Whisper.Levels;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    /// <summary>Explicit reward interaction for fixtures whose subject is downstream of the boon encounter.</summary>
    internal static class BlessingFlowTestSupport
    {
        internal static BlessingOffer OpenReward(DrownedPortCampaign campaign)
        {
            if (!campaign.BlessingChoiceOpen)
                Assert.That(campaign.OpenBlessingReward(), Is.True, "This fixture needs an available world reward.");
            Assert.That(campaign.Blessings.PendingOffer, Is.Not.Null);
            return campaign.Blessings.PendingOffer;
        }

        internal static IEnumerator ShowCandidates(DrownedPortCampaign campaign)
        {
            yield return FinishBossDialogue(campaign);
            OpenReward(campaign);
            var hud = campaign.GetComponentInChildren<CampaignHudController>();
            Assert.That(hud, Is.Not.Null);
            yield return null;
            var deadline = Time.realtimeSinceStartup + 8f;
            while (hud.BlessingDialogue && Time.realtimeSinceStartup < deadline)
            {
                // Each spoken line is a distinct confirmation, with its own input release guard.
                // Do not assume an encounter is a single page or bypass the production button.
                if (hud.BlessingView.AdvanceButton.interactable)
                    hud.BlessingView.AdvanceButton.onClick.Invoke();
                yield return null;
            }
            while (hud.BlessingTransitionBusy && Time.realtimeSinceStartup < deadline) yield return null;
            yield return null;
            Assert.That(hud.BlessingDialogue, Is.False);
            Assert.That(hud.BlessingTransitionBusy, Is.False);
            Assert.That(hud.BlessingView.IsVisible, Is.True);
        }

        internal static IEnumerator FinishBossDialogue(DrownedPortCampaign campaign)
        {
            var deadline = Time.realtimeSinceStartup + 8f;
            while (campaign.BossDialogueActive && Time.realtimeSinceStartup < deadline)
            {
                var view = campaign.Narrative?.Presenter?.BossDialogueView;
                if (view != null && view.IsVisible && view.AdvanceButton.interactable)
                    view.AdvanceButton.onClick.Invoke();
                yield return null;
            }
            Assert.That(campaign.BossDialogueActive, Is.False, "Finish the production Boss exchange before interacting with its reward.");
        }

        internal static IEnumerator AdvanceDialogueLine(CampaignHudController hud)
        {
            Assert.That(hud.BlessingDialogue, Is.True);
            var index = hud.CurrentGodDialogueIndex;
            var deadline = Time.realtimeSinceStartup + 3f;
            while (!hud.BlessingView.AdvanceButton.interactable && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(hud.BlessingView.AdvanceButton.interactable, Is.True,
                "The current conversation line must become available for manual confirmation.");
            hud.BlessingView.AdvanceButton.onClick.Invoke();
            yield return null;
            Assert.That(!hud.BlessingDialogue || hud.CurrentGodDialogueIndex == index + 1, Is.True,
                "One confirmation must advance exactly one line, or finish the last line.");
        }

        internal static IEnumerator FinishAcceptance(DrownedPortCampaign campaign)
        {
            var deadline = Time.realtimeSinceStartup + 3f;
            var hud = campaign.GetComponentInChildren<CampaignHudController>();
            while ((campaign.BlessingPresentationActive || (hud != null && hud.BlessingTransitionBusy)) &&
                   Time.realtimeSinceStartup < deadline)
            {
                if (hud != null && hud.AcquisitionDialogue && hud.BlessingView.AdvanceButton.interactable)
                    hud.BlessingView.AdvanceButton.onClick.Invoke();
                yield return null;
            }
            Assert.That(campaign.BlessingPresentationActive, Is.False, "The blessing acquisition presentation must release the world.");
        }
    }
}
