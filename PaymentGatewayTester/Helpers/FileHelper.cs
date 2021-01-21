using PaymentGatewayTester.Models;
using System.IO;
using System.Xml.Serialization;

namespace PaymentGatewayTester.Helpers
{
    public class FileHelper
    {
        public static Settings LoadSettings(string settingsFilePath)
        {
            if (!File.Exists(settingsFilePath))
            {
                TestSettings ts = new TestSettings();
                return ts.GetTestSettings();
            }

            return ReadFromXmlFile<Settings>(settingsFilePath);
        }

        public static void SaveSettings(string settingsFilePath, Settings settings)
        {
            WriteToXmlFile<Settings>(settingsFilePath, settings);
        }

        public static void WriteToXmlFile<T>(string filePath, T objectToWrite, bool append = false) where T : new()
        {
            TextWriter writer = null;
            try
            {
                var serializer = new XmlSerializer(typeof(T));
                writer = new StreamWriter(filePath, append);
                serializer.Serialize(writer, objectToWrite);
                writer.Flush();
            }
            finally
            {
                writer?.Close();
            }
        }

        public static T ReadFromXmlFile<T>(string filePath) where T : new()
        {
            TextReader reader = null;
            try
            {
                var serializer = new XmlSerializer(typeof(T));
                reader = new StreamReader(filePath);
                return (T)serializer.Deserialize(reader);
            }
            finally
            {
                reader?.Close();
            }
        }
    }
}
