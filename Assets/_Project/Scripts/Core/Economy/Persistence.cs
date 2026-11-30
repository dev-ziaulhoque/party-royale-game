using System;
using System.IO;

namespace PartyRoyale.Core
{
    public interface IClock
    {
        DateTime Now { get; }
    }

    public sealed class SystemClock : IClock
    {
        public DateTime Now => DateTime.Now;
    }

    public interface ISaveStore
    {
        bool TryLoad(out string json);
        void Save(string json);
        void Delete();
    }

    public sealed class InMemorySaveStore : ISaveStore
    {
        public string Json;

        public bool TryLoad(out string json)
        {
            json = Json;
            return !string.IsNullOrEmpty(json);
        }

        public void Save(string json) => Json = json;
        public void Delete() => Json = null;
    }

    /// <summary>JSON file store. Writes to a temp file and swaps it in so a crash cannot leave half a save.</summary>
    public sealed class FileSaveStore : ISaveStore
    {
        public string Path { get; }

        public FileSaveStore(string path) { Path = path; }

        /// <summary>Default location: Application.persistentDataPath/partyroyale_save.json.</summary>
        public static FileSaveStore Default() =>
            new FileSaveStore(System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "partyroyale_save.json"));

        public bool TryLoad(out string json)
        {
            json = File.Exists(Path) ? File.ReadAllText(Path) : null;
            return !string.IsNullOrEmpty(json);
        }

        public void Save(string json)
        {
            string dir = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = Path + ".tmp";
            File.WriteAllText(tmp, json);
            if (File.Exists(Path)) File.Replace(tmp, Path, null);
            else File.Move(tmp, Path);
        }

        public void Delete()
        {
            if (File.Exists(Path)) File.Delete(Path);
        }
    }
}
