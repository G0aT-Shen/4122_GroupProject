using System.Collections;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Whisper.Core;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class InteractionMarkerAnchorPlayModeTests
    {
        private DrownedPortCampaign _campaign;
        private Scene _scene;
        private string _profileDirectory, _oldProfile;
        private bool _oldNarrative, _oldStartMenu;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _oldProfile = NarrativeRuntimeOptions.ProfilePathOverride;
            _oldNarrative = NarrativeRuntimeOptions.Enabled;
            _oldStartMenu = NarrativeRuntimeOptions.ShowStartMenu;
            _profileDirectory = Path.Combine(Path.GetTempPath(), "WhisperMarkerTests", Guid.NewGuid().ToString("N"));
            NarrativeRuntimeOptions.Enabled = true;
            NarrativeRuntimeOptions.ShowStartMenu = false;
            NarrativeRuntimeOptions.ProfilePathOverride = Path.Combine(_profileDirectory, "progress.json");
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            yield return null;
            _scene = SceneManager.GetActiveScene();
            _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
            _campaign.StartSeededRun(20261005);
            var shop = _campaign.Graph.Nodes.First(node => node.Kind == RoomKind.Shop);
            typeof(DrownedPortCampaign).GetMethod("EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_campaign, new object[] { shop.Id });
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            try
            {
                Time.timeScale = 1;
                if (_scene.IsValid() && _scene.isLoaded)
                {
                    SceneManager.SetActiveScene(SceneManager.CreateScene("Marker cleanup"));
                    yield return SceneManager.UnloadSceneAsync(_scene);
                }
            }
            finally
            {
                NarrativeRuntimeOptions.ProfilePathOverride = _oldProfile;
                NarrativeRuntimeOptions.Enabled = _oldNarrative;
                NarrativeRuntimeOptions.ShowStartMenu = _oldStartMenu;
                if (Directory.Exists(_profileDirectory)) Directory.Delete(_profileDirectory, true);
            }
        }

        private Image SupplyArrow(CampaignInteractionMarkers markers)
        {
            var screen = (Vector2)_campaign.RoomCamera.WorldToScreenPoint(_campaign.RoomInteractionPosition) + Vector2.up * 64;
            return markers.GetComponentsInChildren<Image>()
                .Where(image => image.name == "Interaction arrow")
                .OrderBy(image => Vector2.Distance(RectTransformUtility.WorldToScreenPoint(_campaign.RoomCamera,
                    image.rectTransform.position), screen)).First();
        }

        [UnityTest]
        public IEnumerator ObjectAnchorDoesNotMoveWhenPlayerApproachesOrOverlaps()
        {
            var markers = _campaign.GetComponentInChildren<CampaignInteractionMarkers>();
            _campaign.PlayerObject.transform.position = _campaign.RoomInteractionPosition + Vector3.left * 3;
            Physics2D.SyncTransforms();
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            var arrow = SupplyArrow(markers);
            var expected = (Vector2)_campaign.RoomCamera.WorldToScreenPoint(_campaign.RoomInteractionPosition) + Vector2.up * 64;
            var farAnchor = RectTransformUtility.WorldToScreenPoint(_campaign.RoomCamera, arrow.rectTransform.position);
            Assert.That(Vector2.Distance(farAnchor, expected), Is.LessThan(1));
            _campaign.PlayerObject.transform.position = _campaign.RoomInteractionPosition;
            Physics2D.SyncTransforms();
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(arrow.gameObject.activeInHierarchy, Is.True, "Character overlap must not suppress the fixed sign.");
            Assert.That(Vector2.Distance(RectTransformUtility.WorldToScreenPoint(_campaign.RoomCamera,
                arrow.rectTransform.position), farAnchor), Is.LessThan(1), "Proximity changes emphasis without relocating the sign.");
        }

        [UnityTest]
        public IEnumerator SignsUseSceneSortingBelowTheActualCharacterGroup()
        {
            var markers = _campaign.GetComponentInChildren<CampaignInteractionMarkers>();
            var canvas = markers.GetComponent<Canvas>();
            var visual = _campaign.PlayerObject.GetComponentInChildren<CA01CharacterVisual>().GetComponent<SpriteRenderer>();
            var group = visual.GetComponentInParent<SortingGroup>();
            foreach (var offset in new[] { Vector3.zero, Vector3.up * 3, Vector3.down * 2 })
            {
                _campaign.PlayerObject.transform.position = _campaign.RoomInteractionPosition + offset;
                Physics2D.SyncTransforms();
                yield return null;
                yield return null;
                Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceCamera));
                Assert.That(canvas.worldCamera, Is.SameAs(_campaign.RoomCamera));
                Assert.That(canvas.sortingLayerID, Is.EqualTo(group != null ? group.sortingLayerID : visual.sortingLayerID));
                Assert.That(canvas.sortingOrder, Is.LessThan(group != null ? group.sortingOrder : visual.sortingOrder),
                    "The protagonist must render over the prompt at every foot depth.");
            }
        }
    }
}
