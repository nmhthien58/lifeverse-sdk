using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace LifeVerseHub
{
    /// <summary>
    /// Các sự kiện chưa được server trả lời, lưu trong một file, mỗi dòng một sự kiện.
    /// Ghi xuống file trước khi gửi, nên game bị tắt đột ngột vẫn còn.
    /// </summary>
    internal sealed class EventQueue : IDisposable
    {
        internal const int Limit = 10000;
        private const int DropAtOnce = 100;

        private readonly string path;
        private readonly GameContract contract;
        private readonly List<JObject> events = new List<JObject>();
        private StreamWriter writer;

        internal EventQueue(string path, GameContract contract)
        {
            this.path = path;
            this.contract = contract;
            bool broken = false;
            if (File.Exists(path))
            {
                foreach (string line in File.ReadAllLines(path))
                {
                    try { events.Add(Json.Parse(line)); }
                    catch (JsonException) { broken = true; }   // dòng cuối viết dở khi game bị tắt
                }
            }
            if (broken) Rewrite();
            else Open();
        }

        internal IReadOnlyList<JObject> Events => events;
        internal int Count => events.Count;

        /// <summary>Trả về false khi hàng đợi đầy và phải bỏ bớt sự kiện cũ.</summary>
        internal bool Add(JObject envelope)
        {
            bool full = events.Count >= Limit;
            if (full) DropOldest();
            events.Add(envelope);
            Try(() =>
            {
                if (writer == null) Open();
                writer.WriteLine(Json.Write(envelope));
                writer.Flush();
            });
            return !full;
        }

        internal void Remove(HashSet<string> eventIds)
        {
            events.RemoveAll(e => eventIds.Contains((string)e["eventId"]));
            Rewrite();
        }

        public void Dispose()
        {
            writer?.Dispose();
            writer = null;
        }

        /// <summary>Bỏ sự kiện thường trước, giữ sự kiện quan trọng như mua đồ. Bỏ nhiều một lần để không phải viết lại file liên tục.</summary>
        private void DropOldest()
        {
            List<JObject> dropped = events.Where(e => !(contract.Events.TryGetValue((string)e["type"], out EventSpec s) && s.Priority)).Take(DropAtOnce).ToList();
            if (dropped.Count == 0) dropped = events.Take(DropAtOnce).ToList();
            Remove(new HashSet<string>(dropped.Select(e => (string)e["eventId"])));
        }

        private void Rewrite() => Try(() =>
        {
            Dispose();
            Json.ReplaceFile(path, string.Concat(events.Select(e => Json.Write(e) + "\n")));
            Open();
        });

        private void Open() => writer = new StreamWriter(path, true, new UTF8Encoding(false)) { NewLine = "\n" };

        /// <summary>Ổ đĩa đầy hoặc bị khóa thì game vẫn chạy tiếp, sự kiện còn trong bộ nhớ.</summary>
        private static void Try(Action write)
        {
            try { write(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"LifeVerse: không ghi được hàng đợi sự kiện: {e.Message}");
            }
        }
    }
}
