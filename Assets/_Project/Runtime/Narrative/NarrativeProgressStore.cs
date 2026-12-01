using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Whisper.Narrative
{
    public sealed class NarrativeProgressStore : INarrativeProgressStore
    {
        public const int CurrentSchemaVersion = 6;
        public const string SaveFormat = "Whisper.NarrativeProgress";
        public string FilePath { get; }
        public bool WritesBlocked { get; private set; }
        public string LastLoadWarning { get; private set; } = "";
        public string LoadedFromPath { get; private set; } = "";

        [Serializable]
        private sealed class Envelope
        {
            public string format;
            public int schemaVersion;
            public NarrativeProgressData data;
        }

        // Parse the header separately: future data can use types this build cannot deserialize.
        [Serializable]
        private sealed class Header
        {
            public string format;
            public int schemaVersion;
        }

        public NarrativeProgressStore(string filePath = null)
        {
            FilePath = Path.GetFullPath(filePath ?? new SaveSlotStore(SaveSlotStore.DefaultRoot).ActiveProgressPath);
        }

        public NarrativeProgress Load()
        {
            WritesBlocked = false;
            LastLoadWarning = "";
            LoadedFromPath = "";
            NarrativeProgress recovered = null;
            // A future schema in any surviving candidate is preserved, including when an older backup is usable.
            foreach (var path in new[] { FilePath, FilePath + ".bak", FilePath + ".tmp" })
            {
                if (!File.Exists(path)) continue;
                if (TryRead(path, out var candidate, out var future, out var error))
                {
                    if (recovered == null) { recovered = candidate; LoadedFromPath = path; }
                }
                else
                {
                    WritesBlocked |= future;
                    LastLoadWarning = error;
                }
            }
            if (WritesBlocked)
                LastLoadWarning = "档案来自较新的游戏版本；现有文件已保留，本版本暂停写入。";
            else if (recovered != null && LoadedFromPath != FilePath)
                LastLoadWarning = "主档案不可用，已从有效备份恢复。";
            return recovered ?? new NarrativeProgress();
        }

        public bool TrySave(NarrativeProgress progress, out string error)
        {
            error = "";
            if (progress == null) { error = "永久档案为空。"; return false; }
            if (WritesBlocked) { error = LastLoadWarning; return false; }
            try
            {
                // Recheck immediately before mutation, so a newer file appearing after Load is never replaced.
                foreach (var path in new[] { FilePath, FilePath + ".bak", FilePath + ".tmp" })
                {
                    if (File.Exists(path) && !TryRead(path, out _, out var future, out _) && future)
                    {
                        WritesBlocked = true;
                        LastLoadWarning = error = "档案来自较新的游戏版本；现有文件已保留，本版本暂停写入。";
                        return false;
                    }
                }
                var directory = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                var envelope = new Envelope { format = SaveFormat, schemaVersion = CurrentSchemaVersion, data = progress.CopyData() };
                if (!Valid(envelope.data)) { error = "永久档案包含无效进度。"; return false; }
                var bytes = new UTF8Encoding(false).GetBytes(JsonUtility.ToJson(envelope, true));
                // If a crash left only a valid .tmp, protect that recovered snapshot before reusing its filename.
                var hasValidMain = File.Exists(FilePath) && TryRead(FilePath, out _, out _, out _);
                var hasValidBackup = File.Exists(FilePath + ".bak") && TryRead(FilePath + ".bak", out _, out _, out _);
                if (!hasValidMain && !hasValidBackup && File.Exists(FilePath + ".tmp") &&
                    TryRead(FilePath + ".tmp", out _, out _, out _))
                    File.Copy(FilePath + ".tmp", FilePath + ".bak", true);
                using (var stream = new FileStream(FilePath + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (File.Exists(FilePath))
                {
                    // A corrupt main must never replace the last valid backup during a recovery save.
                    var validMain = TryRead(FilePath, out _, out _, out _);
                    File.Replace(FilePath + ".tmp", FilePath, validMain ? FilePath + ".bak" : null);
                }
                else File.Move(FilePath + ".tmp", FilePath);
                return true;
            }
            catch (Exception failure) when (failure is IOException || failure is UnauthorizedAccessException ||
                                            failure is ArgumentException || failure is NotSupportedException ||
                                            failure is System.Security.SecurityException)
            {
                error = "永久档案未能保存：" + failure.Message;
                return false;
            }
        }

        private static bool TryRead(string path, out NarrativeProgress progress, out bool future, out string error)
        {
            progress = null;
            future = false;
            error = "";
            try
            {
                var json = File.ReadAllText(path, Encoding.UTF8);
                var header = JsonUtility.FromJson<Header>(json);
                if (header == null || header.format != SaveFormat)
                { error = "永久档案格式无效。"; return false; }
                if (header.schemaVersion > CurrentSchemaVersion)
                { future = true; error = "永久档案版本较新。"; return false; }
                var envelope = JsonUtility.FromJson<Envelope>(json);
                // Versions 1/2 predate facilities / conversation history. Additive fields default to empty;
                // existing names and growth survive, while each god's new dialogue starts at its first encounter.
                if (envelope.schemaVersion < 1 || !Valid(envelope.data) ||
                    (envelope.schemaVersion < 6 && envelope.data.sanUpgrade > 1))
                { error = "永久档案版本或进度无效。"; return false; }
                // Existing saves predate the film. New profiles track the opening independently.
                if (envelope.schemaVersion < 5) envelope.data.openingPresentationStage = 2;
                progress = new NarrativeProgress(envelope.data);
                return true;
            }
            catch (Exception failure) when (failure is IOException || failure is UnauthorizedAccessException ||
                                            failure is ArgumentException || failure is NotSupportedException ||
                                            failure is System.Security.SecurityException)
            {
                error = "永久档案读取失败：" + failure.Message;
                return false;
            }
        }

        private static bool Valid(NarrativeProgressData data)
        {
            if (data == null || data.openingPresentationStage < 0 || data.openingPresentationStage > 2 ||
                data.deathCount < 0 || data.oraclePages < 0 || data.sanUpgrade < 0 || data.sanUpgrade > NarrativeProgressService.MaxRepresentableLampLevel ||
                data.deepResidue < 0 || data.activeRunDeepResidue < 0 || data.lastRunDeepResidue < 0 ||
                data.prostheticArmLevel < 0 || data.prostheticArmLevel > 3 || data.prostheticLegLevel < 0 || data.prostheticLegLevel > 3 ||
                data.prostheticHeartLevel < 0 || data.prostheticHeartLevel > 3 ||
                (data.equippedArm && data.prostheticArmLevel == 0) || (data.equippedLeg && data.prostheticLegLevel == 0) ||
                (data.equippedHeart && data.prostheticHeartLevel == 0) ||
                data.activeRunEarnedPages < 0 || data.activeRunEarnedPages > 1 ||
                data.lastRunSettledPages < 0 || data.lastRunSettledPages > 1) return false;
            if ((data.prostheticArmLevel > 0 && (data.unlockedTemplates == null || !data.unlockedTemplates.Contains("Arm"))) ||
                (data.prostheticLegLevel > 0 && (data.unlockedTemplates == null || !data.unlockedTemplates.Contains("Leg"))) ||
                (data.prostheticHeartLevel > 0 && (data.unlockedTemplates == null || !data.unlockedTemplates.Contains("Heart")))) return false;
            if (string.IsNullOrEmpty(data.activeRunId) && (data.activeRunEarnedPages != 0 || data.activeRunBossDefeated ||
                data.activeRunDeepResidue != 0 || (data.activeRunResidueSources != null && data.activeRunResidueSources.Count > 0))) return false;
            if (!string.IsNullOrEmpty(data.activeRunId) && data.settledRunIds != null && data.settledRunIds.Contains(data.activeRunId)) return false;
            if (data.readArchives != null)
                foreach (var id in data.readArchives)
                    if (data.archives == null || !data.archives.Contains(id)) return false;
            if (data.unlockedPrayers != null)
                foreach (var god in data.unlockedPrayers)
                    if (data.knownGodNames == null || !data.knownGodNames.Contains(god)) return false;
            if (!string.IsNullOrEmpty(data.selectedPrayer) &&
                (data.unlockedPrayers == null || !data.unlockedPrayers.Contains(data.selectedPrayer))) return false;
            if (data.lastGodConversations != null)
            {
                var gods = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
                foreach (var receipt in data.lastGodConversations)
                    if (receipt == null || string.IsNullOrWhiteSpace(receipt.god) || string.IsNullOrWhiteSpace(receipt.conversationId) ||
                        receipt.sequence <= 0 || !gods.Add(receipt.god) || data.completedGodConversations == null ||
                        !data.completedGodConversations.Contains(receipt.conversationId)) return false;
            }
            // Unknown archive IDs and future god keys within this schema are intentionally round-tripped.
            return true;
        }
    }
}
