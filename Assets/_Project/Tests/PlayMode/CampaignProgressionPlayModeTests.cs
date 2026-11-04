using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Whisper.Core;
using Whisper.Levels;
using Whisper.Presentation;
using TMPro;

namespace Whisper.Tests.PlayMode
{
    public sealed class CampaignProgressionPlayModeTests
    {
        private DrownedPortCampaign _campaign;
        private Scene _scene;
        private GameObject _probe;
        private static readonly MethodInfo EnterRoom = typeof(DrownedPortCampaign).GetMethod("EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo Interact = typeof(DrownedPortCampaign).GetMethod("TryRewardInteraction", BindingFlags.Instance | BindingFlags.NonPublic);

        [UnitySetUp]
        public IEnumerator Setup()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity", LoadSceneMode.Single);
            yield return null;
            _scene = SceneManager.GetActiveScene();
            _campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            Time.timeScale = 1;
            if (_probe != null) Object.Destroy(_probe);
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Progression cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            Time.timeScale = 1;
        }

        private void Claim()
        {
            var offer = BlessingFlowTestSupport.OpenReward(_campaign);
            Assert.That(offer, Is.Not.Null);
            var cheapest = offer.Candidates.Select((card, index) => new { card.SelectionSanCost, index })
                .OrderBy(entry => entry.SelectionSanCost).First().index;
            Assert.That(_campaign.TryChooseBlessing(cheapest), Is.True);
        }

