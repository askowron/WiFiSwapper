using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WiFiSwapper.Code.Extensions;
using WiFiSwapper.Core.Extensions;

namespace WiFiSwapper.Tests
{
    [TestClass]
    public class StringExtTests
    {
        [TestMethod]
        public void ToHEX_ReturnsUppercaseHexWithoutSeparators()
        {
            Assert.AreEqual("4D7957694669", "MyWiFi".ToHEX());
        }

        [TestMethod]
        public void ToHEX_ReturnsEmptyString_ForEmptyInput()
        {
            Assert.AreEqual(string.Empty, string.Empty.ToHEX());
        }

        [TestMethod]
        public void Base64_EncodesToAsciiBytesOfBase64Text()
        {
            byte[] encoded = "abc".Base64();

            Assert.AreEqual("YWJj", Encoding.ASCII.GetString(encoded));
        }

        [TestMethod]
        public void Base64_RoundTripsUnicodeText()
        {
            const string text = "<name>Sieć Zażółć</name>";

            Assert.AreEqual(text, text.Base64().Base64());
        }

        [TestMethod]
        public void ToByteArray_UsesUtf8()
        {
            CollectionAssert.AreEqual(new byte[] { 0xC5, 0x82 }, "ł".ToByteArray());
        }

        [TestMethod]
        public void IN_ReturnsTrue_WhenValueIsInList()
        {
            Assert.IsTrue("WEP".IN("OPEN", "WEP"));
        }

        [TestMethod]
        public void IN_IsCaseSensitive()
        {
            Assert.IsFalse("wep".IN("OPEN", "WEP"));
        }
    }

    [TestClass]
    public class ByteArrayExtTests
    {
        [TestMethod]
        public void AsString_IsInverseOfToByteArray()
        {
            Assert.AreEqual("zażółć", "zażółć".ToByteArray().AsString());
        }
    }

    [TestClass]
    public class NumberExtTests
    {
        [DataTestMethod]
        [DataRow(5, 0, 5)]
        [DataRow(-3, 0, 0)]
        [DataRow(10, 28, 28)]
        public void NotLessThan_ClampsToMinimum(int value, int min, int expected)
        {
            Assert.AreEqual(expected, value.NotLessThan(min));
        }

        [TestMethod]
        public void ToInt_RoundsDown()
        {
            Assert.AreEqual(2, 2.9m.ToInt());
            Assert.AreEqual(-2, (-1.5m).ToInt());
        }
    }
}
