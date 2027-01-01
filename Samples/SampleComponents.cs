using System;
using Uue;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uue.Samples
{
    /// <summary>Root of UueSample.uxml. Moves the counter in and out of the tree to show attach / detach.</summary>
    [UxmlElement]
    public partial class SampleScreen : UueElement
    {
        CounterView counter;
        VisualElement counterParent;
        int counterIndex;

        CounterView Counter => Ref<CounterView>();
        Button ToggleCounterButton => Ref<Button>();
        Label LifecycleLog => Ref<Label>();

        protected override void OnAttach()
        {
            // Keep the instance: while removed from the tree it can no longer be found with Ref().
            counter ??= Counter;
            if (counter != null)
                counter.LifecycleChanged += Report;
            On<ClickEvent>(ToggleCounterButton, _ => ToggleCounter());
        }

        protected override void OnDetach()
        {
            if (counter != null)
                counter.LifecycleChanged -= Report;
        }

        void ToggleCounter()
        {
            // Plain UI Toolkit operations; the counter's OnDetach / OnAttach follow automatically.
            if (counter.panel != null)
            {
                counterParent = counter.parent;
                counterIndex = counterParent.IndexOf(counter);
                counter.RemoveFromHierarchy();
            }
            else
            {
                counterParent.Insert(counterIndex, counter);
            }
            ToggleCounterButton.text = counter.IsAttached ? "Remove counter" : "Add counter";
        }

        void Report(string message) => LifecycleLog.text = message;
    }

    /// <summary>Ref + On example. The count lives in the element, so it survives detach / attach.</summary>
    [UxmlElement]
    public partial class CounterView : UueElement
    {
        int count;

        public event Action<string> LifecycleChanged;

        Label CountLabel => Ref<Label>();
        Button IncrementButton => Ref<Button>();
        Button DecrementButton => Ref<Button>();

        protected override void OnAttach()
        {
            On<ClickEvent>(IncrementButton, _ => Add(1));
            On<ClickEvent>(DecrementButton, _ => Add(-1));
            Render();
            LifecycleChanged?.Invoke("Counter attached");
        }

        protected override void OnDetach() => LifecycleChanged?.Invoke("Counter detached");

        void Add(int delta)
        {
            count += delta;
            Render();
        }

        void Render() => CountLabel.text = count.ToString();
    }

    /// <summary>
    /// Repeated rows. Each row is cloned from TodoItem.uxml with Instantiate&lt;T&gt;, so the list adds
    /// the TodoItem directly and no TemplateContainer is inserted.
    /// </summary>
    [UxmlElement]
    public partial class TodoListView : UueElement
    {
        /// <summary>TodoItem.uxml. Set where this panel is placed.</summary>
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
