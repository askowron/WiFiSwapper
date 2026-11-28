using System.Security.Cryptography;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WiFiSwapper.Core;

namespace WiFiSwapper.Tests
{
    [TestClass]
    public class PasswordTests
    {
        [TestMethod]
        public void Decrypt_ReturnsOriginalText_WhenSeedMatches()
        {
            string seed = Password.GenerateSeed(20);

            byte[] cipher = Password.Encrypt("Sekretne hasło 123!", seed);

            Assert.AreEqual("Sekretne hasło 123!", Password.Decrypt(cipher, seed));
        }

        [TestMethod]
        public void Encrypt_DoesNotReturnPlainTextBytes()
        {
            byte[] cipher = Password.Encrypt("password", "seed");

            CollectionAssert.AreNotEqual(System.Text.Encoding.UTF8.GetBytes("password"), cipher);
        }

        [TestMethod]
        public void Encrypt_IsDeterministic_ForSameSeed()
        {
            // The IV is all zeros, so the same input and seed always give the same output.
            CollectionAssert.AreEqual(
                Password.Encrypt("password", "seed"),
                Password.Encrypt("password", "seed"));
        }

        [TestMethod]
        public void Decrypt_WithWrongSeed_DoesNotReturnOriginalText()
        {
            byte[] cipher = Password.Encrypt("password", "seed-one");

            string result;
            try
            {
                result = Password.Decrypt(cipher, "seed-two");
            }
            catch (CryptographicException)
            {
                return; // Padding check failed, which is the usual outcome.
            }

            Assert.AreNotEqual("password", result);
        }

        [TestMethod]
        public void Decrypt_ReturnsEmptyString_ForEmptyPassword()
        {
            byte[] cipher = Password.Encrypt(string.Empty, "seed");

            Assert.AreEqual(string.Empty, Password.Decrypt(cipher, "seed"));
        }

        [DataTestMethod]
        [DataRow(1)]
        [DataRow(20)]
        [DataRow(64)]
        public void GenerateSeed_ReturnsRequestedLength(int length)
        {
            Assert.AreEqual(length, Password.GenerateSeed(length).Length);
        }

        [TestMethod]
        public void GenerateSeed_ReturnsDifferentValues()
        {
            Assert.AreNotEqual(Password.GenerateSeed(20), Password.GenerateSeed(20));
        }
    }
}
