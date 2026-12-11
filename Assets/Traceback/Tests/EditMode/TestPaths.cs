using System;
using System.IO;
using NUnit.Framework;

namespace Traceback.Tests
{
    public static class TestPaths
    {
        public static string RepoRoot()
        {
            string fromTestDir = FindRepoRoot(TestContext.CurrentContext.TestDirectory);
            if (fromTestDir != null)
            {
                return fromTestDir;
            }

            string fromWorkDir = FindRepoRoot(Directory.GetCurrentDirectory());
            if (fromWorkDir != null)
            {
                return fromWorkDir;
            }

            throw new InvalidOperationException(
                "Could not find the repository root (a directory containing both Assets and ProjectSettings).");
        }

        public static string ContentFile(string fileName)
        {
            return Path.Combine(RepoRoot(), "Assets", "Traceback", "Content", "Resources", fileName);
        }

        private static string FindRepoRoot(string start)
        {
            if (string.IsNullOrEmpty(start))
            {
                return null;
            }

            DirectoryInfo dir = new DirectoryInfo(start);
            while (dir != null)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, "Assets"))
                    && Directory.Exists(Path.Combine(dir.FullName, "ProjectSettings")))
                {
                    return dir.FullName;
                }

                dir = dir.Parent;
            }

            return null;
        }
    }
}
