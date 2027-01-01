using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Uue.Tests
{
    public class UueElementTests
    {
        // Attach / detach events need a real panel; an editor window provides one.
        sealed class PanelWindow : EditorWindow { }

        // Records lifecycle calls into a shared log so ordering across elements can be asserted.
        sealed class Probe : UueElement
        {
            readonly string id;
            readonly List<string> log;
            public Action<Probe> Attached;

            public Probe(string id, List<string> log)
            {
                this.id = id;
                this.log = log;
                name = id;
            }

            public Label Title => Ref<Label>();
            public Label Explicit => Ref<Label>("explicit-name");

            public void OnClick(VisualElement element) => On<ClickEvent>(element, _ => log.Add($"{id}.click"));

            protected override void OnAttach()
            {
                log.Add($"{id}.attach");
                Attached?.Invoke(this);
            }

            protected override void OnDetach() => log.Add($"{id}.detach");
        }

        PanelWindow window;
        VisualElement panelRoot;
        List<string> log;

        [SetUp]
        public void SetUp()
        {
            UueElement.attachOnAnyPanel = true;
            window = EditorWindow.GetWindow<PanelWindow>("Uue Tests");
            panelRoot = window.rootVisualElement;
            panelRoot.Clear();
            log = new List<string>();
        }

        [TearDown]
        public void TearDown()
        {
            panelRoot.Clear();
            window.Close();
            UueElement.attachOnAnyPanel = false;
        }

        [TestCase("CoinAmount", "coin-amount")]
        [TestCase("Title", "title")]
        [TestCase("HUDPanel", "hud-panel")]
        [TestCase("Player2Name", "player2-name")]
        [TestCase("explicit-name", "explicit-name")]
        [TestCase("camelCase", "camelCase")]
        public void ToElementName_ConvertsPascalCaseOnly(string input, string expected)
        {
            Assert.That(UueElement.ToElementName(input), Is.EqualTo(expected));
        }

        [Test]
        public void Add_ToPanel_AttachesParentThenChildren()
        {
            var parent = new Probe("parent", log);
            parent.Add(new Probe("child", log));

            panelRoot.Add(parent);

            Assert.That(log, Is.EqualTo(new[] { "parent.attach", "child.attach" }));
        }

        [Test]
        public void RemoveFromHierarchy_Detaches()
        {
            var probe = new Probe("p", log);
            panelRoot.Add(probe);

            probe.RemoveFromHierarchy();

            Assert.That(log, Is.EqualTo(new[] { "p.attach", "p.detach" }));
            Assert.That(probe.IsAttached, Is.False);
        }

        [Test]
        public void ReAdd_AttachesAgain()
        {
            var probe = new Probe("p", log);
            panelRoot.Add(probe);
            probe.RemoveFromHierarchy();
            log.Clear();

            panelRoot.Add(probe);
            probe.RemoveFromHierarchy();

            Assert.That(log, Is.EqualTo(new[] { "p.attach", "p.detach" }));
        }

        [Test]
        public void ClearContainer_DetachesEveryRow()
        {
            var container = new VisualElement();
            panelRoot.Add(container);
            for (int i = 0; i < 3; i++) container.Add(new Probe($"row{i}", log));
            log.Clear();

            container.Clear();

            Assert.That(log, Is.EqualTo(new[] { "row0.detach", "row1.detach", "row2.detach" }));
        }

        [Test]
        public void Ref_ResolvesWithinOwnSubtree()
        {
            var left = new Probe("left", log);
            left.Add(new Label { name = "title" });
            var right = new Probe("right", log);
            right.Add(new Label { name = "title" });
            right.Add(new Label { name = "explicit-name" });
            panelRoot.Add(left);
            panelRoot.Add(right);

            Assert.That(left.Title, Is.SameAs(left[0]));
            Assert.That(right.Title, Is.SameAs(right[0]));
            Assert.That(right.Explicit, Is.SameAs(right[1]));
        }

        [Test]
        public void Ref_MissingElement_LogsOnceAndReturnsNull()
        {
            var probe = new Probe("p", log);
            panelRoot.Add(probe);

            LogAssert.Expect(LogType.Error, new Regex("Label 'title' not found"));
            Assert.That(probe.Title, Is.Null);
            Assert.That(probe.Title, Is.Null);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void On_UnregistersOnDetach()
        {
            var button = new Button();
            var probe = new Probe("p", log);
            probe.Add(button);
            probe.Attached = p => p.OnClick(button);
            panelRoot.Add(probe);
            log.Clear();

            SendClick(button);
            probe.RemoveFromHierarchy();
            SendClick(button);

            Assert.That(log, Is.EqualTo(new[] { "p.click", "p.detach" }));
        }

        [Test]
        public void ReAdd_OnDoesNotStackHandlers()
        {
            var button = new Button();
            var probe = new Probe("p", log);
            probe.Add(button);
            probe.Attached = p => p.OnClick(button);
            panelRoot.Add(probe);
            probe.RemoveFromHierarchy();
            panelRoot.Add(probe);
            log.Clear();

            SendClick(button);

            Assert.That(log, Is.EqualTo(new[] { "p.click" }));
        }

        [Test]
        public void ExceptionInHook_IsLogged_AndOnStillUnregisters()
        {
            var button = new Button();
            var probe = new Probe("p", log)
            {
                Attached = p =>
                {
                    p.OnClick(button);
                    throw new InvalidOperationException("boom");
                },
            };
            probe.Add(button);

            LogAssert.Expect(LogType.Exception, new Regex("boom"));
            panelRoot.Add(probe);
            log.Clear();
            probe.RemoveFromHierarchy();
            SendClick(button);

            Assert.That(log, Is.EqualTo(new[] { "p.detach" }));
        }

        [Test]
        public void EditorPanelOutsidePlayMode_DoesNotRunLifecycle()
        {
            // The real rule: game logic must not run in UI Builder or edit-mode previews.
            UueElement.attachOnAnyPanel = false;
            var probe = new Probe("p", log);

            panelRoot.Add(probe);
            probe.RemoveFromHierarchy();

            Assert.That(log, Is.Empty);
            Assert.That(probe.IsAttached, Is.False);
        }

        static void SendClick(VisualElement target)
        {
            using (var click = ClickEvent.GetPooled())
            {
                click.target = target;
                target.SendEvent(click);
            }
        }
    }
}
