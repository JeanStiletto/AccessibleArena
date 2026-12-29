using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using AccessibleArena.Core.Services;

namespace AccessibleArena.Tests
{
    [TestFixture]
    public class StationTextFormatterTests
    {
        private static (uint, string) Station => (373u, "Station");

        private static List<StationTextFormatter.Level> Hearthhull() => new List<StationTextFormatter.Level>
        {
            new StationTextFormatter.Level { Requirement = "2+", Abilities = { (1u, "Draw two cards.") } },
            new StationTextFormatter.Level
            {
                Requirement = "8+", PowerToughness = "6/7",
                Abilities = { (8u, "Flying"), (15u, "Vigilance"), (2u, "Each opponent loses 2 life.") }
            }
        };

        private static List<string> Build(List<(uint, string)> lines, bool onBattlefield) =>
            StationTextFormatter.BuildLines(lines, Hearthhull(), onBattlefield, n => $"From {n} counters", "not active");

        [Test]
        public void InHand_GrantedAbilitiesMoveIntoTheirLevels()
        {
            var lines = new List<(uint, string)>
            {
                (9u, "Enters tapped."), Station, (1u, "Draw two cards."), (8u, "Flying"), (15u, "Vigilance"),
                (2u, "Each opponent loses 2 life.")
            };
            CollectionAssert.AreEqual(new[]
            {
                "Enters tapped.", "Station.",
                "From 2 counters: Draw two cards.",
                "From 8 counters, 6/7: Flying, Vigilance, Each opponent loses 2 life."
            }, Build(lines, onBattlefield: false));
        }

        [Test]
        public void OnBattlefield_LevelsNotReachedAreMarkedInactive()
        {
            var lines = new List<(uint, string)> { Station, (1u, "Draw two cards.") };
            CollectionAssert.AreEqual(new[]
            {
                "Station.",
                "From 2 counters: Draw two cards.",
                "From 8 counters, 6/7, not active: Flying, Vigilance, Each opponent loses 2 life."
            }, Build(lines, onBattlefield: true));
        }

        [Test]
        public void AbilityOutsideTheLevels_StaysInTheList()
        {
            var lines = new List<(uint, string)> { Station, (1u, "Draw two cards."), (104u, "Trample") };
            var result = Build(lines, onBattlefield: true);
            Assert.AreEqual("Trample", result.Last());
            Assert.AreEqual(4, result.Count);
        }
    }
}
