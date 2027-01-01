using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uue
{
    /// <summary>
    /// Base class for UI components written as UI Toolkit custom elements.
    /// Derive with [UxmlElement] and a partial class; the type then appears in UI Builder's Library.
    /// UXML-first: a reusable component's UXML has the component type as its root, and UI Builder
    /// places that UXML as a template instance. Children arrive after the constructor, so touch
    /// them in OnAttach. Code creates components with VisualTreeAsset.Instantiate&lt;T&gt;().
    ///
    /// Lifecycle follows UI Toolkit: OnAttach on AttachToPanelEvent, OnDetach on DetachFromPanelEvent
    /// (RemoveFromHierarchy, Clear, PanelRenderer disabled or rebuilt). Callbacks registered with On
    /// while attached are unregistered on detach. OnAttach runs only in Play Mode on runtime panels,
    /// so game logic never runs inside UI Builder or in edit-mode previews.
    /// </summary>
    public abstract class UueElement : VisualElement
    {
        /// <summary>Lets tests run the lifecycle on editor panels outside Play Mode.</summary>
        internal static bool attachOnAnyPanel;

        static readonly Dictionary<IPanel, int> attachedPanelUsers = new Dictionary<IPanel, int>();

        readonly List<Action> unregisterOnDetach = new List<Action>();
        readonly Dictionary<string, VisualElement> refs = new Dictionary<string, VisualElement>();
        IPanel attachedPanel;

        /// <summary>True between OnAttach and OnDetach.</summary>
        public bool IsAttached { get; private set; }

        /// <summary>Player panels that currently have at least one attached Uue element.</summary>
        public static IEnumerable<IPanel> AttachedPanels => attachedPanelUsers.Keys;

        protected UueElement()
        {
            RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
            RegisterCallback<DetachFromPanelEvent>(_ => DetachInternal());
        }

        /// <summary>Called when this element is attached to a runtime panel in Play Mode. Register events here.</summary>
        protected virtual void OnAttach() { }

        /// <summary>Called when this element leaves its panel, before On callbacks are unregistered.</summary>
        protected virtual void OnDetach() { }

        /// <summary>Registers a UI Toolkit event callback that is unregistered on detach.</summary>
        protected void On<TEvent>(VisualElement element, EventCallback<TEvent> handler,
            TrickleDown useTrickleDown = TrickleDown.NoTrickleDown)
            where TEvent : EventBase<TEvent>, new()
        {
            // A missing element was already reported by Ref().
            if (element == null || handler == null) return;
            if (!IsAttached)
            {
                Debug.LogError($"[Uue] {GetType().Name}: On() called while detached; the callback would never be removed.");
                return;
            }
            element.RegisterCallback(handler, useTrickleDown);
            unregisterOnDetach.Add(() => element.UnregisterCallback(handler, useTrickleDown));
        }

        /// <summary>
        /// Finds a descendant (or this element) of type T, cached until detach.
        /// Without an argument the calling property's name is used: "CoinAmount" resolves "coin-amount".
        /// A name starting with a lowercase letter is used as-is.
        /// </summary>
        protected T Ref<T>([CallerMemberName] string name = null) where T : VisualElement
        {
            if (refs.TryGetValue(name, out var cached)) return cached as T;

            string elementName = ToElementName(name);
            T element = this.Q<T>(elementName);
            if (element == null)
                Debug.LogError($"[Uue] {GetType().Name}: {typeof(T).Name} '{elementName}' not found.");
            // Cache misses too, so a missing element is reported once instead of every frame.
            refs[name] = element;
            return element;
        }

        void OnAttachToPanel(AttachToPanelEvent evt)
        {
            if (IsAttached || !ShouldRun(evt.destinationPanel)) return;
            IsAttached = true;
            attachedPanel = evt.destinationPanel;
            TrackPanel(attachedPanel);
            Invoke(OnAttach);
        }

        void DetachInternal()
        {
            if (!IsAttached) return;
            Invoke(OnDetach);
            for (int i = unregisterOnDetach.Count - 1; i >= 0; i--) Invoke(unregisterOnDetach[i]);
            unregisterOnDetach.Clear();
            refs.Clear();
            UntrackPanel(attachedPanel);
            attachedPanel = null;
            IsAttached = false;
        }

        static void TrackPanel(IPanel panel)
        {
            if (panel == null) return;
            attachedPanelUsers.TryGetValue(panel, out int users);
            attachedPanelUsers[panel] = users + 1;
        }

        static void UntrackPanel(IPanel panel)
        {
            if (panel == null || !attachedPanelUsers.TryGetValue(panel, out int users)) return;
            if (users <= 1) attachedPanelUsers.Remove(panel);
            else attachedPanelUsers[panel] = users - 1;
        }

        static bool ShouldRun(IPanel panel) =>
            attachOnAnyPanel || (Application.isPlaying && panel != null && panel.contextType == ContextType.Player);

        static void Invoke(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                // Keep one failing component from breaking the rest of the UI.
                Debug.LogException(e);
            }
        }

        /// <summary>"CoinAmount" -> "coin-amount". Names starting with a lowercase letter are returned unchanged.</summary>
        internal static string ToElementName(string name)
        {
            if (string.IsNullOrEmpty(name) || !char.IsUpper(name[0])) return name;

            var builder = new StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsUpper(c))
                {
                    // Keep acronyms together: "HUDPanel" -> "hud-panel".
                    bool boundary = i > 0 && (char.IsLower(name[i - 1]) || char.IsDigit(name[i - 1]) ||
                        (i + 1 < name.Length && char.IsLower(name[i + 1]) && char.IsUpper(name[i - 1])));
                    if (boundary) builder.Append('-');
                    builder.Append(char.ToLowerInvariant(c));
                }
                else
                {
                    builder.Append(c);
                }
            }
            return builder.ToString();
        }
    }
}
