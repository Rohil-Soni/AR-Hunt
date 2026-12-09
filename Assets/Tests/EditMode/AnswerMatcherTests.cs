using ARHunt.Core;
using NUnit.Framework;

namespace ARHunt.Tests
{
    public class AnswerMatcherTests
    {
        [TestCase("Keyboard", "keyboard")]
        [TestCase("  KEYBOARD ", "keyboard")]
        [TestCase("Bloom filter", "bloomfilter")]
        [TestCase("bloom-filter", "Bloom Filter")]
        [TestCase("17 m", "17m")]
        [TestCase("17m", "17")]
        [TestCase("17", "17m")]
        [TestCase("Zero-knowledge proof", "zero knowledge proof")]
        [TestCase("e.g.", "eg")]
        public void Matches(string input, string accepted) => Assert.IsTrue(AnswerMatcher.IsMatch(input, new[] { accepted }));

        [TestCase("Mouse", "Keyboard")]
        [TestCase("", "Keyboard")]
        [TestCase("   ", "Keyboard")]
        [TestCase("17km", "17m")]
        [TestCase("170", "17")]
        public void Rejects(string input, string accepted) => Assert.IsFalse(AnswerMatcher.IsMatch(input, new[] { accepted }));

        [Test]
        public void AnyOfSeveralAccepted() => Assert.IsTrue(AnswerMatcher.IsMatch("zkp", new[] { "Zero knowledge proof", "ZKP" }));

        [Test]
        public void EmptyAcceptedListNeverMatches()
        {
            Assert.IsFalse(AnswerMatcher.IsMatch("anything", new string[0]));
            Assert.IsFalse(AnswerMatcher.IsMatch("anything", new[] { "", "  " }));
            Assert.IsFalse(AnswerMatcher.HasAnyAnswer(new[] { "", " " }));
        }
    }
}
