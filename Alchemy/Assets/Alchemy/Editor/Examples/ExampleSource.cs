using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;

namespace Alchemy.Editor.Examples
{
    // The preview and the component export share the compiled example's actual source.
    internal sealed class ExampleSource
    {
        static readonly Regex Keywords = new Regex(@"\b(public|private|protected|internal|class|struct|enum|void|bool|int|float|string|double|long|short|byte|static|readonly|const|new|true|false|null|return|using|namespace|partial|sealed|get|set|nameof|typeof)\b");
        static readonly Regex Tokens = new Regex(@"//[^\n]*|/\*[\s\S]*?\*/|@""(?:""""|[^""])*""|""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*'|\b\w+\b|[{}]", RegexOptions.Compiled);
        static readonly Dictionary<Type, ExampleSource> Cache = new Dictionary<Type, ExampleSource>();
        readonly string imports;
        readonly string classAttributes;
        readonly bool partial;

        internal ExampleSource(string className, string body, string imports, string classAttributes = "", bool partial = false)
        {
            ClassName = className;
            Body = body;
            this.imports = imports;
            this.classAttributes = classAttributes;
            this.partial = partial;
        }

        public string ClassName { get; }
        public string Body { get; }
        public string Component => WithClassName(ClassName);

        public static ExampleSource For(Type type)
        {
            if (Cache.TryGetValue(type, out var cached)) return cached;
            string folder = AssetDatabase.GUIDToAssetPath("b66cbd06167147778eec84305bbfc885");
            if (string.IsNullOrEmpty(folder)) throw new InvalidOperationException("The Alchemy example sources could not be located.");
            foreach (string guid in AssetDatabase.FindAssets("t:MonoScript", new[] { folder }))
            {
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
                if (script == null || !TryRead(type, script.text, out var source)) continue;
                Cache.Add(type, source);
                return source;
            }
            throw new InvalidOperationException("No example source was found for " + type.FullName);
        }

        static bool TryRead(Type type, string script, out ExampleSource result)
        {
            result = null;
            script = script.Replace("\r\n", "\n");
            var declaration = Regex.Match(script, @"\bclass\s+" + Regex.Escape(type.Name) + @"\s*:\s*(?:UnityEngine\.)?ScriptableObject\s*\{");
            if (!declaration.Success) return false;
            int start = declaration.Index + declaration.Length;
            int depth = 1;
            for (var match = Tokens.Match(script, start); match.Success; match = match.NextMatch())
            {
                if (match.Value == "{") depth++;
                if (match.Value != "}" || --depth != 0) continue;
                // Count indentation before trimming the first nonempty line.
                string[] lines = script.Substring(start, match.Index - start).Trim('\n', '\r').Split('\n');
                int indentation = lines.Where(line => !string.IsNullOrWhiteSpace(line)).Select(line => line.Length - line.TrimStart().Length).DefaultIfEmpty(0).Min();
                string body = string.Join("\n", lines.Select(line => line.Length >= indentation ? line.Substring(indentation).TrimEnd() : "")).TrimEnd();
                string imports = string.Join("\n", Regex.Matches(script, @"(?m)^using [\w.]+;").Cast<Match>().Select(m => m.Value).Where(i => !i.StartsWith("using UnityEditor", StringComparison.Ordinal) && !i.StartsWith("using Alchemy.Editor", StringComparison.Ordinal)));
                // Preserve runtime class attributes when converting the preview to a component.
                bool serialized = type.GetCustomAttributes(false).Any(a => a.GetType().FullName == "Alchemy.Serialization.AlchemySerializeAttribute");
                if (serialized && !imports.Contains("using Alchemy.Serialization;")) imports += "\nusing Alchemy.Serialization;";
                string attributes = type.IsDefined(typeof(Alchemy.Inspector.HideScriptFieldAttribute), true) ? "[Alchemy.Inspector.HideScriptField]\n" : "";
                if (type.IsDefined(typeof(Alchemy.Inspector.SearchableAttribute), true)) attributes += "[Alchemy.Inspector.Searchable]\n";
                if (serialized) attributes += "[Alchemy.Serialization.AlchemySerialize]\n";
                result = new ExampleSource(type.Name, body, imports, attributes, serialized);
                return true;
            }
            return false;
        }

        public string WithClassName(string name)
        {
            string contents = string.Join("\n", Body.Split('\n').Select(line => line.Length == 0 ? "" : "    " + line));
            string identifier = name == ClassName ? name : "@" + name;
            return imports + "\n\n" + classAttributes + "public " + (partial ? "partial " : "") + "class " + identifier + " : MonoBehaviour\n{\n" + contents + "\n}\n";
        }

        public static bool IsComponentName(string value) => Regex.IsMatch(value, @"^[\p{L}_][\p{L}\p{Nd}_]*$");

        public void SaveComponent()
        {
            string path = EditorUtility.SaveFilePanelInProject("Save Component Script", ClassName, "cs", "Choose a folder for the example component.");
            if (string.IsNullOrEmpty(path)) return;
            string className = Path.GetFileNameWithoutExtension(path);
            if (!IsComponentName(className))
            {
                EditorUtility.DisplayDialog("Save Component Script", "Choose a file name that is a valid C# class name.", "OK");
                return;
            }
            File.WriteAllText(path, WithClassName(className));
            AssetDatabase.ImportAsset(path);
        }

        public static string Highlight(string source, bool dark)
        {
            // TextCore recognizes formatting tags rather than HTML entities.
            string Escape(string value) => value.Replace("<", "<noparse><</noparse>");
            var output = new System.Text.StringBuilder();
            int next = 0;
            foreach (Match token in Tokens.Matches(source))
            {
                string s = token.Value;
                string color = s.StartsWith("/", StringComparison.Ordinal) ? (dark ? "#70A55A" : "#396A29")
                    : s.StartsWith("\"", StringComparison.Ordinal) || s.StartsWith("@\"", StringComparison.Ordinal) || s.StartsWith("'", StringComparison.Ordinal) ? (dark ? "#D69D85" : "#9B4433")
                    : Keywords.IsMatch(s) ? (dark ? "#569CD6" : "#174D95")
                    : char.IsUpper(s[0]) ? (dark ? "#4EC9B0" : "#087366") : null;
                output.Append(Escape(source.Substring(next, token.Index - next)));
                if (color != null) output.Append("<color=").Append(color).Append('>');
                output.Append(Escape(s));
                if (color != null) output.Append("</color>");
                next = token.Index + token.Length;
            }
            return output.Append(Escape(source.Substring(next))).ToString();
        }
    }
}
