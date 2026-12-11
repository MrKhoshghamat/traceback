using System;
using System.Collections.Generic;
using NUnit.Framework;
using Traceback.Core;

namespace Traceback.Tests
{
    [TestFixture]
    public class RngTests
    {
        [Test]
        public void SeedZero_MatchesGoldenValues()
        {
            var rng = new DeterministicRng(0);
            Assert.AreEqual(0xE220A8397B1DCDAFUL, rng.NextULong());
            Assert.AreEqual(0x6E789E6AA1B965F4UL, rng.NextULong());
            Assert.AreEqual(0x06C45D188009454FUL, rng.NextULong());
        }

        [Test]
        public void SameSeed_GivesSameSequence()
        {
            var a = new DeterministicRng(12345);
            var b = new DeterministicRng(12345);
            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(a.NextULong(), b.NextULong());
            }
        }

        [Test]
        public void CopiedState_ContinuesIdentically()
        {
            var source = new DeterministicRng(7);
            source.NextULong();
            source.NextULong();

            var copy = new DeterministicRng(0) { State = source.State };
            for (int i = 0; i < 50; i++)
            {
                Assert.AreEqual(source.NextULong(), copy.NextULong());
            }
        }

        [Test]
        public void Shuffle_IsDeterministicForSeed()
        {
            var first = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
            var second = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
            new DeterministicRng(99).Shuffle(first);
            new DeterministicRng(99).Shuffle(second);
            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void Shuffle_IsAPermutation()
        {
            var list = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
            new DeterministicRng(2024).Shuffle(list);

            var sorted = new List<int>(list);
            sorted.Sort();
            CollectionAssert.AreEqual(new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, sorted);
        }

        [Test]
        public void NextInt_StaysInRange()
        {
            var rng = new DeterministicRng(31337);
            for (int i = 0; i < 10000; i++)
            {
                int value = rng.NextInt(7);
                Assert.IsTrue(value >= 0 && value < 7, "Out of range: " + value);
            }
        }

        [Test]
        public void NextInt_ZeroThrows()
        {
            var rng = new DeterministicRng(1);
            Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(0));
        }
    }
}
