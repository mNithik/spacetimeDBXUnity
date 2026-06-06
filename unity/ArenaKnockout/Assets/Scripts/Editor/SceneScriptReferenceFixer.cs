#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ArenaKnockout.Editor;

/// <summary>
/// Replaces embedded MonoScript fileID refs in .unity YAML with proper script GUIDs.
/// Unity 6000.4 sometimes saves local MonoScript stubs that show as missing scripts at runtime.
/// </summary>
public static class SceneScriptReferenceFixer
{
    public static int FixSceneFile(string sceneAssetPath)
    {
        var fullPath = Path.GetFullPath(sceneAssetPath);
        if (!File.Exists(fullPath))
        {
            Debug.LogWarning($"Scene not found: {sceneAssetPath}");
            return 0;
        }

        var lines = new List<string>(File.ReadAllLines(fullPath));
        var fileIdToClass = ParseEmbeddedMonoScripts(lines);
        if (fileIdToClass.Count == 0)
        {
            return 0;
        }

        var fileIdToGuid = new Dictionary<long, string>();
        foreach (var pair in fileIdToClass)
        {
            var guid = FindScriptGuid(pair.Value);
            if (!string.IsNullOrEmpty(guid))
            {
                fileIdToGuid[pair.Key] = guid;
            }
            else
            {
                Debug.LogWarning($"SceneScriptReferenceFixer: no GUID for class '{pair.Value}'");
            }
        }

        var replacements = 0;
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (!TryParseLocalScriptRef(line, out var fileId))
            {
                continue;
            }

            if (!fileIdToGuid.TryGetValue(fileId, out var guid))
            {
                continue;
            }

            lines[i] = $"  m_Script: {{fileID: 11500000, guid: {guid}, type: 3}}";
            replacements++;
        }

        RemoveEmbeddedMonoScriptBlocks(lines, fileIdToClass.Keys);

        File.WriteAllLines(fullPath, lines, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        AssetDatabase.ImportAsset(sceneAssetPath, ImportAssetOptions.ForceUpdate);
        Debug.Log($"SceneScriptReferenceFixer: {sceneAssetPath} — {replacements} script ref(s) fixed, {fileIdToClass.Count} MonoScript stub(s) removed.");
        return replacements;
    }

    private static Dictionary<long, string> ParseEmbeddedMonoScripts(List<string> lines)
    {
        var result = new Dictionary<long, string>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (!lines[i].StartsWith("--- !u!115 &"))
            {
                continue;
            }

            if (!TryParseBlockFileId(lines[i], out var fileId))
            {
                continue;
            }

            for (var j = i + 1; j < lines.Count; j++)
            {
                if (lines[j].StartsWith("--- !u!"))
                {
                    break;
                }

                const string prefix = "  m_ClassName: ";
                if (lines[j].StartsWith(prefix, System.StringComparison.Ordinal))
                {
                    result[fileId] = lines[j].Substring(prefix.Length).Trim();
                    break;
                }
            }
        }

        return result;
    }

    private static void RemoveEmbeddedMonoScriptBlocks(List<string> lines, IEnumerable<long> fileIds)
    {
        var removeIds = new HashSet<long>(fileIds);
        var removeRanges = new List<(int start, int count)>();

        for (var i = 0; i < lines.Count; i++)
        {
            if (!lines[i].StartsWith("--- !u!115 &"))
            {
                continue;
            }

            if (!TryParseBlockFileId(lines[i], out var fileId) || !removeIds.Contains(fileId))
            {
                continue;
            }

            var start = i;
            var end = i + 1;
            while (end < lines.Count && !lines[end].StartsWith("--- !u!"))
            {
                end++;
            }

            removeRanges.Add((start, end - start));
            i = end - 1;
        }

        for (var r = removeRanges.Count - 1; r >= 0; r--)
        {
            lines.RemoveRange(removeRanges[r].start, removeRanges[r].count);
        }
    }

    private static bool TryParseLocalScriptRef(string line, out long fileId)
    {
        fileId = 0;
        var trimmed = line.TrimStart();
        const string prefix = "m_Script: {fileID: ";
        if (!trimmed.StartsWith(prefix, System.StringComparison.Ordinal) || trimmed.Contains("guid:"))
        {
            return false;
        }

        var close = trimmed.IndexOf('}');
        if (close < 0)
        {
            return false;
        }

        var idText = trimmed.Substring(prefix.Length, close - prefix.Length).Trim();
        return long.TryParse(idText, out fileId) && fileId != 11500000;
    }

    private static bool TryParseBlockFileId(string headerLine, out long fileId)
    {
        fileId = 0;
        const string prefix = "--- !u!115 &";
        if (!headerLine.StartsWith(prefix, System.StringComparison.Ordinal))
        {
            return false;
        }

        return long.TryParse(headerLine.Substring(prefix.Length).Trim(), out fileId);
    }

    private static string FindScriptGuid(string className)
    {
        foreach (var guid in AssetDatabase.FindAssets($"{className} t:MonoScript"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            var type = script?.GetClass();
            if (type != null && type.Name == className)
            {
                return guid;
            }
        }

        return null;
    }
}
#endif
