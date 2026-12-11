using System;
using System.IO;
using System.Text;

namespace Traceback.Core
{
    // The only class in Core that touches System.IO.
    public sealed class SystemSaveFileSystem : ISaveFileSystem
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        public bool Exists(string path)
        {
            return File.Exists(path);
        }

        public string ReadAllText(string path)
        {
            return File.ReadAllText(path, Utf8NoBom);
        }

        public void WriteAllText(string path, string text)
        {
            byte[] bytes = Utf8NoBom.GetBytes(text ?? string.Empty);
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        public void Replace(string source, string destination, string backup)
        {
            try
            {
                File.Replace(source, destination, backup);
            }
            catch (PlatformNotSupportedException)
            {
                ReplaceByCopy(source, destination, backup);
            }
            catch (IOException)
            {
                ReplaceByCopy(source, destination, backup);
            }
        }

        public void Move(string source, string destination)
        {
            File.Move(source, destination);
        }

        public void Delete(string path)
        {
            File.Delete(path);
        }

        private static void ReplaceByCopy(string source, string destination, string backup)
        {
            if (!File.Exists(source)) throw new FileNotFoundException("Temporary save file is missing.", source);
            File.Copy(destination, backup, true);
            File.Delete(destination);
            try { File.Move(source, destination); }
            catch { File.Copy(backup, destination, true); throw; }
        }
    }
}
