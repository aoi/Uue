using System;
using Uue;
using UnityEngine.UIElements;

namespace Uue.Samples
{
    /// <summary>Root of the sample screen. Moves the counter in and out of the tree to show attach / detach.</summary>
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
}
