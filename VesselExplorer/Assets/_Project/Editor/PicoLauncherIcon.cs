#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace VesselExplorer.EditorTools
{
    /// <summary>Keep the PICO app-library icon in both Unity builds and Android exports.</summary>
    public sealed class PicoLauncherIcon : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10000;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var root = Directory.GetParent(Application.dataPath).FullName;
            var module = new DirectoryInfo(path);
            // Unity passes the unityLibrary directory. The app entry is in launcher.
            var gradle = module.Name == "unityLibrary" ? module.Parent.FullName : module.FullName;
            WriteIcon(root, Path.Combine(gradle, "launcher", "src", "main"));
        }

        internal static void WriteIcon(string project, string main)
        {
            var manifest = Path.Combine(main, "AndroidManifest.xml");
            if (!File.Exists(manifest))
                throw new BuildFailedException("Missing launcher manifest: " + manifest);
            var xml = XDocument.Load(manifest);
            var app = xml.Root?.Element("application");
            if (app == null) throw new BuildFailedException("Missing launcher application.");
            XNamespace android = "http://schemas.android.com/apk/res/android";
            const string icon = "@mipmap/ic_spatial_launcher";
            var artwork = Path.Combine(project, "Assets", "_Project", "Art", "VesselExplorer.png");
            var generated = Path.Combine(project, "Tools", "PicoIcon");
            void Copy(string source, string relative)
            {
                var destination = Path.Combine(main, "res", relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(source, destination, true);
            }
            // One opaque layer. Its composition is pixel-identical to the fallback.
            Copy(artwork, "drawable/icon_3d_layer_0.png");
            Copy(artwork, "mipmap-xxxhdpi/ic_spatial_launcher.png");
            Copy(Path.Combine(generated, "icon_3d_sdf_0.png"), "drawable/icon_3d_sdf_0.png");
            Copy(Path.Combine(generated, "drawables_3d.xml"), "values/drawables_3d.xml");

            app.SetAttributeValue(android + "icon", icon);
            app.SetAttributeValue(android + "roundIcon", icon);
            foreach (var key in new[] { "icon.3d.list", "icon.sdf.list" })
            {
                app.Elements("meta-data").Where(e => (string)e.Attribute(android + "name") == key).Remove();
                app.Add(new XElement("meta-data", new XAttribute(android + "name", key),
                    new XAttribute(android + "resource", "@array/" + key.Replace('.', '_'))));
            }
            xml.Save(manifest);
        }
    }
}
#endif
