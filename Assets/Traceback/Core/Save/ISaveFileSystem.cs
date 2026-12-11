namespace Traceback.Core
{
    public interface ISaveFileSystem
    {
        bool Exists(string path);

        string ReadAllText(string path);

        void WriteAllText(string path, string text);

        void Replace(string source, string destination, string backup);

        void Move(string source, string destination);

        void Delete(string path);
    }
}
