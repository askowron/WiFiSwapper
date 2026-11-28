using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WiFiSwapper.Models;

namespace WiFiSwapper.Tests
{
    [TestClass]
    public class WLANProfileTests
    {
        // Shape of a profile written by "netsh wlan export profile ... key=clear".
        private const string ExportedXml =
@"<?xml version=""1.0""?>
<WLANProfile xmlns=""http://www.microsoft.com/networking/WLAN/profile/v1"">
	<name>HomeNet</name>
	<SSIDConfig>
		<SSID>
			<hex>486F6D654E6574</hex>
			<name>HomeNet</name>
		</SSID>
	</SSIDConfig>
	<connectionType>ESS</connectionType>
	<connectionMode>auto</connectionMode>
	<MSM>
		<security>
			<authEncryption>
				<authentication>WPA2PSK</authentication>
				<encryption>AES</encryption>
				<useOneX>false</useOneX>
			</authEncryption>
			<sharedKey>
				<keyType>passPhrase</keyType>
				<protected>false</protected>
				<keyMaterial>secret123</keyMaterial>
			</sharedKey>
		</security>
	</MSM>
	<MacRandomization xmlns=""http://www.microsoft.com/networking/WLAN/profile/v3"">
		<enableRandomization>false</enableRandomization>
		<randomizationSeed>12345</randomizationSeed>
	</MacRandomization>
</WLANProfile>";

        private static string Serialize(WLANProfile profile)
        {
            var serializer = new XmlSerializer(typeof(WLANProfile));
            using (var writer = new StringWriter())
            {
                serializer.Serialize(writer, profile);
                return writer.ToString();
            }
        }

        private static WLANProfile Deserialize(string xml)
        {
            var serializer = new XmlSerializer(typeof(WLANProfile));
            using (var reader = XmlReader.Create(new StringReader(xml)))
            {
                return (WLANProfile)serializer.Deserialize(reader);
            }
        }

        [TestMethod]
        public void Constructor_Wpa2_SetsPassphraseSecurity()
        {
            var profile = new WLANProfile("HomeNet", "WPA2", "secret123");

            Assert.AreEqual("HomeNet", profile.Name);
            Assert.AreEqual("HomeNet", profile.SSIDConfig.SSID.Name);
            Assert.AreEqual("486F6D654E6574", profile.SSIDConfig.SSID.HEX);
            Assert.AreEqual("WPA2PSK", profile.MSM.Security.AuthEncryption.Authentication);
            Assert.AreEqual("AES", profile.MSM.Security.AuthEncryption.Encryption);
            Assert.AreEqual("passPhrase", profile.MSM.Security.SharedKey.KeyType);
            Assert.AreEqual("secret123", profile.MSM.Security.SharedKey.KeyMaterial);
        }

        [TestMethod]
        public void Constructor_Open_SetsNoEncryption()
        {
            var profile = new WLANProfile("Cafe", "OPEN", null);

            Assert.AreEqual("open", profile.MSM.Security.AuthEncryption.Authentication);
            Assert.AreEqual("none", profile.MSM.Security.AuthEncryption.Encryption);
        }

        [TestMethod]
        public void Constructor_Wep_SetsNetworkKey()
        {
            var profile = new WLANProfile("Old", "WEP", "12345");

            Assert.AreEqual("open", profile.MSM.Security.AuthEncryption.Authentication);
            Assert.AreEqual("WEP", profile.MSM.Security.AuthEncryption.Encryption);
            Assert.AreEqual("networkKey", profile.MSM.Security.SharedKey.KeyType);
        }

        [TestMethod]
        public void Constructor_SetsDefaultConnectionSettings()
        {
            var profile = new WLANProfile("HomeNet", "WPA2", "x");

            Assert.AreEqual("ESS", profile.ConnectionType);
            Assert.AreEqual("auto", profile.ConnectionMode);
        }

        [TestMethod]
        public void MacRandomization_SeedIsWithinRange()
        {
            for (int i = 0; i < 100; i++)
            {
                long seed = new MacRandomization().RandomizationSeed;
                Assert.IsTrue(seed >= 0 && seed < 99999999, $"Seed out of range: {seed}");
            }
        }

        [TestMethod]
        public void Hash_IsUppercaseMd5OfName()
        {
            string expected;
            using (var md5 = MD5.Create())
            {
                expected = System.BitConverter
                    .ToString(md5.ComputeHash(Encoding.UTF8.GetBytes("HomeNet")))
                    .Replace("-", "");
            }

            Assert.AreEqual(expected, new WLANProfile("HomeNet", "WPA2", "x").Hash);
        }

        [TestMethod]
        public void Serialize_UsesWlanNamespacesAndOmitsHash()
        {
            string xml = Serialize(new WLANProfile("HomeNet", "WPA2", "secret123"));

            var doc = new XmlDocument();
            doc.LoadXml(xml);

            Assert.AreEqual("WLANProfile", doc.DocumentElement.LocalName);
            Assert.AreEqual("http://www.microsoft.com/networking/WLAN/profile/v1", doc.DocumentElement.NamespaceURI);

            var ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("v1", "http://www.microsoft.com/networking/WLAN/profile/v1");
            ns.AddNamespace("v3", "http://www.microsoft.com/networking/WLAN/profile/v3");
            Assert.IsNotNull(doc.SelectSingleNode("/v1:WLANProfile/v3:MacRandomization", ns));
            Assert.AreEqual("secret123",
                doc.SelectSingleNode("/v1:WLANProfile/v1:MSM/v1:security/v1:sharedKey/v1:keyMaterial", ns)?.InnerText);

            StringAssert.DoesNotMatch(xml, new System.Text.RegularExpressions.Regex("Hash"));
        }

        [TestMethod]
        public void Deserialize_ReadsNetshExport()
        {
            WLANProfile profile = Deserialize(ExportedXml);

            Assert.AreEqual("HomeNet", profile.Name);
            Assert.AreEqual("486F6D654E6574", profile.SSIDConfig.SSID.HEX);
            Assert.AreEqual("WPA2PSK", profile.MSM.Security.AuthEncryption.Authentication);
            Assert.AreEqual("secret123", profile.MSM.Security.SharedKey.KeyMaterial);
            Assert.AreEqual(12345, profile.MacRandomization.RandomizationSeed);
        }

        [TestMethod]
        public void SerializeThenDeserialize_PreservesProfile()
        {
            var original = new WLANProfile("Sieć Domowa", "WPA2", "zażółć");

            WLANProfile copy = Deserialize(Serialize(original));

            Assert.AreEqual(original.Name, copy.Name);
            Assert.AreEqual(original.SSIDConfig.SSID.HEX, copy.SSIDConfig.SSID.HEX);
            Assert.AreEqual(original.MSM.Security.SharedKey.KeyMaterial, copy.MSM.Security.SharedKey.KeyMaterial);
            Assert.AreEqual(original.MacRandomization.RandomizationSeed, copy.MacRandomization.RandomizationSeed);
        }
    }
}
