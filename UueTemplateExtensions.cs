using System;
using UnityEngine.UIElements;

namespace Uue
{
    public static class UueTemplateExtensions
    {
        /// <summary>
        /// Clones a UXML-first template whose single root element is T and returns that T,
        /// without the TemplateContainer that VisualTreeAsset.Instantiate() adds. Style sheets
        /// declared at the top of the UXML move onto the returned element.
        /// Props are applied before the component is added anywhere, so OnAttach already sees them.
        /// Example: TodoItems.Add(TodoItemTemplate.Instantiate&lt;TodoItem&gt;(p =&gt; p.Text = text));
        /// </summary>
        public static T Instantiate<T>(this VisualTreeAsset template, Action<T> props = null) where T : UueElement
        {
            if (template == null) throw new ArgumentNullException(nameof(template));

            var holder = new VisualElement();
            template.CloneTree(holder);
            if (holder.childCount != 1 || !(holder[0] is T component))
                throw new ArgumentException($"{template.name} must have a single {typeof(T).Name} root element.", nameof(template));

            component.RemoveFromHierarchy();
            for (int i = 0; i < holder.styleSheets.count; i++)
            {
                StyleSheet sheet = holder.styleSheets[i];
                if (!component.styleSheets.Contains(sheet)) component.styleSheets.Add(sheet);
            }

            props?.Invoke(component);
            return component;
        }
    }
}
