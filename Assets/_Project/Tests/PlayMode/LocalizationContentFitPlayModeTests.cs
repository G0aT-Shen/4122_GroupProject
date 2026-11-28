using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Whisper.Blessings;
using Whisper.Narrative;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    /// <summary>
    /// Builds the production views without loading a campaign or touching progression.
    /// World-space canvases use the same logical dimensions and scale as the production
    /// 1920x1080 CanvasScaler (MatchWidthOrHeight=.5) at each requested screen size.
    /// All checks use the actual translated TMP mesh; this fixture never changes font sizes.
    /// </summary>
    public sealed class LocalizationContentFitPlayModeTests
    {
        private const string LanguageKey = PresentationSettings.Prefix + "Language";
        private const string Evidence = "docs/evidence/current/localization-2026-10-25";
        private static readonly Vector2Int[] Sizes = { new(1280, 720), new(1024, 768) };
        private readonly List<GameObject> _owned = new();
        private readonly List<FitRecord> _failures = new();
        private readonly Dictionary<string, FitRecord> _largestDialogue = new();
        private bool _hadLanguage;
        private int _oldLanguage, _checks, _dialogues, _blessings, _archives, _scrollChecks, _geometryChecks;
        private string _reportName;
        private float _pixelScale;
        private Vector2Int _size;

        [Serializable] private sealed class VoiceDocument { public VoiceLine[] entries; }
        [Serializable] private sealed class VoiceLine { public string id, speaker, text, mode; }
        [Serializable] private sealed class FitRecord
        {
            public string screen, id, path, source, rendered, overlappingPath;
            public float font, pixelFont, width, height, preferredHeight;
            public bool overflow, untranslated, outsidePanel, siblingOverlap;
        }
        [Serializable] private sealed class FitReport
        {
            public string fixture = "production views with equivalent CanvasScaler geometry; no GameView changes";
            public int labelsChecked, dialogueStates, selectedBlessings, archiveStates, scrollBottomChecks, geometryChecks;
            public List<FitRecord> failures, largestDialogue;
        }

        [UnitySetUp] public IEnumerator Setup()
        {
            _reportName = null;
            _hadLanguage = PlayerPrefs.HasKey(LanguageKey);
            _oldLanguage = PlayerPrefs.GetInt(LanguageKey);
            PresentationSettings.SetLanguage(GameLanguage.English);
            Directory.CreateDirectory(Evidence);
            yield return null;
        }

        [UnityTearDown] public IEnumerator Teardown()
        {
            SaveReport();
            foreach (var root in _owned) if (root != null) UnityEngine.Object.Destroy(root);
            _owned.Clear();
            yield return null;
            PresentationSettings.SetLanguage((GameLanguage)_oldLanguage);
            if (!_hadLanguage) PlayerPrefs.DeleteKey(LanguageKey);
            PlayerPrefs.Save();
        }

        [UnityTest] public IEnumerator EveryBoonAndEveryRecordedSubtitleFitProductionViews()
        {
            ResetReport("dialogue-boons");
            var cards = BlessingCatalog.LoadDefault();
            Assert.That(cards.Count, Is.EqualTo(18));
            var voiceAsset = Resources.Load<TextAsset>(DialogueVoiceCatalog.ResourcePath);
            Assert.That(voiceAsset, Is.Not.Null);
            var voices = JsonUtility.FromJson<VoiceDocument>(voiceAsset.text).entries;
            Assert.That(voices.Length, Is.GreaterThanOrEqualTo(480));
            var recordLines = DoctorRecordConversationCatalog.LoadDefault().Conversations
                .SelectMany(c => c.lines).ToList();
            var doctorRecordTexts = new HashSet<string>(recordLines.Select(l => l.text), StringComparer.Ordinal);

            foreach (var size in Sizes)
            {
                var canvas = CreateCanvas(size);
                var divine = canvas.gameObject.AddComponent<DivineBlessingCanvasView>();
                divine.Init(canvas, _ => { }, () => { }, () => { }, () => { });
                var npc = NpcConversationCanvasView.Create(canvas);
                yield return null;
                Canvas.ForceUpdateCanvases();
                var offers = new Dictionary<BlessingGod, BlessingOffer>();
                foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
                {
                    var godCards = cards.Where(c => c.God == god).ToList();
                    offers[god] = Offer(god, godCards.Take(3).ToList());
                    for (var first = 0; first < godCards.Count; first += 3)
                    {
                        var offer = Offer(god, godCards.Skip(first).Take(3).ToList());
                        for (var selected = 0; selected < offer.Candidates.Count; selected++)
                        {
                            divine.Show(offer, selected, 100, 100, BlessingCatalog.GodName(god), false, "");
                            divine.SetTransition(1);
                            Canvas.ForceUpdateCanvases();
                            Inspect("boon/" + offer.Candidates[selected].Id, divine.Root);
                            _blessings++;
                        }
                    }
                }
                divine.Hide();
                foreach (var line in voices)
                {
                    var id = "dialogue/" + line.id;
                    if (line.speaker == "骸" || line.speaker == "鸦")
                    {
                        var doctor = line.speaker == "骸";
                        var isRecord = doctorRecordTexts.Contains(line.text);
                        npc.Show(null, doctor ? "骸 · 鸟嘴医师" : "鸦 · 摆渡人", line.text,
                            isRecord ? "继续" : doctor ? "义体改造" : "查看出发准备", () => { }, () => { },
                            doctor && !isRecord ? (Action)(() => { }) : null);
                        Canvas.ForceUpdateCanvases();
                        Inspect(id, npc.Root);
                        RecordLargest(line.speaker, id, npc.DialogueText);
                        npc.Dismiss();
                    }
                    else
                    {
                        var god = God(line.speaker);
                        if (god.HasValue)
                        {
                            divine.Show(offers[god.Value], 0, 100, 100, line.speaker, true, line.text);
                            divine.SetDialogueSpeaker(line.speaker, false, true);
                        }
                        else
                            divine.ShowConversation(line.speaker, line.speaker == "潮蚀主教" ? "潮 蚀 主 教" : "传 奇 调 查 员",
                                line.text, true, line.speaker == DialogueVoiceCatalog.PlayerSpeaker);
                        divine.SetTransition(1);
                        Canvas.ForceUpdateCanvases();
                        Inspect(id, divine.Root);
                        var body = divine.Root.GetComponentsInChildren<TMP_Text>().First(t => t.name == "Introduction");
                        RecordLargest(line.speaker, id, body);
                        divine.Hide();
                    }
                    _dialogues++;
                }
                // Nate also speaks in the smaller NPC record-discussion composition.
                foreach (var line in recordLines.Where(l => l.speaker == DialogueVoiceCatalog.PlayerSpeaker))
                {
                    npc.Show(null, line.speaker, line.text, "继续", () => { }, () => { });
                    Canvas.ForceUpdateCanvases();
                    Inspect("doctor-record/player/" + line.text, npc.Root);
                    RecordLargest("奈特·沃德/NPC", "doctor-record/player", npc.DialogueText);
                    npc.Dismiss();
                    _dialogues++;
                }
                canvas.gameObject.SetActive(false);
                yield return null;
            }
            SaveReport();
            Assert.That(_blessings, Is.EqualTo(36));
            Assert.That(_failures, Is.Empty, FailureMessage());
        }

        [UnityTest] public IEnumerator EveryArchiveBodyFitsItsScrollContentAndCanReachTheBottom()
        {
            ResetReport("archives");
            var entries = NarrativeCatalog.LoadDefault().Archives.Select(a => new NarrativeArchiveView(
                a.Id, a.Title, a.Category, a.Text, true)).ToList();
            Assert.That(entries.Count, Is.GreaterThan(10));
            foreach (var size in Sizes)
            {
                var canvas = CreateCanvas(size);
                var owner = CanvasUi.Rect("ArchiveOwner", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var archive = owner.gameObject.AddComponent<ArchiveCanvasView>();
                archive.Initialize(_ => { });
                archive.Show(entries, "all", entries[0].Id);
                yield return null;
                foreach (var entry in entries)
                {
                    archive.Select(entry.Id, true);
                    Canvas.ForceUpdateCanvases();
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    Inspect("archive/" + entry.Id, archive.Root);
                    _archives++;
                    var body = archive.ReadingBody;
                    var scroll = body.GetComponentInParent<ScrollRect>();
                    Assert.That(scroll, Is.Not.Null);
                    var maxOffset = Mathf.Max(0, scroll.content.rect.height - scroll.viewport.rect.height);
                    if (maxOffset <= .5f) continue;
                    archive.ScrollReading(float.MaxValue);
                    Canvas.ForceUpdateCanvases();
                    body.ForceMeshUpdate(false, true);
                    Assert.That(scroll.content.anchoredPosition.y, Is.EqualTo(maxOffset).Within(2f), entry.Id);
                    var characters = body.textInfo.characterInfo.Take(body.textInfo.characterCount).Where(c => c.isVisible).ToArray();
                    Assert.That(characters, Is.Not.Empty, entry.Id);
                    var last = characters[characters.Length - 1];
                    var bottom = scroll.viewport.InverseTransformPoint(body.transform.TransformPoint(last.bottomLeft));
                    Assert.That(bottom.y, Is.InRange(scroll.viewport.rect.yMin - 3, scroll.viewport.rect.yMax + 3),
                        "Last visible glyph is unreachable at scroll bottom: " + entry.Id);
                    _scrollChecks++;
                }
                canvas.gameObject.SetActive(false);
                yield return null;
            }
            SaveReport();
            Assert.That(_archives, Is.EqualTo(entries.Count * Sizes.Length));
            Assert.That(_failures, Is.Empty, FailureMessage());
        }

        private RectTransform CreateCanvas(Vector2Int pixels)
        {
            _size = pixels;
            _pixelScale = Mathf.Pow(2, (Mathf.Log(pixels.x / 1920f, 2) + Mathf.Log(pixels.y / 1080f, 2)) * .5f);
            var go = new GameObject("ContentFit_" + pixels.x + "x" + pixels.y, typeof(RectTransform), typeof(Canvas));
            _owned.Add(go);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(pixels.x / _pixelScale, pixels.y / _pixelScale);
            rect.localScale = Vector3.one * _pixelScale;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 2000;
            return rect;
        }

        private static BlessingOffer Offer(BlessingGod god, List<BlessingDefinition> cards)
        {
            return (BlessingOffer)Activator.CreateInstance(typeof(BlessingOffer),
                BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { "content-fit", 20261025, god, 100, 100, cards }, null);
        }

        private static BlessingGod? God(string speaker) => speaker switch
        {
            "燧日" => BlessingGod.KindledSun,
            "缄夜" => BlessingGod.MutedNight,
            "噬渊" => BlessingGod.DevouringMaw,
            _ => null
        };

        private void Inspect(string id, Transform root)
        {
            foreach (var label in root.GetComponentsInChildren<TMP_Text>())
            {
                if (!label.gameObject.activeInHierarchy || string.IsNullOrEmpty(label.text) || label.color.a < .01f) continue;
                var record = Read(id, label);
                _checks++;
                if (record.overflow || record.untranslated) _failures.Add(record);
            }
            foreach (var panel in root.GetComponentsInChildren<RectTransform>())
                if (panel.name == "Speaker" || panel.name == "DeityNameplate" || panel.name == "Inscription" || panel.name == "Acceptance")
                    InspectPanelGeometry(id, panel);
        }

        private void InspectPanelGeometry(string id, RectTransform panel)
        {
            if (!panel.gameObject.activeInHierarchy) return;
            const float tolerance = 1.5f;
            var labels = panel.GetComponentsInChildren<TMP_Text>().Where(label =>
                label.transform.parent == panel && label.gameObject.activeInHierarchy &&
                !string.IsNullOrEmpty(label.text) && label.color.a >= .01f).ToArray();
            for (var i = 0; i < labels.Length; i++)
            {
                var label = labels[i];
                var record = Read(id, label);
                var corners = new Vector3[4];
                label.rectTransform.GetWorldCorners(corners);
                _geometryChecks++;
                record.outsidePanel = corners.Any(corner =>
                {
                    var point = panel.InverseTransformPoint(corner);
                    return point.x < panel.rect.xMin - tolerance || point.x > panel.rect.xMax + tolerance ||
                           point.y < panel.rect.yMin - tolerance || point.y > panel.rect.yMax + tolerance;
                });
                if (record.outsidePanel) _failures.Add(record);
                // Text rectangles can intentionally share unused horizontal space; compare
                // actual visible glyph bounds so empty portions do not produce false overlaps.
                if (!TryGlyphBounds(label, panel, out var bounds)) continue;
                for (var j = i + 1; j < labels.Length; j++)
                {
                    labels[j].ForceMeshUpdate(false, true);
                    if (!TryGlyphBounds(labels[j], panel, out var other)) continue;
                    _geometryChecks++;
                    var overlapW = Mathf.Min(bounds.xMax, other.xMax) - Mathf.Max(bounds.xMin, other.xMin);
                    var overlapH = Mathf.Min(bounds.yMax, other.yMax) - Mathf.Max(bounds.yMin, other.yMin);
                    if (overlapW <= tolerance || overlapH <= tolerance) continue;
                    var overlap = Read(id, label);
                    overlap.siblingOverlap = true;
                    overlap.overlappingPath = PathOf(labels[j].transform);
                    _failures.Add(overlap);
                }
            }
        }

        private static bool TryGlyphBounds(TMP_Text label, RectTransform panel, out Rect bounds)
        {
            var minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            var found = false;
            for (var i = 0; i < label.textInfo.characterCount; i++)
            {
                var character = label.textInfo.characterInfo[i];
                if (!character.isVisible) continue;
                var bottom = panel.InverseTransformPoint(label.transform.TransformPoint(character.bottomLeft));
                var top = panel.InverseTransformPoint(label.transform.TransformPoint(character.topRight));
                minimum = Vector2.Min(minimum, new Vector2(bottom.x, bottom.y));
                maximum = Vector2.Max(maximum, new Vector2(top.x, top.y));
                found = true;
            }
            bounds = found ? Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y) : default;
            return found;
        }

        private FitRecord Read(string id, TMP_Text label)
        {
            label.ForceMeshUpdate(false, true);
            var parsed = label.GetParsedText();
            return new FitRecord
            {
                screen = _size.x + "x" + _size.y, id = id, path = PathOf(label.transform), source = label.text,
                rendered = parsed, font = label.fontSize, pixelFont = label.fontSize * _pixelScale,
                width = label.rectTransform.rect.width, height = label.rectTransform.rect.height,
                preferredHeight = label.preferredHeight, overflow = label.isTextOverflowing,
                untranslated = GameLocalization.ContainsChinese(parsed)
            };
        }

        private void RecordLargest(string speaker, string id, TMP_Text label)
        {
            var record = Read(id, label);
            var key = _size.x + "/" + speaker;
            if (!_largestDialogue.TryGetValue(key, out var previous) || record.preferredHeight > previous.preferredHeight)
                _largestDialogue[key] = record;
        }

        private static string PathOf(Transform target)
        {
            var path = target.name;
            while (target.parent != null) { target = target.parent; path = target.name + "/" + path; }
            return path;
        }

        private string FailureMessage() => string.Join("\n", _failures.Take(50).Select(f =>
            f.screen + " " + f.id + " " + f.path + " " + (f.untranslated ? "untranslated" :
                f.outsidePanel ? "outside panel" : f.siblingOverlap ? "overlaps " + f.overlappingPath : "overflow") +
            " font=" + f.font + " rect=" + f.width + "x" + f.height + " preferredH=" + f.preferredHeight + " " + f.rendered));

        private void ResetReport(string name)
        {
            _reportName = name;
            _checks = _dialogues = _blessings = _archives = _scrollChecks = _geometryChecks = 0;
            _failures.Clear();
            _largestDialogue.Clear();
        }

        private void SaveReport()
        {
            if (string.IsNullOrEmpty(_reportName)) return;
            Directory.CreateDirectory(Evidence);
            var report = new FitReport
            {
                labelsChecked = _checks, dialogueStates = _dialogues, selectedBlessings = _blessings,
                archiveStates = _archives, scrollBottomChecks = _scrollChecks, geometryChecks = _geometryChecks,
                failures = _failures, largestDialogue = _largestDialogue.Values.ToList()
            };
            File.WriteAllText(Path.Combine(Evidence, "content-fit-" + _reportName + ".json"), JsonUtility.ToJson(report, true));
        }
    }
}