        private void AtInteraction()
        {
            _campaign.PlayerObject.transform.position = _campaign.RoomInteractionPosition;
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator LegacyCombatRewardUsesAFixedReachablePointWhenItsMetadataHasNoRewardMarker()
        {
            _campaign.StartSeededRun(1);
            Claim();
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo("room-01"), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            var arrival = _campaign.PlayerObject.transform.position;
            var interaction = _campaign.RoomInteractionPosition;
            Assert.That(interaction, Is.EqualTo(arrival), "The authored arrival is the fallback for this legacy room.");
            _campaign.DebugDefeatEncounter();
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            Assert.That(_campaign.Blessings.PendingOffer, Is.Null, "Clearing the last wave places a gift before opening its screen.");
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            _campaign.Blessings.CancelPending();
            _campaign.PlayerObject.transform.position = arrival + Vector3.right * 5;
            Assert.That(_campaign.RoomInteractionPosition, Is.EqualTo(interaction));
            Assert.That(_campaign.RoomCluePosition, Is.EqualTo(interaction));
            Assert.That((bool)Interact.Invoke(_campaign, null), Is.False, "A remote E press must not reopen the reward.");
            AtInteraction();
            Assert.That((bool)Interact.Invoke(_campaign, null), Is.True);
            Assert.That(_campaign.BlessingChoiceOpen, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LowSanContinuedExplorationKeepsOneRecoveryUntilBossCommit()
        {
            _campaign.StartSeededRun(1);
            _campaign.DebugPrepareBossBoundary(9);
            Assert.That(_campaign.BossChoiceVisible, Is.False, "An unused forward rest room remains the first recovery option.");
            Assert.That(_campaign.TryTravelTo("room-04"), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            AtInteraction();
            Assert.That((bool)Interact.Invoke(_campaign, null), Is.True);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(39));
            var recoveries = 0;
            _campaign.PlayerSan.SanChanged += change => { if (change.Source == SanSource.FallbackRecovery) recoveries++; };
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.BossChoiceVisible, Is.True);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(39));
            _campaign.CancelRoomChoice();
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(recoveries, Is.Zero);
            Assert.That(_campaign.TryTravelTo("room-05"), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            new SanTransactions(_campaign.PlayerSan).EnemyHit(false);
            _campaign.DebugDefeatEncounter();
            Claim();
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo("room-06"), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            Assert.That(_campaign.OpenBlessingReward(), Is.True);
            Claim();
            Assert.That(_campaign.PlayerSan.Current, Is.LessThan(40));
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.RoomChoices, Is.EqualTo(new[] { RoomGraph.BossId }), "The final room must retain its guaranteed exit.");
            Assert.That(recoveries, Is.Zero, "Exploring or opening reward panels must not spend recovery.");
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(40));
            Assert.That(recoveries, Is.EqualTo(1));
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.False);
            Assert.That(recoveries, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ShopConsumesEarnedCoinsOnceAndCancellationOrInsufficientFundsCostsNothing()
        {
            _campaign.StartSeededRun(20261005);
            Claim();
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo("room-01"), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            _campaign.DebugDefeatEncounter();
            Claim();
            Assert.That(_campaign.RunCoins, Is.EqualTo(3));
            var shop = _campaign.Graph.Nodes.First(node => node.Kind == RoomKind.Shop).Id;
            EnterRoom.Invoke(_campaign, new object[] { shop });
            _campaign.PlayerHealth.Initialize(100);
            _campaign.PlayerHealth.ApplyDamage(40);
            var before = _campaign.PlayerHealth.Current;
            AtInteraction();
            Assert.That(_campaign.OpenRoomSupply(), Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            _campaign.CancelSupply();
            Assert.That(_campaign.RunCoins, Is.EqualTo(3));
            Assert.That(_campaign.RoomCleared, Is.False);
            Assert.That(_campaign.OpenRoomSupply(), Is.True);
            Assert.That(_campaign.TryChooseSupply("medicine"), Is.True);
            Assert.That(_campaign.RunCoins, Is.Zero);
            Assert.That(_campaign.PlayerHealth.Current, Is.EqualTo(Mathf.Min(100, before + 12)));
            Assert.That(_campaign.RoomCleared, Is.True);
            Assert.That(_campaign.TryChooseSupply("medicine"), Is.False);
            Assert.That(_campaign.OpenRoomSupply(), Is.False);

            _campaign.StartSeededRun(20261005);
            EnterRoom.Invoke(_campaign, new object[] { shop });
            AtInteraction();
            Assert.That(_campaign.OpenRoomSupply(), Is.True);
            Assert.That(_campaign.TryChooseSupply("medicine"), Is.False);
            Assert.That(_campaign.RunCoins, Is.Zero);
            Assert.That(_campaign.RoomCleared, Is.False);
            Assert.That(_campaign.TryChooseSupply("leave"), Is.True, "An unaffordable store must still permit progression.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ChestRiskAndSafeRewardAreMutuallyExclusiveAndPriceIsNeverClampedAway()
        {
            _campaign.StartSeededRun(1);
            EnterRoom.Invoke(_campaign, new object[] { "room-02" });
            _campaign.PlayerSan.Initialize(100, 5);
            AtInteraction();
            Assert.That(_campaign.OpenRoomSupply(), Is.True);
            Assert.That(_campaign.TryChooseSupply("relic"), Is.False);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(5));
            Assert.That(_campaign.RunCoins, Is.Zero);
            _campaign.CancelSupply();
            _campaign.PlayerSan.Initialize(100, 50);
            Assert.That(_campaign.OpenRoomSupply(), Is.True);
            var health = _campaign.PlayerHealth.Current;
            Assert.That(_campaign.TryChooseSupply("relic"), Is.True);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(44));
            Assert.That(_campaign.RunCoins, Is.EqualTo(6));
            Assert.That(_campaign.PlayerHealth.Current, Is.EqualTo(health));
            Assert.That(_campaign.TryChooseSupply("bandage"), Is.False);
            Assert.That(_campaign.OpenRoomSupply(), Is.False);
            Assert.That(_campaign.RoomCleared, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MarkersExposeCourtyardAndSupplyInteractionThenHideForTheModal()
        {
            _campaign.StartSeededRun(1);
            _campaign.Blessings.CancelPending();
            yield return null;
            var markers = _campaign.GetComponentInChildren<CampaignInteractionMarkers>();
            Assert.That(markers, Is.Not.Null);
            Assert.That(markers.TrackedCount, Is.EqualTo(5), "All five authored courtyard interaction points need discoverable signs.");
            Assert.That(markers.GetComponentsInChildren<TextMeshProUGUI>(true), Is.Empty,
                "World interaction points use graphics instead of floating text cards.");
            Assert.That(markers.GetComponent<UnityEngine.UI.GraphicRaycaster>(), Is.Null);
            Assert.That(markers.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
            _campaign.StartSeededRun(20261005);
            var shop = _campaign.Graph.Nodes.First(node => node.Kind == RoomKind.Shop).Id;
            EnterRoom.Invoke(_campaign, new object[] { shop });
            AtInteraction();
            yield return null;
            yield return null;
            Assert.That(markers.VisibleCount, Is.GreaterThan(0));
            var supplyScreen = (Vector2)_campaign.RoomCamera.WorldToScreenPoint(_campaign.RoomInteractionPosition);
            var arrow = markers.GetComponentsInChildren<UnityEngine.UI.Image>()
                .Where(image => image.sprite != null && image.rectTransform.rect.height > 25)
                .OrderBy(image => Vector2.Distance(RectTransformUtility.WorldToScreenPoint(_campaign.RoomCamera, image.rectTransform.position), supplyScreen)).First();
            Assert.That(Vector2.Distance(RectTransformUtility.WorldToScreenPoint(_campaign.RoomCamera, arrow.rectTransform.position), supplyScreen), Is.LessThan(140),
                "A visible graphic needs to identify the actual shop interaction point.");
            Assert.That(arrow.raycastTarget, Is.False);
            var nearSize = arrow.rectTransform.rect.size;
            var nearBrightness = arrow.color.grayscale;
            var glints = arrow.transform.parent.GetComponentsInChildren<UnityEngine.UI.Image>(true)
                .Where(image => image != arrow).ToArray();
            Assert.That(glints.Any(image => image.gameObject.activeInHierarchy && image.sprite != null), Is.True,
                "An available interaction gets a local glint when the player approaches.");
            _campaign.PlayerObject.transform.position = _campaign.RoomInteractionPosition + Vector3.up * 3;
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            yield return null;
            yield return null;
            Assert.That(arrow.gameObject.activeInHierarchy, Is.True, "The shop remains discoverable outside interaction range.");
            Assert.That(arrow.rectTransform.rect.width, Is.LessThan(nearSize.x));
            Assert.That(arrow.rectTransform.rect.height, Is.LessThan(nearSize.y));
            Assert.That(arrow.color.grayscale, Is.LessThan(nearBrightness));
            Assert.That(glints.Any(image => image.gameObject.activeInHierarchy), Is.False,
                "The proximity accent must switch off after leaving interaction range.");
            AtInteraction();
            Assert.That(_campaign.OpenRoomSupply(), Is.True);
            yield return null;
            Assert.That(markers.VisibleCount, Is.Zero, "World prompts must yield while the transaction owns input.");
            _campaign.CancelSupply();
            yield return null;
            Assert.That(markers.VisibleCount, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator ShopAndRestArtworkStayOpaqueWhenTheirPixelsCoverThePlayer()
        {
            _campaign.StartSeededRun(20261005);
            _probe = new GameObject("Coverage probe");
            foreach (var kind in new[] { RoomKind.Shop, RoomKind.Rest })
            {
                EnterRoom.Invoke(_campaign, new object[] { _campaign.Graph.Nodes.First(node => node.Kind == kind).Id });
                var parts = _campaign.CurrentRoomObject.GetComponentsInChildren<EntranceLayerOccluder>();
                Assert.That(parts, Is.Not.Empty);
                foreach (var part in parts)
                {
                    Assert.That(part.FadeEnabled, Is.False, part.name);
                    CoverWithProbe(part);
                    Assert.That(part.CoversPlayer(), Is.True, part.name + " must be genuinely covered in this regression");
                    yield return null;
                    Assert.That(part.GetComponent<SpriteRenderer>().color.a, Is.EqualTo(1).Within(.001f), part.name);
                }
            }
        }

        private void CoverWithProbe(EntranceLayerOccluder part)
        {
            var renderer = part.GetComponent<SpriteRenderer>();
            var sprite = renderer.sprite;
            var rect = sprite.rect;
            for (var y = 0; y < (int)rect.height; y++)
                for (var x = 0; x < (int)rect.width; x++)
                {
                    if (sprite.texture.GetPixel((int)rect.x + x, (int)rect.y + y).a < .8f) continue;
                    var local = new Vector3((x + .5f - sprite.pivot.x) / sprite.pixelsPerUnit,
                        (y + .5f - sprite.pivot.y) / sprite.pixelsPerUnit, 0);
                    _probe.transform.position = renderer.transform.TransformPoint(local) - Vector3.up * 1.4f;
                    part.Configure(0, true);
                    part.BindPlayer(_probe.transform);
                    return;
                }
            Assert.Fail(part.name + " has no opaque artwork pixel to cover.");
        }
    }
}
