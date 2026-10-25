using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Whisper.Narrative
{
    public sealed class SaveSlotInfo
    {
        public string Id, Name, FilePath, Warning;
        public bool CanLoad;
        public NarrativeProgress Progress;
    }

    /// <summary>Independent permanent-progress slots; the original save remains at its original path.</summary>
    public sealed class SaveSlotStore
    {
        public const string OriginalId = "original";
        public static string DefaultRoot => NarrativeRuntimeOptions.SaveRootOverride ?? Application.persistentDataPath;
        public string Root { get; }
        private string Slots => Path.Combine(Root, "save-slots");
        private string Selection => Path.Combine(Root, "active-save.json");
        [Serializable] private sealed class Metadata { public string name; public string createdUtc; }
        [Serializable] private sealed class Active { public string id; }

        public SaveSlotStore(string root) { Root = Path.GetFullPath(root); }
        private static bool ValidId(string id) => id == OriginalId || (id != null && id.Length == 32 && Guid.TryParseExact(id, "N", out _));
        private string SlotDirectory(string id) => Path.Combine(Slots, id);
        public string ProgressPath(string id)
        {
            if (!ValidId(id)) throw new ArgumentException("Invalid save slot.", nameof(id));
            return id == OriginalId ? Path.Combine(Root, "home-progress.json") : Path.Combine(SlotDirectory(id), "progress.json");
        }
        public string ActiveId
        {
            get
            {
                foreach (var file in new[] { Selection, Selection + ".bak" })
                {
                    try
                    {
                        if (!File.Exists(file)) continue;
                        var active = JsonUtility.FromJson<Active>(File.ReadAllText(file, Encoding.UTF8));
                        if (ValidId(active?.id) && (active.id == OriginalId || Directory.Exists(SlotDirectory(active.id)))) return active.id;
                    }
                    catch (Exception e) when (FileFailure(e)) { }
                }
                return OriginalId;
            }
        }
        public string ActiveProgressPath => ProgressPath(ActiveId);
        private bool Exists(string id) => File.Exists(ProgressPath(id)) || File.Exists(ProgressPath(id) + ".bak") || File.Exists(ProgressPath(id) + ".tmp");

        public IReadOnlyList<SaveSlotInfo> List()
        {
            var result = new List<SaveSlotInfo>();
            if (ActiveId == OriginalId || Exists(OriginalId)) result.Add(Describe(OriginalId));
            if (Directory.Exists(Slots))
                foreach (var directory in Directory.GetDirectories(Slots))
                {
                    var id = Path.GetFileName(directory);
                    if (id != OriginalId && ValidId(id)) result.Add(Describe(id));
                }
            return result;
        }

        public SaveSlotInfo Describe(string id)
        {
            var path = ProgressPath(id);
            var name = id == OriginalId ? "原有存档" : "独立存档";
            try
            {
                if (id != OriginalId)
                {
                    var metadata = JsonUtility.FromJson<Metadata>(File.ReadAllText(Path.Combine(SlotDirectory(id), "slot.json"), Encoding.UTF8));
                    if (!string.IsNullOrWhiteSpace(metadata?.name)) name = metadata.name;
                }
            }
            catch (Exception e) when (FileFailure(e)) { }
            var store = new NarrativeProgressStore(path);
            var progress = store.Load();
            return new SaveSlotInfo { Id = id, Name = name, FilePath = path, Progress = progress, Warning = store.LastLoadWarning,
                CanLoad = !store.WritesBlocked && (!string.IsNullOrEmpty(store.LoadedFromPath) || (id == OriginalId && !Exists(id))) };
        }

        public bool TryCreate(string name, out SaveSlotInfo slot, out string error)
        {
            slot = null; error = "";
            var id = Guid.NewGuid().ToString("N");
            var staging = Path.Combine(Slots, ".creating-" + id);
            try
            {
                Directory.CreateDirectory(staging);
                var store = new NarrativeProgressStore(Path.Combine(staging, "progress.json"));
                if (!store.TrySave(new NarrativeProgress(), out error)) return false;
                var metadata = new Metadata { name = string.IsNullOrWhiteSpace(name) ? "新的调查" : name.Trim(), createdUtc = DateTime.UtcNow.ToString("O") };
                File.WriteAllText(Path.Combine(staging, "slot.json"), JsonUtility.ToJson(metadata, true), new UTF8Encoding(false));
                Directory.Move(staging, SlotDirectory(id));
                slot = Describe(id);
                return true;
            }
            catch (Exception e) when (FileFailure(e)) { error = "新存档未能建立：" + e.Message; return false; }
            finally
            {
                if (Directory.Exists(staging))
                    try { Directory.Delete(staging, true); } catch (Exception e) when (FileFailure(e)) { }
            }
        }

        public bool TryActivate(string id, out string error)
        {
            error = "";
            if (!ValidId(id)) { error = "存档不存在。"; return false; }
            var slot = Describe(id);
            if (!slot.CanLoad) { error = string.IsNullOrEmpty(slot.Warning) ? "此存档不可读取。" : slot.Warning; return false; }
            try
            {
                Directory.CreateDirectory(Root);
                using (var stream = new FileStream(Selection + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Active { id = id }));
                    stream.Write(bytes, 0, bytes.Length); stream.Flush(true);
                }
                if (File.Exists(Selection)) File.Replace(Selection + ".tmp", Selection, Selection + ".bak");
                else File.Move(Selection + ".tmp", Selection);
                return true;
            }
            catch (Exception e) when (FileFailure(e)) { error = "存档切换未能保存：" + e.Message; return false; }
        }

        public bool TryDelete(string id, out string error)
        {
            error = "";
            if (!ValidId(id) || id == ActiveId) { error = "不能删除正在使用的存档，请先切换到其他存档。"; return false; }
            var trash = Path.Combine(Root, "deleted-saves", id + "-" + Guid.NewGuid().ToString("N"));
            var moved = new List<string>();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(trash));
                if (id != OriginalId) Directory.Move(SlotDirectory(id), trash);
                else
                {
                    Directory.CreateDirectory(trash);
                    foreach (var path in new[] { ProgressPath(id), ProgressPath(id) + ".bak", ProgressPath(id) + ".tmp" })
                        if (File.Exists(path)) { File.Move(path, Path.Combine(trash, Path.GetFileName(path))); moved.Add(path); }
                }
                return true;
            }
            catch (Exception e) when (FileFailure(e))
            {
                foreach (var path in moved)
                    try { File.Move(Path.Combine(trash, Path.GetFileName(path)), path); } catch (Exception rollback) when (FileFailure(rollback)) { }
                error = "存档未能删除，文件已保留：" + e.Message; return false;
            }
        }

        private static bool FileFailure(Exception e) => e is IOException || e is UnauthorizedAccessException || e is ArgumentException ||
            e is NotSupportedException || e is System.Security.SecurityException;
    }
}
