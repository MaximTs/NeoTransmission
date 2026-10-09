using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Resources;
using System.Text;
using Jayrock.Json;
using Jayrock.Json.Conversion;
using NeoTransmission.Forms;
using NeoTransmission.Settings;

namespace NeoTransmission.Tests
{
    internal class Program
    {
        private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly Type application = typeof(MainWindow).Assembly.GetType("NeoTransmission.Program");

        [STAThread]
        private static int Main()
        {
            try
            {
                new Program().Run();
                Console.WriteLine("PASS: .NET 10 startup, resources, languages, settings, paths and HTTP.");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                return 1;
            }
        }

        private void Run()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            LocalSettings settings = (LocalSettings)application.GetProperty("Settings").GetValue(null);
            settings.DefaultLocalStore = new MemorySettingsStore();
            settings.Locale = "ru-RU";
            settings.UseLocalCookies = false;
            TransmissionServer server = new TransmissionServer { Host = "127.0.0.1", Port = 9091, Username = "test", Password = "test-password" };
            server.SambaShareMappings.Add(@"D:\", @"M:\");
            server.SambaShareMappings.Add("/downloads/", @"M:\");
            settings.Servers.Add("Test", server);
            settings.CurrentProfile = "Test";
            CheckSettings(settings);
            CheckPaths();
            CheckHttp();
            using MainWindow form = new MainWindow();
            application.GetProperty("Form").GetSetMethod(true).Invoke(null, new object[] { form });
            Type taskbarType = application.Assembly.GetType("NeoTransmission.TaskbarHelper");
            object taskbar = Activator.CreateInstance(taskbarType, true);
            typeof(MainWindow).GetField("_taskbar", InstanceFields).SetValue(form, taskbar);
            CheckLanguages(form);
            using LocalSettingsDialog settingsDialog = new LocalSettingsDialog();
            using Form aboutDialog = (Form)Activator.CreateInstance(application.Assembly.GetType("NeoTransmission.Forms.AboutDialog"), true);
        }

        private void CheckSettings(LocalSettings settings)
        {
            string json = JsonConvert.ExportToString(settings.SaveToJson());
            LocalSettings restored = new LocalSettings((JsonObject)JsonConvert.Import(json));
            if (restored.CurrentProfile != "Test" || restored.Current.Host != "127.0.0.1" || restored.Current.Port != 9091)
                throw new Exception("Connection settings changed during serialization.");
            if (restored.Current.Password != "test-password")
                throw new Exception("Saved password compatibility failed.");
            if (restored.Locale != "ru-RU" || restored.Current.SambaShareMappings[@"D:\"] != @"M:\")
                throw new Exception("Language or Windows path mapping changed during serialization.");
        }

        private void CheckPaths()
        {
            Type toolbox = application.Assembly.GetType("NeoTransmission.Toolbox");
            MethodInfo combine = toolbox.GetMethod("CombineRemotePath");
            MethodInfo convert = toolbox.GetMethod("ConvertUnixPathToWinPath");
            if ((string)convert.Invoke(null, new object[] { @"D:\Movies/film.mkv" }) != @"M:\Movies\film.mkv")
                throw new Exception("Windows path mapping failed.");
            if ((string)convert.Invoke(null, new object[] { "/downloads/film.mkv" }) != @"M:\film.mkv")
                throw new Exception("Unix path mapping failed.");
            if ((string)combine.Invoke(null, new object[] { @"D:\Movies", "film.mkv" }) != @"D:\Movies\film.mkv")
                throw new Exception("Windows path composition failed.");
            if ((string)combine.Invoke(null, new object[] { "/downloads", "film.mkv" }) != "/downloads/film.mkv")
                throw new Exception("Unix path composition failed.");
        }

        private void CheckHttp()
        {
            using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            Task response = Task.Run(async () =>
            {
                using TcpClient connection = await listener.AcceptTcpClientAsync();
                using NetworkStream stream = connection.GetStream();
                using StreamReader reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);
                while (!string.IsNullOrEmpty(await reader.ReadLineAsync())) { }
                byte[] bytes = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
                await stream.WriteAsync(bytes);
            });
            using TransmissionWebClient client = new TransmissionWebClient(true, false);
            string result = client.DownloadStringTaskAsync(new Uri($"http://127.0.0.1:{port}/transmission/rpc")).WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
            response.WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
            if (result != "{}")
                throw new Exception("HTTP response changed.");
        }

        private void CheckLanguages(MainWindow form)
        {
            Type type = typeof(MainWindow);
            ToolStripMenuItem menu = (ToolStripMenuItem)type.GetField("languageToolStripMenuItem", InstanceFields).GetValue(form);
            TabControl tabs = (TabControl)type.GetField("torrentTabControl", InstanceFields).GetValue(form);
            object panel = type.GetField("generalTorrentInfo", InstanceFields).GetValue(form);
            ResourceManager resources = new ResourceManager(type);
            ResourceManager panelResources = new ResourceManager(panel.GetType());
            foreach (string language in new[] { "en-US", "ru-RU", "en-US" })
            {
                CultureInfo culture = CultureInfo.GetCultureInfo(language);
                foreach (ToolStripItem item in menu.DropDownItems)
                {
                    if (item.Tag is CultureInfo itemCulture && itemCulture.Name == language)
                        item.PerformClick();
                }
                foreach (TabPage tab in tabs.TabPages)
                {
                    string expected = resources.GetString(tab.Name + ".Text", culture);
                    if (expected != null && tab.Text != expected)
                        throw new Exception("Tab translation failed: " + tab.Name);
                }
                foreach (string name in new[] { "timeElapsedLabel", "downloadedLabel" })
                {
                    Label label = (Label)panel.GetType().GetField(name, InstanceFields).GetValue(panel);
                    if (label.Text != panelResources.GetString(name + ".Text", culture))
                        throw new Exception("Panel translation failed: " + name);
                }
                panel.GetType().GetProperty("Downloaded").SetValue(panel, "2.05 GB");
                panel.GetType().GetMethod("ApplyCulture").Invoke(panel, new object[] { culture });
                if ((string)panel.GetType().GetProperty("Downloaded").GetValue(panel) != "2.05 GB" || (2.05).ToString("F2") != "2.05")
                    throw new Exception("Language switching changed data or number formatting.");
            }
            foreach (ToolStripItem item in menu.DropDownItems)
            {
                if (item.Tag is CultureInfo culture && culture.Name != "en-US")
                    application.Assembly.GetSatelliteAssembly(culture);
            }
            NotifyIcon icon = (NotifyIcon)type.GetField("notifyIcon", InstanceFields).GetValue(form);
            if (icon.ContextMenuStrip == null || icon.ContextMenuStrip.Items.Count == 0)
                throw new Exception("Tray menu was not created.");
        }

    }
}