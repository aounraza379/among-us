using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace AmongUsChristmasTheme.Tests;

public sealed class NoRuntimeDiskIoTests
{
    private static readonly (string Name, Regex Pattern)[] DiskIoPatterns =
    {
        ("System.IO", new Regex(@"\bSystem\s*\.\s*IO\b", RegexOptions.Compiled)),
        ("File.", new Regex(@"\bFile\s*\.", RegexOptions.Compiled)),
        ("Directory.", new Regex(@"\bDirectory\s*\.", RegexOptions.Compiled)),
        ("FileInfo", new Regex(@"\bFileInfo\b", RegexOptions.Compiled)),
        ("DirectoryInfo", new Regex(@"\bDirectoryInfo\b", RegexOptions.Compiled)),
        ("FileStream", new Regex(@"\bFileStream\b", RegexOptions.Compiled)),
        ("StreamReader", new Regex(@"\bStreamReader\b", RegexOptions.Compiled)),
        ("StreamWriter", new Regex(@"\bStreamWriter\b", RegexOptions.Compiled)),
        ("BinaryReader", new Regex(@"\bBinaryReader\b", RegexOptions.Compiled)),
        ("BinaryWriter", new Regex(@"\bBinaryWriter\b", RegexOptions.Compiled)),
    };

    private static readonly (string Name, Regex Pattern)[] HotPathTexturePatterns =
    {
        ("ImageConversion.LoadImage", new Regex(@"\bImageConversion\s*\.\s*LoadImage\b", RegexOptions.Compiled)),
        ("new Texture2D", new Regex(@"\bnew\s+Texture2D\b", RegexOptions.Compiled)),
    };

    private static readonly HashSet<string> AllowlistedDiskIoMethods = new(StringComparer.Ordinal)
    {
        "SpriteCache.PreloadDirectory",
        "ThemeManager.LoadConfigFromDisk",
        "ThemeManager.LoadSingleThemeConfigFromDisk",
        "ThemeManager.ReloadActiveConfig",
    };

