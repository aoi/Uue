using System;
using NUnit.Framework;
using Uue.Editor;
using UnityEditor;
using UnityEngine.UIElements;

namespace Uue.Tests
{
    public class UueTemplateTests
    {
        static string TestRowPath => UuePackagePaths.AssetPath("Tests/Editor/TestRow.uxml");
        static string NotARowPath => UuePackagePaths.AssetPath("Tests/Editor/NotARow.uxml");

        sealed class PanelWindow : EditorWindow { }

        static VisualTreeAsset Load(string path) => AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(path);

        [Test]
        public void Instantiate_ReturnsTheRootComponentWithoutContainer()
        {
            TestRow row = Load(TestRowPath).Instantiate<TestRow>();

            Assert.That(row, Is.Not.Null);
            Assert.That(row.parent, Is.Null);
            Assert.That(row.Q<Label>("title"), Is.Not.Null);
            Assert.That(row.childCount, Is.EqualTo(1));
        }

        [Test]
        public void Instantiate_PropsAreVisibleOnAttach()
        {
            UueElement.attachOnAnyPanel = true;
            var window = EditorWindow.GetWindow<PanelWindow>("Uue Template Tests");
            try
            {
                TestRow row = Load(TestRowPath).Instantiate<TestRow>(p => p.Text = "from-code");
                window.rootVisualElement.Add(row);

                Assert.That(row.TextSeenOnAttach, Is.EqualTo("from-code"));
            }
            finally
            {
                window.rootVisualElement.Clear();
                window.Close();
                UueElement.attachOnAnyPanel = false;
            }
        }

        [Test]
        public void Instantiate_RootOfAnotherType_Throws()
        {
            VisualTreeAsset template = Load(NotARowPath);

            Assert.Throws<ArgumentException>(() => template.Instantiate<TestRow>());
        }
    }
}
