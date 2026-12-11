using NUnit.Framework;

namespace Traceback.Tests
{
    [TestFixture]
    public class HarnessSmokeTests
    {
        [Test]
        public void Harness_Runs()
        {
            Assert.AreEqual(2, 1 + 1);
        }
    }
}
