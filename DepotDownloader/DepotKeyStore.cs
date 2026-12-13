// This file is subject to the terms and conditions defined
// in file 'LICENSE', which is part of this source code package.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace DepotDownloader
{
    public partial class DepotKeyStore
    {
        public Dictionary<string, string> DepotKeys { get; set; } = [];
        public Dictionary<string, ulong> DepotManifests { get; set; } = [];

        string FileName;

        readonly object saveLock = new();

        public static DepotKeyStore Instance;

        static bool Loaded => Instance != null;

        // $HOME/.cache/DepotKeyCache on Linux, %USERPROFILE%\.cache\DepotKeyCache on Windows
        public static string GetCacheDirectory()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "DepotKeyCache");
        }

        public static void LoadFromFile(string filename)
        {
            if (Loaded)
                throw new Exception("Depot key store already loaded");

            if (File.Exists(filename))
            {
                try
                {
                    Instance = JsonSerializer.Deserialize(File.ReadAllText(filename), DepotKeyStoreJsonContext.Default.DepotKeyStore) ?? new DepotKeyStore();
                }
                catch (Exception ex) when (ex is JsonException or IOException)
                {
                    Console.WriteLine("Failed to load depot key cache: {0}", ex.Message);
                    Instance = new DepotKeyStore();
                }
            }
            else
            {
                Instance = new DepotKeyStore();
            }

            Instance.FileName = filename;
        }

        public static void Save()
        {
            if (!Loaded)
                throw new Exception("Saved depot key store before loading");

            lock (Instance.saveLock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Instance.FileName));
                var tempFileName = Instance.FileName + ".tmp";
                File.WriteAllText(tempFileName, JsonSerializer.Serialize(Instance, DepotKeyStoreJsonContext.Default.DepotKeyStore));
                File.Move(tempFileName, Instance.FileName, overwrite: true);
            }
        }

        public bool HasKey(uint depotId) => DepotKeys.ContainsKey(depotId.ToString());

        public bool TryGetKey(uint depotId, out byte[] key)
        {
            key = null;

            if (!DepotKeys.TryGetValue(depotId.ToString(), out var hex))
                return false;

            try
            {
                key = Convert.FromHexString(hex);
                return key.Length == 32;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        public void SetKey(uint depotId, byte[] key)
        {
            DepotKeys[depotId.ToString()] = Convert.ToHexString(key).ToLowerInvariant();
        }

        public bool RemoveKey(uint depotId)
        {
            return DepotKeys.Remove(depotId.ToString());
        }

        public bool TryGetManifest(uint depotId, out ulong manifestId)
        {
            return DepotManifests.TryGetValue(depotId.ToString(), out manifestId);
        }

        public void SetManifest(uint depotId, ulong manifestId)
        {
            DepotManifests[depotId.ToString()] = manifestId;
        }

        // Imports depot keys and manifest ids from SteamTools-style lua files:
        //   addappid(<depotid>, 1, "<64 hex chars>")
        //   setManifestid(<depotid>, "<manifestid>"[, <size>])
        public static (int keys, int manifests) ImportLuaFile(string filename)
        {
            var keyRegex = new Regex("""addappid\(\s*(\d+)\s*,\s*\d+\s*,\s*"([0-9a-fA-F]{64})"\s*\)""");
            var manifestRegex = new Regex("""setManifestid\(\s*(\d+)\s*,\s*"(\d+)"(?:\s*,\s*\d+)?\s*\)""");

            var keys = 0;
            var manifests = 0;

            foreach (var rawLine in File.ReadLines(filename))
            {
                // Hex keys and ids never contain "--", so stripping comments this way is safe
                var line = rawLine.Split("--")[0];

                var keyMatch = keyRegex.Match(line);
                if (keyMatch.Success)
                {
                    var depotId = uint.Parse(keyMatch.Groups[1].Value);
                    Instance.DepotKeys[depotId.ToString()] = keyMatch.Groups[2].Value.ToLowerInvariant();
                    keys++;
                }

                var manifestMatch = manifestRegex.Match(line);
                if (manifestMatch.Success)
                {
                    var depotId = uint.Parse(manifestMatch.Groups[1].Value);
                    Instance.DepotManifests[depotId.ToString()] = ulong.Parse(manifestMatch.Groups[2].Value);
                    manifests++;
                }
            }

            return (keys, manifests);
        }
    }

    [JsonSerializable(typeof(DepotKeyStore))]
    internal partial class DepotKeyStoreJsonContext : JsonSerializerContext
    {
    }
}