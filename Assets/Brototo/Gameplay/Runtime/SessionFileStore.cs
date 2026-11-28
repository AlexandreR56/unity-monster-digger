using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Brototo.Gameplay
{
    [Serializable]
    internal abstract class VersionedSnapshot
    {
        public int schemaVersion;
        public long sequence;
    }

    /// <summary>One versioned JSON snapshot, atomic replacement and a previous complete snapshot.</summary>
    internal static class SessionFileStore<T> where T : VersionedSnapshot
    {
        [Serializable]
        private sealed class Envelope
        {
            public int formatVersion = 1;
            public string payload;
            public string checksum;
        }
        internal sealed class Loaded
        {
            public T Data;
            public bool CanWrite = true;
            public bool PreservePrimary;
            public string Message;
        }
        internal static Loaded Load(string path, int currentSchemaVersion, Func<T, bool> valid)
        {
            var result = new Loaded();
            bool anyFile = false, primaryValid = false;
            foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
            {
                if (!File.Exists(candidate)) continue;
                anyFile = true;
                try
                {
                    if (new FileInfo(candidate).Length > 1024 * 1024) continue;
                    var envelope = JsonUtility.FromJson<Envelope>(File.ReadAllText(candidate, Encoding.UTF8));
                    if (envelope == null || string.IsNullOrEmpty(envelope.payload)
                        || envelope.checksum != Checksum(envelope.payload)) continue;
                    var data = JsonUtility.FromJson<T>(envelope.payload);
                    if (envelope.formatVersion > 1 || (data != null && data.schemaVersion > currentSchemaVersion))
                    {
                        result.CanWrite = false;
                        result.Message = "La sauvegarde vient d'une version plus récente. Elle est conservée sans modification.";
                        return result;
                    }
                    if (envelope.formatVersion != 1 || data == null || !valid(data)) continue;
                    if (candidate == path) primaryValid = true;
                    if (result.Data == null || data.sequence > result.Data.sequence) result.Data = data;
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException
                    || error is ArgumentException || error is FormatException || error is System.Security.SecurityException)
                {
                    // Keep unreadable candidates intact; try the complete previous snapshot.
                }
            }
            if (anyFile && result.Data == null)
            {
                result.CanWrite = false;
                result.Message = "Sauvegarde illisible ou incompatible. Fichiers conservés ; sauvegarde automatique suspendue.";
            }
            else if (result.Data != null && !primaryValid)
            {
                result.PreservePrimary = File.Exists(path);
                result.Message = "Partie récupérée depuis une copie complète de la sauvegarde.";
            }
            return result;
        }
        internal static void Write(string path, T data, bool preservePrimary)
        {
            string payload = JsonUtility.ToJson(data);
            string json = JsonUtility.ToJson(new Envelope { payload = payload, checksum = Checksum(payload) });
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            using (var file = new FileStream(path + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }
            if (preservePrimary && File.Exists(path))
                File.Move(path, path + ".recovery-" + DateTime.UtcNow.Ticks);
            if (!File.Exists(path)) File.Move(path + ".tmp", path);
            else
            {
                try { File.Replace(path + ".tmp", path, path + ".bak"); }
                catch (PlatformNotSupportedException)
                {
                    // On a platform without Replace, the previous complete file remains recoverable.
                    File.Copy(path, path + ".bak", true);
                    File.Delete(path);
                    File.Move(path + ".tmp", path);
                }
            }
        }
        internal static void Delete(string path)
        {
            string directory = Path.GetDirectoryName(path);
            if (!Directory.Exists(directory)) return;
            foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
                File.Delete(candidate);
            foreach (string recovery in Directory.GetFiles(directory, Path.GetFileName(path) + ".recovery-*"))
                File.Delete(recovery);
        }
        private static string Checksum(string payload)
        {
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload)));
        }
    }
}
