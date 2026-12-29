using Uue;
using Unity.Properties;
using UnityEngine.UIElements;

namespace Uue.Samples
{
    /// <summary>
    /// Row created by ListView.makeItem. ListView recycles rows, so the row reads its current item
    /// at click time instead of caching it in OnAttach.
    /// </summary>
    [UxmlElement]
    public partial class PlayerRow : UueElement
    {
        Button BoostButton => Ref<Button>();

        protected override void OnAttach() => On<ClickEvent>(BoostButton, _ =>
        {
            if (CurrentItem is PlayerStanding player) player.Score += 10;
        });

        PlayerStanding CurrentItem
        {
            get
            {
                DataSourceContext context = GetHierarchicalDataSourceContext();
                object source = context.dataSource;
                if (source == null) return null;
                if (context.dataSourcePath.IsEmpty) return source as PlayerStanding;
                return PropertyContainer.TryGetValue(ref source, context.dataSourcePath, out PlayerStanding item) ? item : null;
            }
        }
    }
}
