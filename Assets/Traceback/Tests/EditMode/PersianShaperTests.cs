using NUnit.Framework;
using Traceback.Core;

namespace Traceback.Tests
{
    [TestFixture]
    public class PersianShaperTests
    {
        private const string Salam = "سلام";

        [Test]
        public void Shape_JoinsLettersAndUsesLamAlefLigature()
        {
            Assert.AreEqual("ﻡﻼﺳ", PersianShaper.Shape(Salam));
        }

        [Test]
        public void Shape_PersianLetters()
        {
            Assert.AreEqual("ﺏﺎﺘﮐ", PersianShaper.Shape("کتاب"));
        }

        [Test]
        public void Shape_ZwnjBreaksJoiningAndIsRemoved()
        {
            Assert.AreEqual("ﺏﺏ", PersianShaper.Shape("ب‌ب"));
        }

        [Test]
        public void Shape_LatinRunKeepsOrderAndMovesLeft()
        {
            Assert.AreEqual("AB ﻡﻼﺳ", PersianShaper.Shape(Salam + " AB"));
        }

        [Test]
        public void PrepareForRtlText_KeepsLogicalOrderAndReversesLtrRun()
        {
            Assert.AreEqual("ﺳﻼﻡ BA", PersianShaper.PrepareForRtlText(Salam + " AB"));
        }

        [Test]
        public void Shape_PersianDigitsAndPercentFormOneRun()
        {
            Assert.AreEqual("۴۵٪ ﺎﭘﺩﺭ",
                PersianShaper.Shape("ردپا ۴۵٪"));
        }

        [Test]
        public void Shape_NoRtl_ReturnsInputUnchanged()
        {
            Assert.AreEqual("Hello", PersianShaper.Shape("Hello"));
            Assert.AreEqual("Hello", PersianShaper.PrepareForRtlText("Hello"));
            Assert.AreEqual("", PersianShaper.Shape(""));
            Assert.IsNull(PersianShaper.Shape(null));
            Assert.IsNull(PersianShaper.PrepareForRtlText(null));
        }

        [Test]
        public void Shape_ProcessesEachLineSeparatelyAndKeepsLineOrder()
        {
            string result = PersianShaper.Shape(Salam + "\nAB " + Salam);
            Assert.AreEqual("ﻡﻼﺳ\nﻡﻼﺳ AB", result);
        }

        [Test]
        public void Shape_MirrorsBracketsInsideRtlRun()
        {
            string result = PersianShaper.Shape("(" + Salam + ")");
            Assert.AreEqual("(ﻡﻼﺳ)", result);
            Assert.AreEqual('(', result[0]);
            Assert.AreEqual(')', result[result.Length - 1]);
        }

        [Test]
        public void PrepareForRtlText_MirrorsBracketsOutsideLtrRuns()
        {
            Assert.AreEqual(")ﺳﻼﻡ(", PersianShaper.PrepareForRtlText("(" + Salam + ")"));
        }

        [Test]
        public void Shape_SignedNumberStaysOneRun()
        {
            // "ردیابی +9": the sign joins the digit, so the number reads +9 and sits at the visual left.
            string result = PersianShaper.Shape("ت +9");
            Assert.IsTrue(result.StartsWith("+9"), result);
        }

        [Test]
        public void ContainsRtl_DetectsArabicScriptRanges()
        {
            Assert.IsTrue(PersianShaper.ContainsRtl("aس"));
            Assert.IsTrue(PersianShaper.ContainsRtl("ﻻ"));
            Assert.IsFalse(PersianShaper.ContainsRtl("abc 123"));
            Assert.IsFalse(PersianShaper.ContainsRtl(null));
        }
    }
}
