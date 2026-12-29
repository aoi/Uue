using System.Collections.Generic;
using Uue;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uue.Samples
{
    /// <summary>One row of data. Plain C#; [CreateProperty] exposes it to UI Toolkit data binding.</summary>
    public sealed class PlayerStanding
    {
        [CreateProperty] public string Name { get; set; }
        [CreateProperty] public int Score { get; set; }
    }

    /// <summary>Data source for the leaderboard. A plain List, as in Unity's ListView binding example.</summary>
    public sealed class LeaderboardData
    {
        [CreateProperty] public List<PlayerStanding> Players { get; } = new List<PlayerStanding>();
    }

    /// <summary>
    /// Repeated display with the standard ListView. LeaderboardView.uxml has this type as its root;
    /// itemsSource and row contents are bound there. This component only owns the data and changes it.
    /// </summary>
    [UxmlElement]
    public partial class LeaderboardView : UueElement
    {
        int nextPlayer = 1;

        /// <summary>PlayerRow.uxml. Set on the root of LeaderboardView.uxml.</summary>
        [UxmlAttribute]
        public VisualTreeAsset PlayerRowTemplate { get; set; }

        public LeaderboardData Data { get; } = new LeaderboardData();

        Button AddPlayerButton => Ref<Button>();
        Button RemovePlayerButton => Ref<Button>();
        Button SortButton => Ref<Button>();
        ListView Players => Ref<ListView>();

        protected override void OnAttach()
        {
            if (PlayerRowTemplate == null)
                Debug.LogError("[Uue] LeaderboardView: player-row-template is not set.");
            else if (Players != null)
                Players.makeItem = () => PlayerRowTemplate.Instantiate<PlayerRow>();

            if (Data.Players.Count == 0)
                for (int i = 0; i < 3; i++) AddPlayer();

            // Descendants (the ListView and its rows) resolve their bindings against this.
            dataSource = Data;

            On<ClickEvent>(AddPlayerButton, _ => AddPlayer());
            On<ClickEvent>(RemovePlayerButton, _ =>
            {
                if (Data.Players.Count > 0) Data.Players.RemoveAt(0);
            });
            On<ClickEvent>(SortButton, _ => SortByScore());
        }

        void AddPlayer() => Data.Players.Add(new PlayerStanding { Name = $"Player {nextPlayer++}", Score = 0 });

        void SortByScore() => Data.Players.Sort((a, b) => b.Score.CompareTo(a.Score));
    }
}
