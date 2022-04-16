using Newtonsoft.Json;
using System.IO;

namespace SCE.ViaBtc.Common.Services
{
    public class SerializerService
    {
        public static void WriteToJsonFile<T>(string filePath, T objectToWrite) where T : new()
        {
            TextWriter writer = null;
            try
            {
                string contentsToWriteToFile = SerializeJson(objectToWrite);
                writer = new StreamWriter(filePath);
                writer.Write(contentsToWriteToFile);
                writer.Flush();
            }
            finally
            {
                writer?.Close();
            }
        }

        public static T ReadFromJsonFile<T>(string filePath) where T : new()
        {
            if (!File.Exists(filePath))
                using (File.Create(filePath)) { }

            TextReader reader = null;
            try
            {
                reader = new StreamReader(filePath);
                string fileContents = reader.ReadToEnd();
                return JsonConvert.DeserializeObject<T>(fileContents);
            }
            finally
            {
                reader?.Close();
            }
        }

        public static string SerializeJson<T>(T obj)
        {
            return JsonConvert.SerializeObject(obj, Formatting.Indented);
        }
    }
}
