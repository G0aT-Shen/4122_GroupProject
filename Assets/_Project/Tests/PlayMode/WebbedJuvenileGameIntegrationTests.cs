using System.Collections;
using System.IO;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Levels;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class WebbedJuvenileGameIntegrationTests
    {
        private static void Set(object owner, string name, object value) => owner.GetType()
            .GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(owner, value);

        [UnityTest]
        public IEnumerator ActualRoomPlaysBothFacingsAndTheRealPlayerCanDodgeAndInterrupt()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            yield return null;
            var scene = SceneManager.GetActiveScene();
            var campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            BlessingFlowTestSupport.OpenReward(campaign);
            Assert.That(campaign.TryChooseBlessing(0), Is.True);
            Assert.That(campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(campaign.TryTravelTo(campaign.Graph.MainPath[0]), Is.True);
            yield return null;
            campaign.Narrative?.SuppressDebugProgress();
            var pilots = Object.FindObjectsByType<WebbedJuvenileAttack>(FindObjectsSortMode.None);
            Assert.That(pilots.Length, Is.EqualTo(1), "The first-wave juvenile must use its dedicated combat controller.");
            Assert.That(campaign.ActiveEnemyCount, Is.EqualTo(4));
            var pilot = pilots[0];
            Assert.That(pilot.enabled, Is.True);
            Assert.That(pilot.GetComponent<SpriteRenderer>().sprite.texture.name, Is.EqualTo("webbed"));
            foreach (var chaser in Object.FindObjectsByType<EnemyChaser>(FindObjectsSortMode.None))
                if (chaser.gameObject != pilot.gameObject) chaser.gameObject.SetActive(false);
            var player = Object.FindAnyObjectByType<PlayerController>();
            var health = player.GetComponent<Health>(); health.Initialize(100);
            var playerAttack = player.GetComponent<PlayerAttack>();
            var nav = pilot.GetComponentInParent<RoomNavigation2D>();
            var centre = (Vector2)pilot.transform.position;
            var found = false;
            var candidates = new List<Vector2>();
            for (var y = -12; y <= 12; y++)
            for (var x = -18; x <= 18; x++) candidates.Add(new Vector2(x, y));
            candidates.Sort((a,b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
            foreach (var candidate in candidates)
            {
                if (nav != null)
                {
                    if (!nav.IsWalkable(candidate, .4f) ||
                        !nav.IsWalkable(candidate + Vector2.right * 1.25f, .5f) ||
                        !nav.IsWalkable(candidate - Vector2.right * 1.25f, .5f)) continue;
                    if (!nav.HasLineOfSight(candidate, candidate + Vector2.right * 1.25f, .3f) ||
                        !nav.HasLineOfSight(candidate, candidate - Vector2.right * 1.25f, .3f)) continue;
                }
                else
                {
                    // The original plaza has collision geometry but no RoomNavigation2D.
                    if (Mathf.Abs(candidate.x) + 2*Mathf.Abs(candidate.y) > 10) continue;
                    var blocked = false;
                    foreach (var offset in new[] { -1.25f, 0, 1.25f })
                    {
                        foreach (var collider in Physics2D.OverlapCircleAll(candidate + Vector2.right*offset, .55f))
                            if (!collider.isTrigger && collider.GetComponentInParent<Health>() == null) blocked = true;
                        foreach (var hit in Physics2D.RaycastAll(candidate, offset < 0 ? Vector2.left : Vector2.right, Mathf.Abs(offset)))
                            if (!hit.collider.isTrigger && hit.collider.GetComponentInParent<Health>() == null) blocked = true;
                    }
                    if (blocked) continue;
                }
                centre = candidate; found = true; break;
            }
            Assert.That(found, Is.True, "A clear area is required for the controlled runtime sample.");
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../tmp/enemy-pilot-game-capture-20261113"));
            Directory.CreateDirectory(Path.Combine(output, "frames"));
            Directory.CreateDirectory(Path.Combine(output, "game-size-frames"));
            var gameplaySize = Camera.main.orthographicSize;
            var cameraObject = new GameObject("Pilot verification camera");
            var camera = cameraObject.AddComponent<Camera>(); camera.CopyFrom(Camera.main); camera.enabled = false;
            camera.transform.position = new Vector3(centre.x, centre.y + .65f, -10);
            camera.orthographic = true; camera.orthographicSize = 3.3f;
            var render = new RenderTexture(1280, 720, 24); render.Create(); camera.targetTexture = render;
            var pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            var previousCaptureDelta = Time.captureDeltaTime;
            var previousActive = RenderTexture.active;
            var before = health.Current;
            var damageTake = 0;
            try
            {
                Time.captureDeltaTime = 1f / 24;
                Set(pilot, "repeatDelay", 4f);
                for (var take = 0; take < 3; take++)
                {
                    pilot.GetComponent<Health>().ApplyDamage(1); // release any old motion and reset the scenario
                    Set(pilot, "_readyAt", Time.time);
                    pilot.GetComponent<Rigidbody2D>().position = centre;
                    pilot.transform.position = centre;
                    player.GetComponent<Rigidbody2D>().position = centre + Vector2.right * (take == 1 ? -1.25f : 1.25f);
                    player.transform.position = centre + Vector2.right * (take == 1 ? -1.25f : 1.25f);
                    player.Face(take == 1 ? Vector2.right : Vector2.left);
                    Physics2D.SyncTransforms();
                    Assert.That(pilot.TryAttack(), Is.True, $"take={take}; enemy={pilot.transform.position}; player={player.transform.position}; enabled={pilot.enabled}; chasing={pilot.GetComponent<EnemyChaser>().enabled}; stagger={pilot.GetComponent<EnemyChaser>().IsStaggered}; alive={!pilot.GetComponent<Health>().IsDead}; targetAlive={!health.IsDead}");
                    before = health.Current;
                    for (var frame = 0; frame < 40; frame++)
                    {
                        if (take == 1 && frame == 10) Assert.That(player.TryDash(Vector2.up), Is.True);
                        if (take == 2 && frame == 2) Assert.That(playerAttack.TryAttack(Time.time), Is.True);
                        yield return null;
                        camera.Render();
                        RenderTexture.active = render;
                        pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); pixels.Apply();
                        File.WriteAllBytes(Path.Combine(output, "frames", $"{take*40+frame:0000}.png"), pixels.EncodeToPNG());
                        camera.orthographicSize = gameplaySize;
                        camera.Render();
                        pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); pixels.Apply();
                        File.WriteAllBytes(Path.Combine(output, "game-size-frames", $"{take*40+frame:0000}.png"), pixels.EncodeToPNG());
                        camera.orthographicSize = 3.3f;
                    }
                    if (take == 0) { damageTake = before - health.Current; Assert.That(damageTake, Is.EqualTo(1)); }
                    else Assert.That(health.Current, Is.EqualTo(before), "Dodge or counterattack must avoid the claw hit.");
                    if (take == 2) Assert.That(pilot.GetComponent<Health>().Current, Is.LessThan(21), "The actual player weapon must damage the candidate.");
                }
                File.WriteAllText(Path.Combine(output, "runtime-result.json"),
                    $"{{\"scene\":\"{scene.path}\",\"frames\":120,\"fps\":24,\"actual_room\":true,\"right_attack_damage\":{damageTake},\"left_attack_dodged\":true,\"player_counterattack_interrupts\":true,\"capture_camera\":\"controlled closeup and gameplay scale\",\"gameplay_orthographic_size\":{gameplaySize.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}");
            }
            finally
            {
                Time.captureDeltaTime = previousCaptureDelta;
                RenderTexture.active = previousActive;
                camera.targetTexture = null; render.Release();
                Object.Destroy(render); Object.Destroy(pixels); Object.Destroy(cameraObject);
            }
            SceneManager.SetActiveScene(SceneManager.CreateScene("Juvenile game verification cleanup"));
            yield return SceneManager.UnloadSceneAsync(scene);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
