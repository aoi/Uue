using Uue;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uue.Samples
{
    /// <summary>
    /// Repeated rows. Each row is cloned from TodoItem.uxml with Instantiate&lt;T&gt;, so the list adds
    /// the TodoItem directly and no TemplateContainer is inserted.
    /// </summary>
    [UxmlElement]
    public partial class TodoListView : UueElement
    {
        /// <summary>TodoItem.uxml. Set on this component's UXML root.</summary>
        [UxmlAttribute]
        public VisualTreeAsset TodoItemTemplate { get; set; }

        TextField TodoInput => Ref<TextField>();
        Button AddButton => Ref<Button>();
        VisualElement TodoItems => Ref<VisualElement>();

        protected override void OnAttach() => On<ClickEvent>(AddButton, _ => AddItem());

        void AddItem()
        {
            string text = TodoInput.value.Trim();
            if (text.Length == 0) return;
            if (TodoItemTemplate == null)
            {
                Debug.LogError("[Uue] TodoListView: todo-item-template is not set.");
                return;
            }

            TodoInput.value = string.Empty;
            TodoItems.Add(TodoItemTemplate.Instantiate<TodoItem>(p => p.Text = text));
        }
    }
}
