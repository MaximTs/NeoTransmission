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
                Console.WriteLine("PASS: .NET 10 startup, resources, languages, logs, settings, paths, GeoIP and HTTP.");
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
            Control.CheckForIllegalCrossThreadCalls = true;
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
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
            CheckGeoIp();
            using MainWindow form = new MainWindow();
            application.GetProperty("Form").GetSetMethod(true).Invoke(null, new object[] { form });
            Type taskbarType = application.Assembly.GetType("NeoTransmission.TaskbarHelper");
            object taskbar = Activator.CreateInstance(taskbarType, true);
            typeof(MainWindow).GetField("_taskbar", InstanceFields).SetValue(form, taskbar);
            CheckLanguages(form);
            CheckLogs(form);
            using Form aboutDialog = (Form)Activator.CreateInstance(application.Assembly.GetType("NeoTransmission.Forms.AboutDialog"), true);
            CheckRemoval(form);
        }

        private void CheckGeoIp()
        {
            Type geoIp = application.Assembly.GetType("NeoTransmission.CustomControls.GeoIPCountry");
            if (Environment.GetEnvironmentVariable("NEOTRANSMISSION_TEST_DBIP_DOWNLOAD") == "1")
            {
                MethodInfo update = geoIp.GetMethod("UpdateAsync", BindingFlags.Static | BindingFlags.NonPublic);
                DirectoryInfo directory = Directory.CreateTempSubdirectory();
                try
                {
                    Task.Run(() => (Task)update.Invoke(null, new object[] { directory.FullName, true })).GetAwaiter().GetResult();
                    if (directory.GetFiles().Single().Name != "dbip-country-lite.mmdb.gz")
                        throw new Exception("DB-IP download was not installed.");
                }
                finally
                {
                    directory.Delete(true);
                }
            }

            MethodInfo find = geoIp.GetMethod("Find", BindingFlags.Static | BindingFlags.NonPublic);
            foreach (string address in new[] { "8.8.8.8", "::ffff:8.8.8.8", "2001:4860:4860::8888" })
            {
                var result = ((string Name, int Flag))find.Invoke(null, new object[] { IPAddress.Parse(address) });
                if (string.IsNullOrEmpty(result.Name) || result.Flag < 0)
                    throw new Exception($"Missing GeoIP country or flag for {address}: {result}");
            }

            var local = ((string Name, int Flag))find.Invoke(null, new object[] { IPAddress.Loopback });
            if (local != (string.Empty, -1))
                throw new Exception($"Unexpected GeoIP result for localhost: {local}");
        }

        private static void CheckRemoval(MainWindow form)
        {
            foreach (string version in new[] { "4.0.6 (abcdef)", "4.1.0", "2.94 (12345)" })
            {
                JsonObject arguments = new JsonObject();
                arguments.Put("version", version);
                JsonObject response = new JsonObject();
                response.Put("arguments", arguments);
                new Commands.SessionCommand(response, new WebHeaderCollection());
                JsonObject delete = (JsonObject)Requests.RemoveTorrent(new JsonArray(), true)["arguments"];
                JsonObject remove = (JsonObject)Requests.RemoveTorrent(new JsonArray(), false)["arguments"];
                if (!true.Equals(delete["delete-local-data"]) || remove.Contains("delete-local-data"))
                    throw new Exception("Incorrect removal flags for " + version);
            }

            Type type = typeof(MainWindow);
            type.GetMethod("CreateTorrentSelectionContextMenu", InstanceFields).Invoke(form, null);
            var menu = (ContextMenuStrip)type.GetField("_torrentSelectionMenu", InstanceFields).GetValue(form);
            var command = (ToolStripMenuItem)type.GetField("removeDeleteToolStripMenuItem", InstanceFields).GetValue(form);
            if (command.ShortcutKeys != (Keys.Shift | Keys.Delete) ||
                !menu.Items.OfType<ToolStripMenuItem>().Any(item => item.Text == command.Text && !string.IsNullOrEmpty(item.ShortcutKeyDisplayString)))
                throw new Exception("Missing Shift+Delete command in torrent menus.");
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
            using LocalSettingsDialog settingsDialog = new LocalSettingsDialog();
            var settingsResources = new ResourceManager(typeof(LocalSettingsDialog));
            string[] skinControls = { "trayImageBrowse", "toolbarImageBrowse", "stateImageBrowse", "infopanelImageBrowse" };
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
                foreach (string name in skinControls)
                {
                    Control picker = settingsDialog.Controls.Find(name, true).Single();
                    string caption = picker.Controls.OfType<GroupBox>().Single().Text;
                    if (string.IsNullOrWhiteSpace(caption) || caption.Contains('\uFFFD') ||
                        caption != settingsResources.GetString(name + ".Text", culture))
                        throw new Exception($"Invalid Skin caption for {language}, {name}: {caption}");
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
                {
                    application.Assembly.GetSatelliteAssembly(culture);
                    ResourceSet translations = settingsResources.GetResourceSet(culture, true, false);
                    foreach (string name in skinControls)
                    {
                        string caption = translations?.GetString(name + ".Text");
                        if (string.IsNullOrWhiteSpace(caption) || caption.Contains('\uFFFD'))
                            throw new Exception($"Missing Skin translation for {culture.Name}, {name}");
                    }
                }
            }
            NotifyIcon icon = (NotifyIcon)type.GetField("notifyIcon", InstanceFields).GetValue(form);
            if (icon.ContextMenuStrip == null || icon.ContextMenuStrip.Items.Count == 0)
                throw new Exception("Tray menu was not created.");
        }


        private void CheckLogs(MainWindow mainWindow)
        {
            System.Collections.IList logs = (System.Collections.IList)application.GetProperty("LogItems").GetValue(null);
            Type itemType = application.Assembly.GetType("NeoTransmission.LogListViewItem");
            ListViewItem item = (ListViewItem)Activator.CreateInstance(itemType, new object[] { "12:00:00" });
            item.SubItems.Add("Test");
            item.SubItems.Add("Regression log entry");
            logs.Add(item);
            for (int index = 0; index < 2; index++)
            {
                Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(index == 0 ? "ru-RU" : "en-US");
                using ErrorLogWindow window = ClassSingleton<ErrorLogWindow>.Instance;
                Task.Run(() => application.GetMethod("Log", new[] { typeof(string), typeof(string), typeof(long), typeof(bool) }).Invoke(null, new object[] { "Test", "Background debug entry", -1L, true })).GetAwaiter().GetResult();
                window.ShowInTaskbar = false;
                window.StartPosition = FormStartPosition.Manual;
                window.Location = new System.Drawing.Point(-32000, -32000);
                typeof(MainWindow).GetMethod("showErrorLogToolStripMenuItem_Click", InstanceFields).Invoke(mainWindow, new object[] { null, EventArgs.Empty });
                ListView list = (ListView)typeof(ErrorLogWindow).GetField("errorListView", InstanceFields).GetValue(window);
                if (list.Items.Count != 1 || list.Items[0].SubItems[2].Text != "Regression log entry")
                    throw new Exception("Opening the log window lost entries.");
                CheckLogHitTests(list);
                MethodInfo log = application.GetMethod("Log", new[] { typeof(string), typeof(string), typeof(long), typeof(bool) });
                Task.Run(() => log.Invoke(null, new object[] { "Test", "Live entry", -1L, false })).GetAwaiter().GetResult();
                Application.DoEvents();
                if (list.Items.Count != 2)
                    throw new Exception("A background log entry did not reach the UI.");
                CheckLogHitTests(list);
                CheckBox debug = (CheckBox)typeof(ErrorLogWindow).GetField("DebugCheckBox", InstanceFields).GetValue(window);
                debug.Checked = true;
                if (list.Items.Count != 3)
                    throw new Exception("Debug filtering lost or duplicated log entries.");
                CheckLogHitTests(list);
                Task.Run(() => log.Invoke(null, new object[] { "Test", "Queued before closing", -1L, false })).GetAwaiter().GetResult();
                window.Close();
                Application.DoEvents();
                logs.Clear();
                logs.Add(item);
            }
            logs.Clear();
        }

        private void CheckLogHitTests(ListView list)
        {
            foreach (ListViewItem item in list.Items)
            {
                int columnOffset = 0;
                foreach (ColumnHeader column in list.Columns)
                {
                    System.Drawing.Point point = list.PointToScreen(new System.Drawing.Point(columnOffset + 5, item.Bounds.Top + 5));
                    if (list.AccessibilityObject.HitTest(point.X, point.Y) == null)
                        throw new Exception("A log cell is missing from accessibility hit testing.");
                    columnOffset += column.Width;
                }
            }
        }
    }
}
