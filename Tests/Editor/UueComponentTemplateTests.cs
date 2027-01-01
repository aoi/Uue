using NUnit.Framework;
using Uue.Editor;

namespace Uue.Tests
{
    public class UueComponentTemplateTests
    {
        [Test]
        public void IsValidComponentName_AcceptsPascalCaseIdentifier()
        {
            Assert.That(UueComponentTemplate.IsValidComponentName("TodoItem"), Is.True);
            Assert.That(UueComponentTemplate.IsValidComponentName("todo-item"), Is.False);
            Assert.That(UueComponentTemplate.IsValidComponentName("1Card"), Is.False);
        }

        [Test]
        public void NormalizeComponentName_StripsExtension()
        {
            Assert.That(UueComponentTemplate.NormalizeComponentName("BadgeCard.cs"), Is.EqualTo("BadgeCard"));
        }

        [Test]
        public void BuildFiles_UseBemRootAndMatchingType()
        {
            string script = UueComponentTemplate.BuildScript("TodoItem", "CoinBlast.UI");
            string uxml = UueComponentTemplate.BuildUxml("TodoItem", "CoinBlast.UI");
            string uss = UueComponentTemplate.BuildUss("TodoItem");

            Assert.That(script, Does.Contain("namespace CoinBlast.UI"));
            Assert.That(script, Does.Contain("public partial class TodoItem : UueElement"));
            Assert.That(uxml, Does.Contain("<Style src=\"TodoItem.uss\" />"));
            Assert.That(uxml, Does.Contain("<CoinBlast.UI.TodoItem class=\"todo-item\">"));
            Assert.That(uss, Does.Contain(".todo-item {"));
        }
    }
}
