using UnityEngine.UIElements;

namespace Uue.Tests
{
    /// <summary>Component used by the template tests. Records the prop value OnAttach saw.</summary>
    [UxmlElement]
    public partial class TestRow : UueElement
    {
        [UxmlAttribute]
        public string Text { get; set; }

        public string TextSeenOnAttach { get; private set; }

        protected override void OnAttach() => TextSeenOnAttach = Text;
    }
}
