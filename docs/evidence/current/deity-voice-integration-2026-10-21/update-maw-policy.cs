using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;

public static class MawNonverbalPolicy
{
    public static string Main()
    {
        const string path = "Assets/_Project/Resources/Audio/Harbor/manifest.json";
        var approval = JObject.Parse(File.ReadAllText("tools/approved_harbor_voices.json"));
        var manifest = JObject.Parse(File.ReadAllText(path));
        var clip = (JObject)manifest["clips"]["whisper_maw.wav"];
        clip["approved_source"] = approval["voices"]["whisper_maw"].DeepClone();
        clip["vocalization"] = approval["voices"]["whisper_maw"]["vocalization"].DeepClone();
        File.WriteAllText(path, manifest.ToString(Newtonsoft.Json.Formatting.Indented) + "\n");
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return "Maw metadata updated: future dialogue uses nonverbal vocalizations and Chinese subtitles.";
    }
}
