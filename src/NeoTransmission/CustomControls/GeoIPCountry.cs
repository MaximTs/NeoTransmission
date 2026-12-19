using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;
using MaxMind.Db;

namespace NeoTransmission.CustomControls
{
    internal static class GeoIPCountry
    {
        private const string FileName = "dbip-country-lite.mmdb.gz";
        private const int MaxDatabaseSize = 64 * 1024 * 1024;
        private static readonly HttpClient Client = new HttpClient
        {
            MaxResponseContentBufferSize = 32 * 1024 * 1024,
            Timeout = TimeSpan.FromMinutes(2)
        };
        private static Reader _reader;
        private static bool _loaded;

        internal static ImageList FlagImageList { get; } = new ImageList();

        internal static (string Name, int Flag) Find(IPAddress address)
        {
            EnsureLoaded();
            if (_reader == null || address == null)
                return (string.Empty, -1);

            if (address.IsIPv4MappedToIPv6)
                address = address.MapToIPv4();

            Dictionary<string, object> record;
            try
            {
                record = _reader.Find<Dictionary<string, object>>(address);
            }
            catch (InvalidDatabaseException ex)
            {
                System.Diagnostics.Trace.WriteLine(ex);
                _reader.Dispose();
                _reader = null;
                return (string.Empty, -1);
            }

            if (record?.GetValueOrDefault("country") is not Dictionary<string, object> country ||
                country.GetValueOrDefault("iso_code") is not string code || code == "ZZ")
                return (string.Empty, -1);

            string key = "flags_" + code.ToLowerInvariant();
            if (!FlagImageList.Images.ContainsKey(key))
            {
                var flag = Properties.Flags.GetFlags(key);
                if (flag != null)
                    FlagImageList.Images.Add(key, flag);
            }

            var names = country.GetValueOrDefault("names") as Dictionary<string, object>;
            string name = names?.GetValueOrDefault("en") as string ?? code;
            return (name, FlagImageList.Images.IndexOfKey(key));
        }

        internal static async Task UpdateAsync(string directory, bool force)
        {
            EnsureLoaded();
            DateTime month = DateTime.UtcNow;
            if (!force && _reader != null && _reader.Metadata.BuildDate >= new DateTime(month.Year, month.Month, 1))
                return;

            byte[] data;
            try
            {
                data = await DownloadAsync(month);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                // The new monthly release may not have been published yet.
                data = await DownloadAsync(month.AddMonths(-1));
            }

            Directory.CreateDirectory(directory);
            string temporary = Path.Combine(directory, Path.GetRandomFileName());
            try
            {
                await File.WriteAllBytesAsync(temporary, data);
                Reader replacement = await Task.Run(() => OpenDatabase(temporary));
                try
                {
                    if (_reader != null && replacement.Metadata.BuildDate < _reader.Metadata.BuildDate)
                        return;

                    File.Move(temporary, Path.Combine(directory, FileName), true);
                    _reader?.Dispose();
                    _reader = replacement;
                    replacement = null;
                }
                finally
                {
                    replacement?.Dispose();
                }
            }
            finally
            {
                File.Delete(temporary);
            }
        }

        private static Task<byte[]> DownloadAsync(DateTime month)
        {
            string release = month.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            return Client.GetByteArrayAsync($"https://download.db-ip.com/free/dbip-country-lite-{release}.mmdb.gz");
        }

        private static void EnsureLoaded()
        {
            if (_loaded)
                return;

            _loaded = true;
            foreach (string directory in new[] { Toolbox.GetApplicationData(), Toolbox.GetExecuteDirectory() })
            {
                string path = Path.Combine(directory, FileName);
                if (!File.Exists(path))
                    continue;

                try
                {
                    _reader = OpenDatabase(path);
                    return;
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidDatabaseException or UnauthorizedAccessException)
                {
                    System.Diagnostics.Trace.WriteLine(ex);
                }
            }
        }

        private static Reader OpenDatabase(string path)
        {
            using var file = File.OpenRead(path);
            using var gzip = new GZipStream(file, CompressionMode.Decompress);
            using var content = new MemoryStream();
            byte[] buffer = new byte[81920];
            int count;
            while ((count = gzip.Read(buffer)) > 0)
            {
                if (content.Length + count > MaxDatabaseSize)
                    throw new InvalidDataException("DB-IP Country Lite database exceeds the size limit.");
                content.Write(buffer, 0, count);
            }

            content.Position = 0;
            var reader = new Reader(content);
            if (reader.Metadata.DatabaseType != "DBIP-Country-Lite")
            {
                reader.Dispose();
                throw new InvalidDataException("Expected a DB-IP Country Lite database.");
            }
            return reader;
        }
    }
}