    private static readonly HashSet<string> AllowlistedUsingSystemIoFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        "SpriteCache.cs",
        "ThemeManager.cs",
    };

    private static readonly HashSet<string> ForbiddenHotPathMethods = new(StringComparer.Ordinal)
    {
        "Update",
        "FixedUpdate",
        "LateUpdate",
        "OnGUI",
        "Awake",
        "OnShipAwake",
        "OnLobbyStart",
        "OnHudStart",
        "UpdateCameraFollow",
        "DrawWindowContents",
        "UpdateFrameAnimations",
        "UpdateSwayAnimations",
        "UpdateTwinkleAnimations",
        "UpdateLuminousGlow",
    };

    private static readonly HashSet<string> ForbiddenHotPathTypes = new(StringComparer.Ordinal)
    {
        "ShipStatusAwakePatch",
        "HudManagerPatch",
        "LobbyBehaviourPatch",
        "MeetingHudPatch",
        "EndGameManagerPatch",
        "CompleteTaskPatch",
        "IntroCutscenePatch",
        "SkeldPropSpawner",
        "NewYear2027PropSpawner",
        "SceneAnchorResolver",
        "SabotageDetector",
        "MidnightCountdownState",
        "AnimationController",
        "WeatherSystem",
        "DebugInspector",
        "ChristmasTheme",
        "NewYear2027Theme",
        "NoneTheme",
    };

    [Fact]
    public void OnlyAllowlistedStartupAndReloadMethodsMayUseDiskIo_AndZeroIoOrTextureLoadsInHotPaths()
    {
        string repoRoot = SkeldConfigTests.FindRepoRoot();
        string coreDir = Path.Combine(repoRoot, "src", "Core");
        string themesDir = Path.Combine(repoRoot, "src", "Themes");

        Assert.True(Directory.Exists(coreDir), $"Expected Core source directory at '{coreDir}'.");

        var sourceFiles = new List<string>();
        sourceFiles.AddRange(Directory.GetFiles(coreDir, "*.cs", SearchOption.AllDirectories));
        if (Directory.Exists(themesDir))
        {
            sourceFiles.AddRange(Directory.GetFiles(themesDir, "*.cs", SearchOption.AllDirectories));
        }

        Assert.NotEmpty(sourceFiles);

        var violations = new List<string>();
        foreach (string filePath in sourceFiles.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            string relativePath = Path.GetRelativePath(repoRoot, filePath);
            string fileName = Path.GetFileName(filePath);
            string rawText = File.ReadAllText(filePath);
            violations.AddRange(AnalyzeSource(rawText, relativePath, fileName));
        }

        Assert.True(
            violations.Count == 0,
            "Runtime disk I/O / hot-path texture loading violations detected:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void StaticAnalyzer_IgnoresCommentsAndAllowsAllowlistedMethods_WhileCatchingViolations()
    {
        const string validSample = @"
using System.IO;
namespace Sample;
public class SpriteCache
{
    /// <summary>Note: never call File.ReadAllBytes in Update().</summary>
    public void PreloadDirectory(string dir)
    {
        var files = Directory.GetFiles(dir, ""*.png"");
        var bytes = File.ReadAllBytes(files[0]);
    }
    public void GetCached() { /* System.IO FileStream mentioned in comment */ }
}";
        Assert.Empty(AnalyzeSource(validSample, "src/Core/SpriteCache/SpriteCache.cs", "SpriteCache.cs"));

        const string badUpdateSample = @"
namespace Sample;
public class BadController
{
    private void Update()
    {
        var data = System.IO.File.ReadAllBytes(""x.png"");
        var tex = new Texture2D(2, 2);
        ImageConversion.LoadImage(tex, data);
    }
}";
        List<string> badUpdateViolations = AnalyzeSource(badUpdateSample, "src/Core/BadController.cs", "BadController.cs");
        Assert.Contains(badUpdateViolations, v => v.Contains("Update", StringComparison.Ordinal) && v.Contains("File.", StringComparison.Ordinal));
        Assert.Contains(badUpdateViolations, v => v.Contains("Update", StringComparison.Ordinal) && v.Contains("new Texture2D", StringComparison.Ordinal));
        Assert.Contains(badUpdateViolations, v => v.Contains("Update", StringComparison.Ordinal) && v.Contains("ImageConversion.LoadImage", StringComparison.Ordinal));

        const string badPatchSample = @"
namespace Sample;
public static class ShipStatusAwakePatch
{
    public static void Postfix()
    {
        _ = File.Exists(""skeld.json"");
    }
}";
        List<string> badPatchViolations = AnalyzeSource(badPatchSample, "src/Themes/Christmas/Patches/ShipStatusAwakePatch.cs", "ShipStatusAwakePatch.cs");
        Assert.Contains(badPatchViolations, v => v.Contains("ShipStatusAwakePatch", StringComparison.Ordinal) && v.Contains("File.", StringComparison.Ordinal));

        const string badGuiAndWeatherSample = @"
namespace Sample;
public class DebugInspector
{
    private void OnGUI()
    {
        var fi = new FileInfo(""skeld.json"");
    }
}
public class WeatherSystem
{
    public void UpdateCameraFollow()
    {
        var tex = new Texture2D(4, 4);
    }
}";
        List<string> guiWeatherViolations = AnalyzeSource(badGuiAndWeatherSample, "src/Core/Sample.cs", "Sample.cs");
        Assert.Contains(guiWeatherViolations, v => v.Contains("OnGUI", StringComparison.Ordinal) && v.Contains("FileInfo", StringComparison.Ordinal));
        Assert.Contains(guiWeatherViolations, v => v.Contains("UpdateCameraFollow", StringComparison.Ordinal) && v.Contains("new Texture2D", StringComparison.Ordinal));
    }

    internal static List<string> AnalyzeSource(string rawSource, string displayPath, string fileName)
    {
        string stripped = StripCommentsAndStringsPreservingLines(rawSource);
        var violations = new List<string>();

        List<MethodSpan> methods = ExtractMethodSpans(stripped);
        List<TypeSpan> types = ExtractTypeSpans(stripped);

        // 1. Check strict disk I/O allowlist across entire stripped file
        foreach ((string tokenName, Regex regex) in DiskIoPatterns)
        {
            foreach (Match match in regex.Matches(stripped))
            {
                if (tokenName == "System.IO" && IsUsingSystemIoDirective(stripped, match.Index))
                {
                    if (!AllowlistedUsingSystemIoFiles.Contains(fileName))
                    {
                        int line = GetLineNumber(stripped, match.Index);
                        violations.Add($"{displayPath}:{line}: 'using System.IO' is only allowed in SpriteCache.cs and ThemeManager.cs.");
                    }

                    continue;
                }

                MethodSpan? enclosingMethod = FindEnclosingMethod(methods, match.Index);
                string qualifiedMethod = enclosingMethod is not null
                    ? $"{enclosingMethod.TypeName}.{enclosingMethod.MethodName}"
                    : "<type-or-file-scope>";

                if (!AllowlistedDiskIoMethods.Contains(qualifiedMethod))
                {
                    int line = GetLineNumber(stripped, match.Index);
                    violations.Add($"{displayPath}:{line}: Disallowed disk I/O reference '{tokenName}' in '{qualifiedMethod}'.");
                }
            }
        }

        // 2. Check zero disk I/O, ImageConversion.LoadImage, or new Texture2D inside forbidden hot-path methods and types
        var allHotPathPatterns = DiskIoPatterns.Concat(HotPathTexturePatterns);
        foreach ((string tokenName, Regex regex) in allHotPathPatterns)
        {
            foreach (Match match in regex.Matches(stripped))
            {
                MethodSpan? enclosingMethod = FindEnclosingMethod(methods, match.Index);
                if (enclosingMethod is not null && ForbiddenHotPathMethods.Contains(enclosingMethod.MethodName))
                {
                    int line = GetLineNumber(stripped, match.Index);
                    violations.Add($"{displayPath}:{line}: Forbidden hot-path reference '{tokenName}' inside method '{enclosingMethod.TypeName}.{enclosingMethod.MethodName}'.");
                    continue;
                }

                TypeSpan? enclosingType = FindEnclosingType(types, match.Index);
                if (enclosingType is not null && ForbiddenHotPathTypes.Contains(enclosingType.TypeName))
                {
                    int line = GetLineNumber(stripped, match.Index);
                    violations.Add($"{displayPath}:{line}: Forbidden hot-path reference '{tokenName}' inside type '{enclosingType.TypeName}'.");
                }
            }
        }

        return violations;
    }

    private static bool IsUsingSystemIoDirective(string stripped, int matchIndex)
    {
        int lineStart = stripped.LastIndexOf('\n', Math.Max(0, matchIndex - 1)) + 1;
        int lineEnd = stripped.IndexOf('\n', matchIndex);
        if (lineEnd < 0)
        {
            lineEnd = stripped.Length;
        }

        string lineText = stripped.Substring(lineStart, lineEnd - lineStart).Trim();
        return Regex.IsMatch(lineText, @"^(global\s+)?using\s+System\s*\.\s*IO\s*;\s*$");
    }

    private static int GetLineNumber(string text, int index)
    {
        int line = 1;
        for (int i = 0; i < index && i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                line++;
            }
        }

        return line;
    }

    private static MethodSpan? FindEnclosingMethod(List<MethodSpan> methods, int index)
    {
        MethodSpan? best = null;
        foreach (MethodSpan method in methods)
        {
            if (index >= method.BodyStart && index <= method.BodyEnd)
            {
                if (best is null || (method.BodyEnd - method.BodyStart) < (best.BodyEnd - best.BodyStart))
                {
                    best = method;
                }
            }
        }

        return best;
    }

    private static TypeSpan? FindEnclosingType(List<TypeSpan> types, int index)
    {
        TypeSpan? best = null;
        foreach (TypeSpan type in types)
        {
            if (index >= type.BodyStart && index <= type.BodyEnd)
            {
                if (best is null || (type.BodyEnd - type.BodyStart) < (best.BodyEnd - best.BodyStart))
                {
                    best = type;
                }
            }
        }

        return best;
    }

    /// <summary>
    /// Replaces comments, strings (normal, verbatim, interpolated, raw), and char literals with spaces while keeping '\n'.
    /// </summary>
    internal static string StripCommentsAndStringsPreservingLines(string source)
    {
        var sb = new StringBuilder(source.Length);
        int i = 0;
        int n = source.Length;

        while (i < n)
        {
            char c = source[i];
            char next = i + 1 < n ? source[i + 1] : '\0';

            // Single-line comment //
            if (c == '/' && next == '/')
            {
                sb.Append("  ");
                i += 2;
                while (i < n && source[i] != '\n')
                {
                    sb.Append(source[i] == '\r' ? '\r' : ' ');
                    i++;
                }

                continue;
            }

            // Multi-line comment /* ... */
            if (c == '/' && next == '*')
            {
                sb.Append("  ");
                i += 2;
                while (i < n)
                {
                    if (source[i] == '*' && i + 1 < n && source[i + 1] == '/')
                    {
                        sb.Append("  ");
                        i += 2;
                        break;
                    }

                    sb.Append(source[i] == '\n' || source[i] == '\r' ? source[i] : ' ');
                    i++;
                }

                continue;
            }

            // Raw string literal """ ... """ (or more quotes)
            if (c == '"' && next == '"' && i + 2 < n && source[i + 2] == '"')
            {
                int quoteCount = 0;
                while (i < n && source[i] == '"')
                {
                    sb.Append(' ');
                    quoteCount++;
                    i++;
                }

                while (i < n)
                {
                    if (source[i] == '"')
                    {
                        int closeCount = 0;
                        while (i < n && source[i] == '"')
                        {
                            sb.Append(' ');
                            closeCount++;
                            i++;
                        }

                        if (closeCount >= quoteCount)
                        {
                            break;
                        }
                    }
                    else
                    {
                        sb.Append(source[i] == '\n' || source[i] == '\r' ? source[i] : ' ');
                        i++;
                    }
                }

                continue;
            }

            // Verbatim string @"..." or $@"..." or @$"..."
            if ((c == '@' && next == '"') ||
                ((c == '$' && next == '@' || c == '@' && next == '$') && i + 2 < n && source[i + 2] == '"'))
            {
                while (source[i] != '"')
                {
                    sb.Append(' ');
                    i++;
                }

                sb.Append(' ');
                i++; // opening "

                while (i < n)
                {
                    if (source[i] == '"')
                    {
                        sb.Append(' ');
                        i++;
                        if (i < n && source[i] == '"')
                        {
                            sb.Append(' ');
                            i++;
                            continue;
                        }

                        break;
                    }

                    sb.Append(source[i] == '\n' || source[i] == '\r' ? source[i] : ' ');
                    i++;
                }

                continue;
            }

            // Normal or interpolated string "..." or $"..."
            if (c == '"' || (c == '$' && next == '"'))
            {
                if (c == '$')
                {
                    sb.Append(' ');
                    i++;
                }

                sb.Append(' ');
                i++; // opening "

                while (i < n)
                {
                    if (source[i] == '\\' && i + 1 < n)
                    {
                        sb.Append("  ");
                        i += 2;
                        continue;
                    }

                    if (source[i] == '"')
                    {
                        sb.Append(' ');
                        i++;
                        break;
                    }

                    sb.Append(source[i] == '\n' || source[i] == '\r' ? source[i] : ' ');
                    i++;
                }

                continue;
            }

            // Char literal '...'
            if (c == '\'')
            {
                sb.Append(' ');
                i++;
                while (i < n)
                {
                    if (source[i] == '\\' && i + 1 < n)
                    {
                        sb.Append("  ");
                        i += 2;
                        continue;
                    }

                    if (source[i] == '\'')
                    {
                        sb.Append(' ');
                        i++;
                        break;
                    }

                    sb.Append(source[i] == '\n' || source[i] == '\r' ? source[i] : ' ');
                    i++;
                }

                continue;
            }

            sb.Append(c);
            i++;
        }

        return sb.ToString();
    }

    private sealed record TypeSpan(string TypeName, int BodyStart, int BodyEnd);

    private sealed record MethodSpan(string TypeName, string MethodName, int BodyStart, int BodyEnd);

    private static List<TypeSpan> ExtractTypeSpans(string stripped)
    {
        var result = new List<TypeSpan>();
        var typeRegex = new Regex(@"\b(class|struct|record|interface)\s+([A-Za-z_][A-Za-z0-9_]*)[^{;]*\{", RegexOptions.Compiled);

        foreach (Match match in typeRegex.Matches(stripped))
        {
            string typeName = match.Groups[2].Value;
            int openBrace = match.Index + match.Length - 1;
            int closeBrace = FindMatchingBrace(stripped, openBrace);
            if (closeBrace > openBrace)
            {
                result.Add(new TypeSpan(typeName, openBrace, closeBrace));
            }
        }

        return result;
    }

    private static List<MethodSpan> ExtractMethodSpans(string stripped)
    {
        List<TypeSpan> types = ExtractTypeSpans(stripped);
        var result = new List<MethodSpan>();

        // Matches method signatures ending in '{' or '=>' (skipping control-flow keywords)
        var methodRegex = new Regex(
            @"(?:^|[;\}\]\s])(?:public|private|protected|internal|static|virtual|override|sealed|abstract|async|extern|unsafe|new|partial|\s)+[A-Za-z_][A-Za-z0-9_<>,\.\[\]\?\s]*\s+([A-Za-z_][A-Za-z0-9_]*)\s*(?:<[^>]+>)?\s*\([^;{}]*\)\s*(?:where\s+[^{;=]+)?(\{|=>)",
            RegexOptions.Compiled);

        foreach (Match match in methodRegex.Matches(stripped))
        {
            string methodName = match.Groups[1].Value;
            if (methodName is "if" or "for" or "foreach" or "while" or "switch" or "using" or "lock" or "catch" or "nameof" or "typeof")
            {
                continue;
            }

            string delimiter = match.Groups[2].Value;
            int bodyStart = match.Index + match.Length - delimiter.Length;
            int bodyEnd;

            if (delimiter == "{")
            {
                bodyEnd = FindMatchingBrace(stripped, bodyStart);
            }
            else
            {
                bodyEnd = FindStatementEnd(stripped, bodyStart + 2);
            }

            if (bodyEnd > bodyStart)
            {
                TypeSpan? enclosingType = FindEnclosingType(types, match.Index);
                string typeName = enclosingType?.TypeName ?? "<global>";
                result.Add(new MethodSpan(typeName, methodName, bodyStart, bodyEnd));
            }
        }

        return result;
    }

    private static int FindMatchingBrace(string text, int openBraceIndex)
    {
        int depth = 0;
        for (int i = openBraceIndex; i < text.Length; i++)
        {
            if (text[i] == '{')
            {
                depth++;
            }
            else if (text[i] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return i;
                }
            }
        }

        return text.Length - 1;
    }

    private static int FindStatementEnd(string text, int startIndex)
    {
        int braceDepth = 0;
        for (int i = startIndex; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '{')
            {
                braceDepth++;
            }
            else if (c == '}')
            {
                if (braceDepth > 0)
                {
                    braceDepth--;
                }
            }
            else if (c == ';' && braceDepth == 0)
            {
                return i;
            }
        }

        return text.Length - 1;
    }
}
