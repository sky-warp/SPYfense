using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Editor.Regression.F00
{
    internal sealed class F00B1Tests
    {
        private const string TestRootsFolder = "_Project/Code/Tests/Editor";
        private const string KeepFileName = ".gitkeep";

        [TestCase("Acceptance")]
        [TestCase("Regression")]
        public void TestRootHoldsGitkeepSoFreshCloneHasTheFolder(string testRootName)
        {
            string keepFilePath = Path.Combine(Application.dataPath, TestRootsFolder, testRootName, KeepFileName);

            Assert.IsTrue(File.Exists(keepFilePath), $"{testRootName} must hold a {KeepFileName} so git keeps the folder next to its tracked folder meta");
        }
    }
}
