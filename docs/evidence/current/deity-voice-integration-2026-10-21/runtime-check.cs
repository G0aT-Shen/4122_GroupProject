using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Whisper.Blessings;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Presentation;
using Object = UnityEngine.Object;

public static class DeityVoiceRuntimeCheck
{
    const string Folder = "docs/evidence/current/deity-voice-integration-2026-10-21/";
    const string ScenePath = "Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity";
    [Serializable] public class Preference { public string key; public bool exists; public float value; }
    [Serializable] public class State { public string[] scenes; public string activeScene; public Preference[] preferences; }
    static void Require(bool valid, string message) { if (!valid) throw new Exception(message); }
    public static string Prepare()
    {
        Require(!EditorApplication.isPlaying, "Prepare only from stopped Editor.");
        var scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToArray();
        Require(scenes.All(scene => !scene.isDirty && !string.IsNullOrEmpty(scene.path)), "Cannot replace an unsaved or dirty scene.");
        var state = new State {
            scenes = scenes.Select(scene => scene.path).ToArray(), activeScene = SceneManager.GetActiveScene().path,
            preferences = new[] { "Effects", "Ambience", "Voice", "Music" }.Select(name => {
                var key = PresentationSettings.Prefix + name;
                return new Preference { key = key, exists = PlayerPrefs.HasKey(key), value = PlayerPrefs.GetFloat(key) };
            }).ToArray()
        };
        File.WriteAllText(Folder + "runtime-editor-before.json", JsonConvert.SerializeObject(state, Formatting.Indented));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        return "Clean scenes captured; blank scene ready for isolated Play Mode.";
    }
    public static string Load()
    {
        Require(EditorApplication.isPlaying, "Requires Play Mode.");
        NarrativeRuntimeOptions.Enabled = false;
        NarrativeRuntimeOptions.ProfilePathOverride = null;
        Time.timeScale = 1;
        PresentationSettings.SetVoiceVolume(.8f);
        SceneManager.LoadScene(ScenePath);
        return "Playable loaded with narrative persistence disabled before scene initialization.";
    }
    public static string Trigger(string role)
    {
        var campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
        Require(campaign != null && campaign.Narrative == null, "Requires isolated campaign.");
        campaign.SetPresentationMenu(false);
        var god = role == "maw" ? BlessingGod.DevouringMaw : role == "sun" ? BlessingGod.KindledSun : BlessingGod.MutedNight;
        campaign.Blessings.CancelPending();
        campaign.PlayerSan.Initialize(100, 100);
        var selected = false;
        for (var seed = 0; seed < 100; seed++)
        {
            var offer = campaign.Blessings.OpenOffer("voice-runtime-" + role + "-" + seed, seed);
            if (offer.God == god) {
                selected = campaign.Blessings.TryConfirm(offer.RewardId, offer.Candidates[0].Id);
                break;
            }
            campaign.Blessings.CancelPending();
        }
        Require(selected, "No matching reward acquired.");
        var sound = campaign.Soundscape;
        Require(sound.VoiceSource.clip != null && sound.Subtitle == HarborSoundscape.WhisperText(god), "Wrong clip or subtitle.");
        var record = new {
            role, god = god.ToString(), clip = sound.VoiceSource.clip.name,
            duration = sound.VoiceSource.clip.length, subtitle = sound.Subtitle,
            pitch = sound.VoiceSource.pitch, volume = sound.VoiceSource.volume,
            playing_immediately_after_acquisition = sound.VoiceSource.isPlaying,
            narrative_persistence_disabled = campaign.Narrative == null,
            method = "Seeded blessing acquisition, then presentation pause to preserve the visible subtitle. Not a normal manual playthrough or subjective listening."
        };
        campaign.SetPresentationMenu(true);
        File.WriteAllText(Folder + role + "-runtime-trigger.json", JsonConvert.SerializeObject(record, Formatting.Indented));
        return JsonConvert.SerializeObject(record);
    }
    public static string Inspect(string role)
    {
        var campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
        var hud = campaign.GetComponentInChildren<CampaignHudController>();
        var caption = hud.GetComponentsInChildren<TMP_Text>(true).Single(item => item.name == "godWhisper");
        caption.ForceMeshUpdate();
        var rect = caption.rectTransform.rect;
        var bounds = caption.textBounds;
        Require(caption.text == campaign.Soundscape.Subtitle && caption.gameObject.activeInHierarchy, "Subtitle is not visible.");
        Require(!caption.isTextOverflowing && rect.Contains(bounds.min) && rect.Contains(bounds.max), "Subtitle overflows.");
        var record = new { role, caption = caption.text, active = caption.gameObject.activeInHierarchy,
            font_size = caption.fontSize, overflow = caption.isTextOverflowing,
            rect = rect.ToString(), text_bounds = bounds.ToString(), paused_for_capture = campaign.PresentationMenuOpen };
        File.WriteAllText(Folder + role + "-runtime-caption.json", JsonConvert.SerializeObject(record, Formatting.Indented));
        return JsonConvert.SerializeObject(record);
    }
    public static string Restore()
    {
        Require(!EditorApplication.isPlaying, "Stop Play Mode before restoring.");
        var state = JsonConvert.DeserializeObject<State>(File.ReadAllText(Folder + "runtime-editor-before.json"));
        for (var index = 0; index < state.scenes.Length; index++)
            EditorSceneManager.OpenScene(state.scenes[index], index == 0 ? OpenSceneMode.Single : OpenSceneMode.Additive);
        SceneManager.SetActiveScene(SceneManager.GetSceneByPath(state.activeScene));
        foreach (var pref in state.preferences)
            if (pref.exists) PlayerPrefs.SetFloat(pref.key, pref.value); else PlayerPrefs.DeleteKey(pref.key);
        PlayerPrefs.Save();
        PresentationSettings.Apply();
        // Pipeline's capture command roots relative paths under Assets; relocate
        // these evidence-only images and remove only the exact generated assets.
        var generated = Path.GetFullPath("Assets/docs");
        var expected = new[] { "maw-subtitle-1280.png", "sun-subtitle-1280.png" };
        var unexpected = Directory.GetFiles(generated, "*", SearchOption.AllDirectories)
            .Where(path => !path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
            .Where(path => !expected.Contains(Path.GetFileName(path))).ToArray();
        Require(unexpected.Length == 0, "Unexpected files in the temporary capture tree.");
        foreach (var name in expected)
        {
            var source = Path.Combine("Assets", Folder, name).Replace('\\', '/');
            File.Copy(source, Folder + name, false);
            Require(AssetDatabase.DeleteAsset(source), "Could not remove temporary capture asset.");
        }
        Require(Directory.GetFiles(generated, "*", SearchOption.AllDirectories).All(path => path.EndsWith(".meta")), "Temporary capture directory is not empty.");
        Require(AssetDatabase.DeleteAsset("Assets/docs"), "Could not remove empty capture directories.");
        return "Original clean scene setup and audio preference values/key existence restored.";
    }
}
