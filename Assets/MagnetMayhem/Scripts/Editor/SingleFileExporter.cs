using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace MagnetMayhem.EditorTools
{
    // One self-contained html per ad network. framework/wasm/data get gzipped + base64'd and the
    // template turns them back into blob urls at runtime, so there are no extra requests.
    public static class SingleFileExporter
    {
        private const string EmbedMarker = "<!--MM_EMBED-->";
        private const string HeadMarker = "<!--MM_NETWORK_HEAD-->";
        private const long NetworkLimitBytes = 5L * 1024 * 1024;

        private static readonly Dictionary<string, string> Networks = new Dictionary<string, string>
        {
            // No network SDK: local testing, Mintegral, TikTok/Pangle style uploads.
            ["generic"] = "",
            // AppLovin, ironSource, Unity Ads, Vungle/Liftoff, Chartboost, AdColony...
            ["mraid"] = "<script src=\"mraid.js\"></script>",
            // Meta injects FbPlayableAd itself and forbids external scripts.
            ["meta"] = "",
            // Google Ads HTML5: ExitApi + ad.size declaration.
            ["google"] = "<meta name=\"ad.size\" content=\"width=320,height=480\">\n" +
                         "<script type=\"text/javascript\" src=\"https://tpc.googlesyndication.com/pagead/gadgets/html5/api/exitapi.js\"></script>"
        };

        public static string ExportAll(string buildDirectory, string outputDirectory)
        {
            var indexPath = Path.Combine(buildDirectory, "index.html");
            var buildFolder = Path.Combine(buildDirectory, "Build");
            if (!File.Exists(indexPath) || !Directory.Exists(buildFolder))
                throw new FileNotFoundException("No WebGL build found at " + buildDirectory);

            var html = File.ReadAllText(indexPath);
            if (!html.Contains(EmbedMarker))
                throw new InvalidOperationException("index.html was not made with the MagnetMayhem WebGL template.");

            var loader = File.ReadAllText(Find(buildFolder, ".loader.js"));
            var embed = new StringBuilder(4 * 1024 * 1024);
            embed.Append("<script>").Append(EscapeScript(loader)).Append("</script>\n");
            embed.Append("<script>window.MM_EMBEDDED={");
            AppendEntry(embed, "framework", Find(buildFolder, ".framework.js"), "application/javascript");
            embed.Append(',');
            AppendEntry(embed, "code", Find(buildFolder, ".wasm"), "application/wasm");
            embed.Append(',');
            AppendEntry(embed, "data", Find(buildFolder, ".data"), "application/octet-stream");
            embed.Append("};</script>");
            var page = html.Replace(EmbedMarker, embed.ToString());

            Directory.CreateDirectory(outputDirectory);
            var report = new StringBuilder("Single-file playables:\n");
            foreach (var network in Networks)
            {
                var output = Path.Combine(outputDirectory, "MagnetMayhem_" + network.Key + ".html");
                File.WriteAllText(output, page.Replace(HeadMarker, network.Value), new UTF8Encoding(false));
                var size = new FileInfo(output).Length;
                report.Append("  ").Append(Path.GetFileName(output)).Append("  ")
                    .Append((size / 1024f / 1024f).ToString("0.00")).Append(" MB")
                    .Append(size > NetworkLimitBytes ? "  (over the common 5 MB limit!)" : "").Append('\n');
            }

            return report.ToString();
        }

        private static string Find(string folder, string suffix)
        {
            var match = Directory.GetFiles(folder).FirstOrDefault(f => f.EndsWith(suffix, StringComparison.Ordinal));
            if (match == null) throw new FileNotFoundException("Missing *" + suffix + " in " + folder);
            return match;
        }

        private static void AppendEntry(StringBuilder sb, string key, string path, string mime)
        {
            var raw = File.ReadAllBytes(path);
            byte[] packed;
            using (var ms = new MemoryStream())
            {
                using (var gz = new GZipStream(ms, CompressionLevel.Optimal, true)) gz.Write(raw, 0, raw.Length);
                packed = ms.ToArray();
            }

            sb.Append(key).Append(":{type:\"").Append(mime).Append("\",gz:1,size:").Append(raw.Length)
                .Append(",b64:\"").Append(Convert.ToBase64String(packed)).Append("\"}");
        }

        // An inline script must not contain "</script".
        private static string EscapeScript(string js) => js.Replace("</script", "<\\/script");
    }
}
