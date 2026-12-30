using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace LifeVerseHub
{
    /// <summary>Đọc ghi JSON và file, dùng chung trong SDK.</summary>
    internal static class Json
    {
        /// <summary>Giữ nguyên chuỗi thời gian. Mặc định Newtonsoft đổi chuỗi giống ngày giờ sang kiểu khác.</summary>
        internal static JObject Parse(string text)
        {
            using var reader = new JsonTextReader(new StringReader(text)) { DateParseHandling = DateParseHandling.None };
            return JObject.Load(reader);
        }

        internal static string Write(JToken token) => token.ToString(Formatting.None);

        /// <summary>Đọc file; null khi chưa có hoặc file hỏng.</summary>
        internal static JObject ReadFile(string path)
        {
            try
            {
                return File.Exists(path) ? Parse(File.ReadAllText(path)) : null;
            }
            catch (Exception e) when (e is JsonException || e is IOException)
            {
                UnityEngine.Debug.LogWarning($"LifeVerse: không đọc được {path}: {e.Message}");
                return null;
            }
        }

        /// <summary>Ghi ra file tạm rồi mới thay file cũ, nên tắt máy giữa chừng cũng không còn file viết dở.</summary>
        internal static void ReplaceFile(string path, string text)
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, text, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        /// <summary>InsufficientBalance thành INSUFFICIENT_BALANCE, đúng cách viết trong openapi.yaml.</summary>
        internal static string ToCode(Enum value)
        {
            var code = new StringBuilder();
            foreach (char c in value.ToString())
            {
                if (char.IsUpper(c) && code.Length > 0) code.Append('_');
                code.Append(char.ToUpperInvariant(c));
            }
            return code.ToString();
        }

        internal static T FromCode<T>(string code, T unknown) where T : struct, Enum =>
            code != null && Enum.TryParse(code.Replace("_", ""), true, out T value) ? value : unknown;
    }
}
