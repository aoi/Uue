using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Uue.Editor;

namespace Uue.Tests
{
    public class UueBemCheckTests
    {
        [Test]
        public void ToElementName_LeaderboardView_IsLeaderboardViewBlock()
        {
            Assert.That(UueElement.ToElementName("LeaderboardView"), Is.EqualTo("leaderboard-view"));
        }

        [Test]
        public void FindViolations_ReportsClassThatIsNeitherBemNorShared()
        {
            var shared = new HashSet<string> { "uue-card" };
            List<string> violations = UueBemCheck.FindViolations(
                "todo-item",
                "<ui:Label class=\"uue-card hoge\" />",
                ".todo-item { color: red; }\n.hoge { color: blue; }",
                shared);

            Assert.That(violations, Is.EqualTo(new[] { "hoge" }));
        }

        [Test]
        public void FindViolations_AllowsBemSharedAndUnityClasses()
        {
            var shared = new HashSet<string> { "uue-card", "uue-button" };
            List<string> violations = UueBemCheck.FindViolations(
                "todo-item",
                "<Uue.Samples.TodoItem class=\"todo-item uue-card\"><ui:Label class=\"todo-item__text unity-label\" /></Uue.Samples.TodoItem>",
                ".todo-item__text { flex-grow: 1; }\n.todo-item--selected { opacity: 1; }",
                shared);

            Assert.That(violations, Is.Empty);
        }

        [TestCase("TodoItem")]
        [TestCase("PlayerRow")]
        [TestCase("LeaderboardView")]
        [TestCase("BadgeCard")]
        public void SampleComponentPair_HasNoBemViolations(string stem)
        {
            string directory = UuePackagePaths.ToFullPath(UuePackagePaths.AssetPath("Samples/" + stem));
            string uxmlText = File.ReadAllText(Path.Combine(directory, stem + ".uxml"));
            string ussPath = Path.Combine(directory, stem + ".uss");
            string ussText = File.ReadAllText(ussPath);
            var shared = UueBemCheck.CollectSharedClasses(ussPath, ussText);
            List<string> violations = UueBemCheck.FindViolations(
                UueElement.ToElementName(stem),
                uxmlText,
                ussText,
                shared);

            Assert.That(violations, Is.Empty);
            Assert.That(shared, Does.Contain("uue-card"));
            Assert.That(shared, Does.Not.Contain("uss"));
        }
    }
}
