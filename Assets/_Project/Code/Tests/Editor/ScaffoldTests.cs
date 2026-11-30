using NUnit.Framework;

namespace _Project.Code.Tests.Editor
{
    internal class ScaffoldTests
    {
        private const string ProjectEditorAssemblyName = "Assembly-CSharp-Editor";

        [Test]
        public void RunnerExecutesEditModeTestsInProjectEditorAssembly()
        {
            string testAssemblyName = typeof(ScaffoldTests).Assembly.GetName().Name;

            Assert.AreEqual(ProjectEditorAssemblyName, testAssemblyName, "EditMode tests under Tests/Editor must be discovered in Assembly-CSharp-Editor with no asmdef");
        }
    }
}
