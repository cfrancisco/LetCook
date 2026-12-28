using System.Linq;
using NUnit.Framework;
using Undercooked.Credits;

namespace Undercooked.Tests
{
    /// <summary>Checks on CreditsConfig and the text the credits screen shows.</summary>
    public class CreditsConfigTests
    {
        [Test]
        public void EverySectionHasAHeadingAndAtLeastOneLine()
        {
            foreach (var section in CreditsConfig.Sections)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(section.Heading));
                Assert.IsNotEmpty(section.Lines, section.Heading);
                Assert.IsTrue(section.Lines.All(l => !string.IsNullOrWhiteSpace(l)), section.Heading);
            }
        }

        [Test]
        public void CreditsNameTheBaseGameAndTheMusicLicense()
        {
            string text = CreditsUI.BuildText();
            StringAssert.Contains("Dalton Lima", text);
            StringAssert.Contains("PlayOnLoop.com (CC BY 4.0)", text);
        }

        [Test]
        public void TextHasEveryHeadingAndLineInOrder()
        {
            string text = CreditsUI.BuildText();
            int position = 0;
            foreach (var section in CreditsConfig.Sections)
            {
                foreach (var part in new[] { section.Heading }.Concat(section.Lines))
                {
                    int found = text.IndexOf(part, position, System.StringComparison.Ordinal);
                    Assert.GreaterOrEqual(found, 0, part);
                    position = found + part.Length;
                }
            }
        }
    }
}
