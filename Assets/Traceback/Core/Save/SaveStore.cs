using System;

namespace Traceback.Core
{
    // One local save slot. The target file is never written directly:
    // the new text goes to a temp file first and then replaces the target.
    public sealed class SaveStore
    {
        private readonly ISaveFileSystem _fs;
        private readonly string _tmp;
        private readonly string _bak;

        public SaveStore(string path, ISaveFileSystem fs)
        {
            if (path == null)
            {
                throw new ArgumentNullException("path");
            }

            if (fs == null)
            {
                throw new ArgumentNullException("fs");
            }

            Path = path;
            _fs = fs;
            _tmp = path + ".tmp";
            _bak = path + ".bak";
        }

        public string Path { get; }

        public SaveResult Commit(RunState state)
        {
            try
            {
                string json = SaveCodec.Serialize(state);
                _fs.WriteAllText(_tmp, json);
                if (_fs.Exists(Path))
                {
                    _fs.Replace(_tmp, Path, _bak);
                }
                else
                {
                    _fs.Move(_tmp, Path);
                }

                return SaveResult.Success();
            }
            catch (Exception ex)
            {
                try
                {
                    if (_fs.Exists(_tmp))
                    {
                        _fs.Delete(_tmp);
                    }
                }
                catch (Exception)
                {
                    // Cleanup is best effort.
                }

                return SaveResult.Failure(ex.Message);
            }
        }

        public LoadResult Load(ContentDb db)
        {
            try
            {
                if (!_fs.Exists(Path))
                {
                    if (!_fs.Exists(_bak))
                    {
                        return new LoadResult(LoadError.Missing, null, false);
                    }

                    return Read(_bak, db, true);
                }

                return Read(Path, db, false);
            }
            catch (Exception)
            {
                return new LoadResult(LoadError.Malformed, null, false);
            }
        }

        public bool HasActiveRun(ContentDb db)
        {
            LoadResult result = Load(db);
            if (result.Error != LoadError.None)
            {
                return false;
            }

            RunPhase phase = result.State.Phase;
            return phase == RunPhase.Map || phase == RunPhase.Combat || phase == RunPhase.Reward;
        }

        private LoadResult Read(string file, ContentDb db, bool fromBackup)
        {
            string text;
            try
            {
                text = _fs.ReadAllText(file);
            }
            catch (Exception)
            {
                return new LoadResult(LoadError.Malformed, null, fromBackup);
            }

            RunState state;
            LoadError error;
            if (!SaveCodec.TryDeserialize(text, db, out state, out error))
            {
                return new LoadResult(error, null, fromBackup);
            }

            return new LoadResult(LoadError.None, state, fromBackup);
        }
    }
}
