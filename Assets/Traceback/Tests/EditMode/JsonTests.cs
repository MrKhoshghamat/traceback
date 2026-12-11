using NUnit.Framework;
using Traceback.Core;

namespace Traceback.Tests
{
    [TestFixture]
    public class JsonTests
    {
        [Test]
        public void NestedData_RoundTrips()
        {
            const string text = "{\"a\":[1,2,{\"b\":null,\"c\":true}],\"d\":\"x\",\"e\":false,\"f\":-0.5}";
            JsonNode node = Json.Parse(text);
            Assert.AreEqual(text, Json.Write(node));
            Assert.AreEqual(JsonKind.Array, node["a"].Kind);
            Assert.AreEqual(3, node["a"].Count);
            Assert.AreEqual(-0.5, node["f"].AsDouble());
        }

        [Test]
        public void LongValue_RoundTripsExactly()
        {
            JsonNode node = Json.Parse("{\"n\":9007199254740993}");
            Assert.AreEqual(9007199254740993L, node["n"].AsLong());
            Assert.AreEqual("{\"n\":9007199254740993}", Json.Write(node));
        }

        [Test]
        public void Escapes_RoundTrip()
        {
            const string text = "\"a\\\"b\\\\c\\n\\t\\u0001\"";
            JsonNode node = Json.Parse(text);
            Assert.AreEqual("a\"b\\c\n\t\u0001", node.AsString());
            Assert.AreEqual(text, Json.Write(node));
        }

        [Test]
        public void PersianText_RoundTrips()
        {
            const string written = "\"سلام\"";
            JsonNode node = Json.Parse(written);
            Assert.AreEqual("سلام", node.AsString());
            Assert.AreEqual(written, Json.Write(node));

            JsonNode escaped = Json.Parse("\"\\u0633\\u0644\\u0627\\u0645\"");
            Assert.AreEqual("سلام", escaped.AsString());
        }

        [Test]
        public void SurrogatePair_Decodes()
        {
            JsonNode node = Json.Parse("\"\\uD83D\\uDE00\"");
            Assert.AreEqual("\U0001F600", node.AsString());
        }

        [Test]
        public void TrailingComma_IsRejected()
        {
            Assert.Throws<JsonException>(() => Json.Parse("[1,2,]"));
            Assert.Throws<JsonException>(() => Json.Parse("{\"a\":1,}"));
        }

        [Test]
        public void Comments_AreRejected()
        {
            Assert.Throws<JsonException>(() => Json.Parse("// note\n{}"));
            Assert.Throws<JsonException>(() => Json.Parse("{} /* note */"));
        }

        [Test]
        public void SingleQuotes_AreRejected()
        {
            Assert.Throws<JsonException>(() => Json.Parse("'abc'"));
        }

        [Test]
        public void TrailingGarbage_IsRejected()
        {
            Assert.Throws<JsonException>(() => Json.Parse("{} x"));
        }

        [Test]
        public void UnterminatedString_IsRejected()
        {
            Assert.Throws<JsonException>(() => Json.Parse("\"abc"));
        }

        [Test]
        public void ErrorMessage_IncludesPosition()
        {
            JsonException ex = Assert.Throws<JsonException>(() => Json.Parse("[1,2,]"));
            StringAssert.Contains("position", ex.Message);
        }

        [Test]
        public void Builders_KeepInsertionOrder_AndReplaceInPlace()
        {
            JsonNode node = JsonNode.Obj()
                .Set("first", JsonNode.Num(1))
                .Set("second", JsonNode.Str("two"))
                .Set("first", JsonNode.Num(3));
            Assert.AreEqual("{\"first\":3,\"second\":\"two\"}", Json.Write(node));

            JsonNode list = JsonNode.Arr().Add(JsonNode.Bool(true)).Add(JsonNode.Null());
            Assert.AreEqual("[true,null]", Json.Write(list));
        }

        [Test]
        public void KindMismatch_ThrowsJsonException()
        {
            JsonNode text = JsonNode.Str("abc");
            Assert.Throws<JsonException>(() => text.AsInt());
        }
    }
}
