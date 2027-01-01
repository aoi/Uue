using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Uue.Editor
{
    /// <summary>Builds the C# / UXML / USS boilerplate for one Uue component.</summary>
    public static class UueComponentTemplate
    {
        static readonly Regex ComponentName = new Regex(@"^[A-Z][A-Za-z0-9]*$", RegexOptions.Compiled);
        static readonly Regex NamespaceName = new Regex(@"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$", RegexOptions.Compiled);
        static readonly Regex NamespaceDeclaration = new Regex(@"^\s*namespace\s+([A-Za-z_][A-Za-z0-9_.]*)", RegexOptions.Compiled | RegexOptions.Multiline);

        public static bool IsValidComponentName(string name)
        {
            return !string.IsNullOrEmpty(name) && ComponentName.IsMatch(name);
        }

        public static bool IsValidNamespace(string ns)
        {
            return string.IsNullOrEmpty(ns) || NamespaceName.IsMatch(ns);
        }

        public static string NormalizeComponentName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
                return string.Empty;

            string name = Path.GetFileNameWithoutExtension(rawName.Trim());
            return name;
        }

        public static string FindNamespace(string directory)
        {
            string current = directory;
            while (!string.IsNullOrEmpty(current) && Directory.Exists(current))
            {
                foreach (string scriptPath in Directory.GetFiles(current, "*.cs"))
                {
                    string ns = ReadNamespace(scriptPath);
                    if (!string.IsNullOrEmpty(ns))
                        return ns;
                }

                string folderName = Path.GetFileName(current);
                if (folderName == "Assets" || folderName == "Packages")
                    break;

                current = Path.GetDirectoryName(current);
            }

            return string.Empty;
        }

        public static string BuildScript(string componentName, string ns)
        {
            var builder = new StringBuilder();
            builder.AppendLine("using Uue;");
            builder.AppendLine("using UnityEngine.UIElements;");
            builder.AppendLine();

            if (!string.IsNullOrEmpty(ns))
            {
                builder.AppendLine("namespace " + ns);
                builder.AppendLine("{");
                AppendScriptBody(builder, componentName, "    ");
                builder.AppendLine("}");
            }
            else
            {
                AppendScriptBody(builder, componentName, string.Empty);
            }

            return builder.ToString();
        }

        public static string BuildUxml(string componentName, string ns)
        {
            string typeName = string.IsNullOrEmpty(ns) ? componentName : ns + "." + componentName;
            string block = UueElement.ToElementName(componentName);
            return
                "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\" editor-extension-mode=\"False\">" + Environment.NewLine +
                "    <Style src=\"" + componentName + ".uss\" />" + Environment.NewLine +
                "    <" + typeName + " class=\"" + block + "\">" + Environment.NewLine +
                "    </" + typeName + ">" + Environment.NewLine +
                "</ui:UXML>" + Environment.NewLine;
        }

        public static string BuildUss(string componentName)
        {
            string block = UueElement.ToElementName(componentName);
            return "." + block + " {" + Environment.NewLine + "}" + Environment.NewLine;
        }

        static void AppendScriptBody(StringBuilder builder, string componentName, string indent)
        {
            builder.AppendLine(indent + "[UxmlElement]");
            builder.AppendLine(indent + "public partial class " + componentName + " : UueElement");
            builder.AppendLine(indent + "{");
            builder.AppendLine(indent + "    protected override void OnAttach()");
            builder.AppendLine(indent + "    {");
            builder.AppendLine(indent + "    }");
            builder.AppendLine(indent + "}");
        }

        static string ReadNamespace(string scriptPath)
        {
            try
            {
                Match match = NamespaceDeclaration.Match(File.ReadAllText(scriptPath));
                return match.Success ? match.Groups[1].Value : string.Empty;
            }
            catch (IOException)
            {
                return string.Empty;
            }
        }
    }
}
