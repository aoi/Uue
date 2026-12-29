using Uue;
using UnityEngine.UIElements;

namespace Uue.Samples
{
    /// <summary>One row. Removing it from the hierarchy is all the cleanup it needs.</summary>
    [UxmlElement]
    public partial class TodoItem : UueElement
    {
        [UxmlAttribute]
        public string Text { get; set; }

        Label TodoText => Ref<Label>();
        Button RemoveButton => Ref<Button>();

        protected override void OnAttach()
        {
            TodoText.text = Text;
            On<ClickEvent>(RemoveButton, _ => RemoveFromHierarchy());
        }
    }
}
