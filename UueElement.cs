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
    /// (RemoveFromHierarchy, Clear, UIDocument disabled or rebuilt). Registrations made with Track / On
    /// while attached are released on detach. OnAttach runs only in Play Mode on runtime panels, so game
    /// logic never runs inside UI Builder or in edit-mode previews.
    /// </summary>
    public abstract class UueElement : VisualElement
    {
        /// <summary>Lets tests run the lifecycle on editor panels outside Play Mode.</summary>
        internal static bool attachOnAnyPanel;

        readonly List<Action> cleanups = new List<Action>();
        readonly Dictionary<string, VisualElement> refs = new Dictionary<string, VisualElement>();

        /// <summary>True between OnAttach and OnDetach.</summary>
        public bool IsAttached { get; private set; }

        protected UueElement()
        {
            RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
            RegisterCallback<DetachFromPanelEvent>(_ => DetachInternal());
        }

        /// <summary>Called when this element is attached to a runtime panel in Play Mode. Register events here.</summary>
        protected virtual void OnAttach() { }

        /// <summary>Called when this element leaves its panel, before tracked cleanups run.</summary>
        protected virtual void OnDetach() { }

        /// <summary>Registers an action that runs on detach.</summary>
        protected void Track(Action cleanup)
        {
            if (cleanup == null) return;
            if (!IsAttached)
            {
                Debug.LogError($"[Uue] {GetType().Name}: Track() called while detached; the cleanup would never run.");
                return;
            }
            cleanups.Add(cleanup);
        }

        /// <summary>Registers a disposable that is disposed on detach.</summary>
        protected void Track(IDisposable disposable)
        {
            if (disposable != null) Track(disposable.Dispose);
        }

        /// <summary>Registers a UI Toolkit event callback that is unregistered on detach.</summary>
        protected void On<TEvent>(VisualElement element, EventCallback<TEvent> handler)
            where TEvent : EventBase<TEvent>, new()
        {
            // A missing element was already reported by Ref().
            if (element == null || handler == null) return;
            element.RegisterCallback(handler);
            Track(() => element.UnregisterCallback(handler));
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
            Invoke(OnAttach);
        }

        void DetachInternal()
        {
            if (!IsAttached) return;
            Invoke(OnDetach);
            for (int i = cleanups.Count - 1; i >= 0; i--) Invoke(cleanups[i]);
            cleanups.Clear();
            refs.Clear();
            IsAttached = false;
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
