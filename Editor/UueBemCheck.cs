using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace Uue.Editor
{
    /// <summary>Checks that a component UXML/USS pair uses BEM names for local classes.</summary>
    public static class UueBemCheck
    {
        // Skip filename suffixes such as UueSampleCommon.uss.
        static readonly Regex UssClass = new Regex(@"(?<![A-Za-z0-9_./-])\.(-?[_a-zA-Z]+[_a-zA-Z0-9-]*)", RegexOptions.Compiled);
        static readonly Regex UxmlClass = new Regex(@"\bclass\s*=\s*(['""])(.*?)\1", RegexOptions.Compiled);
        static readonly Regex ImportPath = new Regex(@"@import\s+(?:url\(\s*)?['""]([^'""]+)['""]\s*\)?\s*;", RegexOptions.Compiled);
        static readonly Regex Comment = new Regex(@"/\*[\s\S]*?\*/", RegexOptions.Compiled);
        static readonly Regex BemToken = new Regex(@"^[a-z][a-z0-9-]*$", RegexOptions.Compiled);

        public static List<string> FindViolations(string block, string uxmlText, string ussText, IEnumerable<string> sharedClasses)
        {
            var shared = new HashSet<string>(sharedClasses ?? Array.Empty<string>(), StringComparer.Ordinal);
            var violations = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (string className in CollectLocalClasses(uxmlText, ussText))
            {
                if (!seen.Add(className))
                    continue;
                if (IsAllowed(className, block, shared))
                    continue;
                violations.Add(className);
            }

            violations.Sort(StringComparer.Ordinal);
            return violations;
        }

        public static HashSet<string> CollectSharedClasses(string ussPath, string ussText)
        {
            var shared = new HashSet<string>(StringComparer.Ordinal);
            CollectImportedClasses(ussPath, ussText, shared, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
            return shared;
        }

        public static bool IsComponentPair(string directory, string stem)
        {
            return File.Exists(Path.Combine(directory, stem + ".cs"))
                && File.Exists(Path.Combine(directory, stem + ".uxml"))
                && File.Exists(Path.Combine(directory, stem + ".uss"));
        }

        public static bool IsBemClass(string className, string block)
        {
            if (string.IsNullOrEmpty(className) || string.IsNullOrEmpty(block))
                return false;
            if (className == block)
                return true;

            string elementPrefix = block + "__";
            string blockModifierPrefix = block + "--";
            if (className.StartsWith(blockModifierPrefix, StringComparison.Ordinal))
                return BemToken.IsMatch(className.Substring(blockModifierPrefix.Length));

            if (!className.StartsWith(elementPrefix, StringComparison.Ordinal))
                return false;

            string rest = className.Substring(elementPrefix.Length);
            int modifierAt = rest.IndexOf("--", StringComparison.Ordinal);
            if (modifierAt < 0)
                return BemToken.IsMatch(rest);

            return BemToken.IsMatch(rest.Substring(0, modifierAt))
                && BemToken.IsMatch(rest.Substring(modifierAt + 2));
        }

        static bool IsAllowed(string className, string block, HashSet<string> shared)
        {
            if (className.StartsWith("unity-", StringComparison.Ordinal))
                return true;
            if (shared.Contains(className))
                return true;
            return IsBemClass(className, block);
        }

        static IEnumerable<string> CollectLocalClasses(string uxmlText, string ussText)
        {
            foreach (string className in CollectUssClasses(ussText))
                yield return className;
            foreach (string className in CollectUxmlClasses(uxmlText))
                yield return className;
        }

        public static IEnumerable<string> CollectUssClasses(string text)
        {
            if (string.IsNullOrEmpty(text))
                yield break;

            string source = Comment.Replace(text, " ");
            foreach (Match match in UssClass.Matches(source))
                yield return match.Groups[1].Value;
        }

        static IEnumerable<string> CollectUxmlClasses(string text)
        {
            if (string.IsNullOrEmpty(text))
                yield break;

            foreach (Match match in UxmlClass.Matches(text))
            {
                string[] parts = match.Groups[2].Value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                foreach (string part in parts)
                    yield return part;
            }
        }

        static void CollectImportedClasses(string fromPath, string text, HashSet<string> into, HashSet<string> seen)
        {
            if (string.IsNullOrEmpty(fromPath) || string.IsNullOrEmpty(text))
                return;

            string resolved = Path.GetFullPath(fromPath);
            if (!seen.Add(resolved))
                return;

            foreach (Match match in ImportPath.Matches(text))
            {
                string imported = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(fromPath) ?? "", match.Groups[1].Value));
                if (!File.Exists(imported))
                    continue;

                string importedText = File.ReadAllText(imported);
                foreach (string className in CollectUssClasses(importedText))
                    into.Add(className);
                CollectImportedClasses(imported, importedText, into, seen);
            }
        }
    }
}
