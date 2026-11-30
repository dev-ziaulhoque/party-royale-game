using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace PartyRoyale.Editor
{
    /// <summary>
    /// Dev tool: writes the public API of installed third-party assemblies to build/api_&lt;Assembly&gt;.txt so code is
    /// written against the real installed SDK, not guessed names (working agreement).
    /// Batchmode: -executeMethod PartyRoyale.Editor.ApiDump.DumpFromArgs -apiAssemblies Firebase.Auth,Firebase.Firestore
    /// </summary>
    public static class ApiDump
    {
        public static void DumpFromArgs()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-apiAssemblies");
            if (i < 0 || i + 1 >= args.Length) { Debug.LogError("[PartyRoyale] -apiAssemblies missing"); return; }
            foreach (var name in args[i + 1].Split(',')) Dump(name.Trim());
        }

        public static void Dump(string assemblyName)
        {
            var asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == assemblyName);
            if (asm == null) { Debug.LogError("[PartyRoyale] Assembly not loaded: " + assemblyName); return; }
            var sb = new StringBuilder();
            Type[] types;
            try { types = asm.GetExportedTypes(); }
            catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null && t.IsPublic).ToArray(); }
            foreach (var t in types.OrderBy(t => t.FullName))
            {
                sb.Append(t.IsEnum ? "enum " : t.IsInterface ? "interface " : t.IsValueType ? "struct " : "class ").Append(t.FullName);
                if (t.BaseType != null && t.BaseType != typeof(object) && !t.IsEnum && !t.IsValueType) sb.Append(" : ").Append(t.BaseType.Name);
                sb.AppendLine();
                if (t.IsEnum) { sb.Append("  = ").AppendLine(string.Join(", ", Enum.GetNames(t))); continue; }
                const BindingFlags F = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
                foreach (var m in t.GetMembers(F))
                {
                    try
                    {
                        switch (m)
                        {
                            case MethodInfo mi when !mi.IsSpecialName:
                                sb.Append("  ").Append(mi.IsStatic ? "static " : "").Append(Short(mi.ReturnType)).Append(' ').Append(mi.Name)
                                  .Append('(').Append(string.Join(", ", mi.GetParameters().Select(p => Short(p.ParameterType) + " " + p.Name))).AppendLine(")");
                                break;
                            case PropertyInfo pi:
                                sb.Append("  prop ").Append(Short(pi.PropertyType)).Append(' ').Append(pi.Name).AppendLine(pi.CanWrite ? " {get;set;}" : " {get;}");
                                break;
                            case FieldInfo fi:
                                sb.Append("  field ").Append(fi.IsStatic ? "static " : "").Append(Short(fi.FieldType)).Append(' ').AppendLine(fi.Name);
                                break;
                            case EventInfo ei:
                                sb.Append("  event ").Append(Short(ei.EventHandlerType)).Append(' ').AppendLine(ei.Name);
                                break;
                            case ConstructorInfo ci:
                                sb.Append("  ctor(").Append(string.Join(", ", ci.GetParameters().Select(p => Short(p.ParameterType) + " " + p.Name))).AppendLine(")");
                                break;
                        }
                    }
                    catch (Exception) { /* skip members whose types cannot load */ }
                }
            }
            Directory.CreateDirectory("build");
            File.WriteAllText($"build/api_{assemblyName}.txt", sb.ToString());
            Debug.Log($"[PartyRoyale] API dump {assemblyName}: {types.Length} types");
        }

        static string Short(Type t)
        {
            if (t == null) return "?";
            if (!t.IsGenericType) return t.Name;
            var n = t.Name;
            int tick = n.IndexOf('`');
            if (tick > 0) n = n.Substring(0, tick);
            return n + "<" + string.Join(",", t.GetGenericArguments().Select(Short)) + ">";
        }
    }
}
