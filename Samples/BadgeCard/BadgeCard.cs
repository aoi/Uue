using Uue;
using UnityEngine.UIElements;

namespace Uue.Samples
{
    /// <summary>
    /// UXML-first sample. BadgeCard.uxml owns the type tag and its children.
    /// The parent screen instantiates that document as a template, so children
    /// arrive after construction.
    /// </summary>
    [UxmlElement]
    public partial class BadgeCard : UueElement
    {
        int badge;

        Label BadgeLabel => Ref<Label>();
        Button BoostButton => Ref<Button>();

        protected override void OnAttach()
        {
            Render();
            On<ClickEvent>(BoostButton, _ =>
            {
                badge++;
                Render();
            });
        }

        void Render()
        {
            if (BadgeLabel != null) BadgeLabel.text = badge.ToString();
        }
    }
}
