using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Collections.Generic;

namespace AutoLineClient.Services
{
    public static class General
    {
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            AllowTrailingCommas = true,
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public static JsonSerializerOptions JsonOptions() => _jsonOptions;

        public static string SerializeObject<T>(T modelObject)
            => JsonSerializer.Serialize(modelObject, _jsonOptions);

        public static T? DeserializeObject<T>(string jsonString)
            => JsonSerializer.Deserialize<T>(jsonString, _jsonOptions);

        public static StringContent GenerateStringContent<T>(T data)
            => new StringContent(SerializeObject(data), Encoding.UTF8, "application/json");

        public static IList<T> DeserializeJsonStringList<T>(string jsonString)
            => JsonSerializer.Deserialize<IList<T>>(jsonString, _jsonOptions) ?? new List<T>();
    }
}
