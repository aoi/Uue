using System;
using Uue;
using UnityEngine.UIElements;

namespace Uue.Samples
{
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
}
