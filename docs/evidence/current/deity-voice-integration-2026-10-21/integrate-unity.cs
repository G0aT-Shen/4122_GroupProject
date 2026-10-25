using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

public static class DeityVoiceImport
{
public static object Main()
{
if (EditorApplication.isPlaying || EditorApplication.isCompiling)
    throw new InvalidOperationException("Wait until the Editor is idle before importing voices.");
var root = Path.GetDirectoryName(Application.dataPath);
var evidence = Path.Combine(root, "docs/evidence/current/deity-voice-integration-2026-10-21");
var before = JObject.Parse(File.ReadAllText(Path.Combine(evidence, "before-file-hashes.json")));
var report = new JArray();
foreach (var key in new[] { "whisper_maw", "whisper_sun", "whisper_night" })
{
    var relative = "Assets/_Project/Resources/Audio/Harbor/" + key + ".wav";
    var destination = Path.Combine(root, relative);
    var source = Path.Combine(evidence, "selected", key + ".wav");
    var metaBefore = BitConverter.ToString(SHA256.Create().ComputeHash(File.ReadAllBytes(destination + ".meta"))).Replace("-", "").ToLowerInvariant();
    if (metaBefore != (string)before[key + ".wav.meta"])
        throw new InvalidOperationException("Audio importer changed since staging: " + key);
    var guid = AssetDatabase.AssetPathToGUID(relative);
    if (!File.ReadAllBytes(destination).SequenceEqual(File.ReadAllBytes(source)))
        File.Copy(source, destination, true);
    AssetDatabase.ImportAsset(relative, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(relative);
    if (clip == null || !clip.LoadAudioData()) throw new InvalidOperationException("Cannot load " + key);
    var data = new float[clip.samples * clip.channels];
    if (!clip.GetData(data, 0)) throw new InvalidOperationException("Cannot decode " + key);
    var importer = (AudioImporter)AssetImporter.GetAtPath(relative);
    var metaAfter = BitConverter.ToString(SHA256.Create().ComputeHash(File.ReadAllBytes(destination + ".meta"))).Replace("-", "").ToLowerInvariant();
    if (guid != AssetDatabase.AssetPathToGUID(relative) || metaBefore != metaAfter)
        throw new InvalidOperationException("The existing GUID/import settings must be preserved: " + key);
    var sourceBytes = File.ReadAllBytes(source);
    int offset = 12, dataOffset = -1, dataBytes = 0, bits = 0;
    while (offset + 8 <= sourceBytes.Length)
    {
        var chunk = System.Text.Encoding.ASCII.GetString(sourceBytes, offset, 4);
        var size = BitConverter.ToInt32(sourceBytes, offset + 4);
        if (chunk == "fmt ") bits = BitConverter.ToInt16(sourceBytes, offset + 8 + 14);
        if (chunk == "data") { dataOffset = offset + 8; dataBytes = size; break; }
        offset += 8 + size + (size & 1);
    }
    if (bits != 24 || dataOffset < 0 || dataBytes / 3 != data.Length)
        throw new InvalidOperationException("Unexpected source PCM shape: " + key);
    float maxDifference = 0, peak = 0;
    for (int i = 0; i < data.Length; i++)
    {
        var pos = dataOffset + i * 3;
        int pcm = sourceBytes[pos] | (sourceBytes[pos + 1] << 8) | (sourceBytes[pos + 2] << 16);
        if ((pcm & 0x800000) != 0) pcm |= unchecked((int)0xff000000);
        maxDifference = Math.Max(maxDifference, Math.Abs(data[i] - pcm / 8388608f));
        peak = Math.Max(peak, Math.Abs(data[i]));
    }
    if (maxDifference > 1f / 32768f + 0.0000002f)
        throw new InvalidOperationException("Unity PCM mismatch: " + key + " difference=" + maxDifference);
    report.Add(new JObject {
        ["name"] = key, ["guid"] = guid, ["sample_rate"] = clip.frequency,
        ["channels"] = clip.channels, ["frames"] = clip.samples, ["seconds"] = clip.length,
        ["resources_load_passed"] = Resources.Load<AudioClip>("Audio/Harbor/" + key) != null,
        ["meta_unchanged"] = metaBefore == metaAfter, ["pcm_peak"] = peak,
        ["max_pcm_difference"] = maxDifference, ["pcm_within_16bit_quantization"] = true,
        ["decompress_on_load"] = importer.defaultSampleSettings.loadType == AudioClipLoadType.DecompressOnLoad,
        ["pcm_import"] = importer.defaultSampleSettings.compressionFormat == AudioCompressionFormat.PCM
    });
}
File.Copy(Path.Combine(evidence, "approved-voices.next.json"), Path.Combine(root, "tools/approved_harbor_voices.json"), true);
File.Copy(Path.Combine(evidence, "asset-manifest.next.json"), Path.Combine(root, "Assets/_Project/Resources/Audio/Harbor/manifest.json"), true);
AssetDatabase.ImportAsset("Assets/_Project/Resources/Audio/Harbor/manifest.json", ImportAssetOptions.ForceSynchronousImport);
File.WriteAllText(Path.Combine(evidence, "unity-import-verification.json"), report.ToString());
return report;
}
}
