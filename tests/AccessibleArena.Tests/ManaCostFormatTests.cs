using NUnit.Framework;
using AccessibleArena.Core.Services;

namespace AccessibleArena.Tests
{
    [TestFixture]
    public class ManaCostFormatTests
    {
        [TestCase("0", "2, White", true)]         // reduced, or cast without paying
        [TestCase("0", null, true)]               // no printed cost, but castable for nothing right now
        [TestCase("0", "0", false)]               // printed 0 (Ornithopter): never reduced
        [TestCase("1, White", "2, White", false)] // reduced, but still costs mana
        public void IsReducedToFree(string live, string printed, bool expected)
        {
            Assert.AreEqual(expected, ManaTextFormatter.IsReducedToFree(live, printed));
        }
    }
}
