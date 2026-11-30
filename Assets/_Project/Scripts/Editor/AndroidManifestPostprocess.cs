using System.IO;
using System.Linq;
using System.Xml.Linq;
using PartyRoyale.Core;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace PartyRoyale.Editor
{
    /// <summary>
    /// Adds to the generated Android manifest: the App Link intent-filter for https://&lt;inviteDomain&gt;/j/..,
    /// INTERNET permission, and package visibility for the share targets (Facebook, Messenger, WhatsApp).
    /// </summary>
    public class AndroidManifestPostprocess : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;
        static readonly XNamespace A = "http://schemas.android.com/apk/res/android";

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<BackendConfig>(ConfigAssetBuilder.Folder + "/BackendConfig.asset");
            string domain = cfg != null ? cfg.inviteDomain : "YOUR_PROJECT.web.app";
            string prefix = cfg != null ? cfg.invitePath : "/j/";
            foreach (var file in Directory.GetFiles(path, "AndroidManifest.xml", SearchOption.AllDirectories)
                         .Where(f => !f.Contains("/build/")))
                Patch(file, domain, prefix);
        }

        static void Patch(string file, string domain, string prefix)
        {
            var doc = XDocument.Load(file);
            var root = doc.Root;
            if (root == null || root.Name != "manifest") return;
            bool changed = false;

            var launcher = root.Descendants("activity").FirstOrDefault(a =>
                a.Descendants("category").Any(c => (string)c.Attribute(A + "name") == "android.intent.category.LAUNCHER"));
            if (launcher != null && !launcher.Descendants("data").Any(d => (string)d.Attribute(A + "host") == domain))
            {
                launcher.Add(new XElement("intent-filter",
                    new XAttribute(A + "autoVerify", "true"),
                    new XElement("action", new XAttribute(A + "name", "android.intent.action.VIEW")),
                    new XElement("category", new XAttribute(A + "name", "android.intent.category.DEFAULT")),
                    new XElement("category", new XAttribute(A + "name", "android.intent.category.BROWSABLE")),
                    new XElement("data", new XAttribute(A + "scheme", "https"), new XAttribute(A + "host", domain),
                        new XAttribute(A + "pathPrefix", prefix.TrimEnd('/')))));
                changed = true;
            }

            if (launcher != null)
            {
                if (!root.Elements("uses-permission").Any(p => (string)p.Attribute(A + "name") == "android.permission.INTERNET"))
                {
                    root.AddFirst(new XElement("uses-permission", new XAttribute(A + "name", "android.permission.INTERNET")));
                    changed = true;
                }
                if (!root.Elements("queries").Any())
                {
                    var q = new XElement("queries");
                    foreach (var pkg in new[] { "com.facebook.katana", "com.facebook.orca", "com.whatsapp" })
                        q.Add(new XElement("package", new XAttribute(A + "name", pkg)));
                    root.Add(q);
                    changed = true;
                }
            }
            if (changed) doc.Save(file);
        }
    }
}
