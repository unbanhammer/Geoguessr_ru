using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GeoGuessrRuPatcher;

internal enum PatchState
{
    NoAsar,
    NotInstalled,
    Installed,
    BackupOnly
}

/// <summary>
/// Безопасная модификация app.asar. Оригинал сохраняется отдельно,
/// а запись нового архива проходит через временный файл и атомарную замену.
/// </summary>
internal static class AsarPatcher
{
    private const string PatchMarker = "__GGRU_PATCH__";
    private const string PatchComment = "/* __GGRU_PATCH__ */";
    private const string MainEntry = "dist/main.js";
    private const uint MaxHeaderJsonSize = 64u * 1024u * 1024u;

    public static PatchState GetState(string asarPath, string backupPath)
    {
        if (!File.Exists(asarPath)) return PatchState.NoAsar;
        if (IsPatched(asarPath)) return PatchState.Installed;
        return File.Exists(backupPath) ? PatchState.BackupOnly : PatchState.NotInstalled;
    }

    // Читает только dist/main.js. Проверка состояния больше не загружает весь архив
    // в память при каждом изменении пути в окне.
    public static bool IsPatched(string asarPath)
    {
        AsarArchive archive = ReadArchive(asarPath, MainEntry);
        AsarEntry main = archive.Entries.FirstOrDefault(e => e.Path == MainEntry)
            ?? throw new InvalidDataException("В app.asar не найден " + MainEntry);
        string text = Encoding.UTF8.GetString(main.Data);
        return text.Contains(PatchMarker, StringComparison.Ordinal);
    }

    public static void Install(string asarPath, string backupPath, string translatorCode, bool allowOnlineTranslation, Action<string> log)
    {
        if (string.IsNullOrWhiteSpace(translatorCode))
            throw new ArgumentException("Код переводчика пуст.", nameof(translatorCode));
        if (!File.Exists(asarPath))
            throw new FileNotFoundException("Файл app.asar не найден.", asarPath);

        bool wasPatched = IsPatched(asarPath);

        if (wasPatched)
        {
            if (!File.Exists(backupPath))
            {
                throw new InvalidOperationException(
                    "Русификатор уже установлен, но app.asar.original не найден. " +
                    "Повторная установка остановлена, чтобы не потерять исходный файл. " +
                    "Восстановите файлы игры через Steam.");
            }

            ValidateOriginalBackup(backupPath);
            log("Проверенная резервная копия найдена. Возвращаю оригинал перед обновлением патча...");
            AtomicCopy(backupPath, asarPath);
        }
        else
        {
            log("Создаю резервную копию текущего app.asar...");
            AtomicCopy(asarPath, backupPath);
            ValidateOriginalBackup(backupPath);
        }

        AsarArchive archive = ReadArchive(asarPath);
        AsarEntry main = archive.Entries.FirstOrDefault(e => e.Path == MainEntry)
            ?? throw new InvalidDataException("В app.asar не найден " + MainEntry);

        string mainText = Encoding.UTF8.GetString(main.Data);
        int markerIndex = mainText.IndexOf(PatchComment, StringComparison.Ordinal);
        if (markerIndex < 0) markerIndex = mainText.IndexOf(PatchMarker, StringComparison.Ordinal);
        if (markerIndex >= 0)
        {
            // Срезаем только наш хвостовой блок. Старый патч создавался в конце main.js.
            log("Удаляю предыдущий блок русификатора...");
            mainText = mainText.Substring(0, markerIndex);
        }

        main.Data = Encoding.UTF8.GetBytes(mainText.TrimEnd() + "\n" + BuildPatch(translatorCode, allowOnlineTranslation));

        log("Перепаковываю app.asar во временный файл...");
        WriteArchiveAtomically(asarPath, archive);

        log("Проверяю установленный патч...");
        if (!IsPatched(asarPath))
        {
            AtomicCopy(backupPath, asarPath);
            throw new InvalidOperationException("Проверка патча не пройдена. Исходный app.asar восстановлен.");
        }
    }

    public static void Restore(string asarPath, string backupPath, Action<string> log)
    {
        if (!File.Exists(asarPath))
            throw new FileNotFoundException("Текущий app.asar не найден.", asarPath);
        if (!File.Exists(backupPath))
            throw new FileNotFoundException("Резервная копия не найдена:\n" + backupPath);

        // Не позволяем откатить свежий файл игры к старой копии после обновления Steam.
        if (!IsPatched(asarPath))
        {
            throw new InvalidOperationException(
                "Текущий app.asar уже не содержит русификатор. " +
                "Возможно, Steam обновил игру. Файл оставлен без изменений, " +
                "чтобы не заменить его старой версией.");
        }

        ValidateOriginalBackup(backupPath);
        log("Резервная копия проверена. Восстанавливаю оригинальный app.asar...");
        AtomicCopy(backupPath, asarPath);

        if (IsPatched(asarPath))
            throw new InvalidDataException("После восстановления в app.asar всё ещё обнаружен патч.");
    }

    private static void ValidateOriginalBackup(string backupPath)
    {
        if (!File.Exists(backupPath))
            throw new FileNotFoundException("Оригинальная резервная копия не найдена.", backupPath);

        if (IsPatched(backupPath))
            throw new InvalidDataException(
                "Резервная копия сама содержит русификатор. Она не будет использована, " +
                "чтобы не закрепить повреждённое состояние.");
    }

    private static void AtomicCopy(string sourcePath, string destinationPath)
    {
        string source = Path.GetFullPath(sourcePath);
        string destination = Path.GetFullPath(destinationPath);
        if (string.Equals(source, destination, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Источник и назначение совпадают.");

        string directory = Path.GetDirectoryName(destination)
            ?? throw new IOException("Не удалось определить папку назначения.");
        Directory.CreateDirectory(directory);
        string tempPath = Path.Combine(directory, "." + Path.GetFileName(destination) + "." + Guid.NewGuid().ToString("N") + ".tmp");

        try
        {
            File.Copy(source, tempPath, false);
            using (var stream = new FileStream(tempPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                stream.Flush(flushToDisk: true);

            if (File.Exists(destination))
                File.Replace(tempPath, destination, null, ignoreMetadataErrors: true);
            else
                File.Move(tempPath, destination);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try { File.Delete(tempPath); } catch { }
            }
        }
    }

    private static string BuildPatch(string translatorCode, bool allowOnlineTranslation)
    {
        string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(translatorCode));
        string onlineFlag = allowOnlineTranslation ? "true" : "false";
        return $$"""
/* __GGRU_PATCH__ */
;(function () {
  try {
    var electron = require("electron");
    var app = electron.app;
    var CODE = Buffer.from("{{b64}}", "base64").toString("utf8");
    var STEAM_NAME = "";
    try {
      if (typeof Sr !== "undefined" && Sr && Sr.friends) {
        STEAM_NAME = Sr.friends().getPersonaName() || "";
      }
    } catch (e) {}
    var STEAM_SCRIPT = STEAM_NAME
      ? ("window.__ggRuSteamName=" + JSON.stringify(STEAM_NAME) + ";\n")
      : "";
    var INJECT = "window.__ggRuAllowOnlineTranslation={{onlineFlag}};\n" + STEAM_SCRIPT + CODE;
    function inject(wc) {
      try {
        var frames = (wc.mainFrame && wc.mainFrame.framesInSubtree) || [];
        for (var i = 0; i < frames.length; i++) {
          var f = frames[i];
          try {
            if (f.url && new URL(f.url).origin === "https://www.geoguessr.com") {
              f.executeJavaScript(INJECT, false).catch(function () {});
            }
          } catch (e) {}
        }
      } catch (e) {}
    }
    app.on("web-contents-created", function (_e, wc) {
      wc.on("did-frame-finish-load", function () {
        inject(wc);
        setTimeout(function () { inject(wc); }, 1500);
        setTimeout(function () { inject(wc); }, 4000);
      });
      wc.on("did-finish-load", function () { inject(wc); });
    });
  } catch (e) {}
})();
""";
    }

    private static AsarArchive ReadArchive(string path, string? onlyEntry = null)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var br = new BinaryReader(fs, Encoding.UTF8, leaveOpen: true);

        uint prefix = br.ReadUInt32();
        uint headerSize = br.ReadUInt32();
        uint payloadSize = br.ReadUInt32();
        uint jsonSize = br.ReadUInt32();

        if (prefix != 4)
            throw new InvalidDataException("Неизвестный формат app.asar (ожидался префикс 4).");
        if (jsonSize == 0 || jsonSize > MaxHeaderJsonSize)
            throw new InvalidDataException("Некорректный размер заголовка app.asar.");
        if (payloadSize < 4 || headerSize != payloadSize + 4 ||
            payloadSize < jsonSize + 4 || payloadSize - (jsonSize + 4) > 3)
            throw new InvalidDataException("Повреждена структура заголовка app.asar.");
        if (headerSize > fs.Length - 8)
            throw new InvalidDataException("Заголовок app.asar выходит за границы файла.");

        byte[] jsonBytes = br.ReadBytes((int)jsonSize);
        if (jsonBytes.Length != (int)jsonSize)
            throw new EndOfStreamException("Не удалось дочитать заголовок app.asar.");

        string json = Encoding.UTF8.GetString(jsonBytes);
        JsonObject root = JsonNode.Parse(json) as JsonObject
            ?? throw new InvalidDataException("Заголовок app.asar не является JSON-объектом.");
        JsonObject files = root["files"] as JsonObject
            ?? throw new InvalidDataException("В заголовке app.asar нет списка files.");

        var entries = new List<AsarEntry>();
        Walk(files, "", entries);

        long dataBase = checked(8L + headerSize);
        if (dataBase > fs.Length)
            throw new InvalidDataException("Область данных app.asar отсутствует.");

        // Проверяем все диапазоны до чтения. Перекрывающиеся файлы и выходы за границы
        // говорят о повреждённом заголовке, поэтому запись в такой архив запрещена.
        foreach (AsarEntry entry in entries)
        {
            if (entry.Offset < 0 || entry.Size < 0 || entry.Size > int.MaxValue)
                throw new InvalidDataException("Некорректный offset/size у " + entry.Path);
            long available = fs.Length - dataBase;
            if (entry.Offset > available || entry.Size > available - entry.Offset)
                throw new InvalidDataException("Файл " + entry.Path + " выходит за границы app.asar.");
        }

        long previousStart = -1;
        long previousSize = -1;
        long previousEnd = 0;
        foreach (AsarEntry entry in entries.Where(e => e.Size > 0).OrderBy(e => e.Offset))
        {
            if (entry.Offset < previousEnd &&
                !(entry.Offset == previousStart && entry.Size == previousSize))
                throw new InvalidDataException("Перекрываются данные файлов app.asar около " + entry.Path);

            if (entry.Offset >= previousEnd)
            {
                previousStart = entry.Offset;
                previousSize = entry.Size;
                previousEnd = checked(entry.Offset + entry.Size);
            }
        }

        foreach (AsarEntry entry in entries)
        {
            if (onlyEntry != null && !string.Equals(entry.Path, onlyEntry, StringComparison.Ordinal))
                continue;
            fs.Position = checked(dataBase + entry.Offset);
            entry.Data = ReadExactly(fs, entry.Size);
        }

        return new AsarArchive(root, entries);
    }

    private static void Walk(JsonObject files, string prefix, List<AsarEntry> entries)
    {
        foreach (KeyValuePair<string, JsonNode?> pair in files)
        {
            if (pair.Value is not JsonObject node) continue;

            string path = prefix.Length == 0 ? pair.Key : prefix + "/" + pair.Key;
            if (node["files"] is JsonObject childFiles)
            {
                Walk(childFiles, path, entries);
                continue;
            }

            if (node["unpacked"] is JsonValue unpackedValue &&
                unpackedValue.TryGetValue(out bool unpacked) && unpacked)
                continue;
            if (node.ContainsKey("link")) continue;

            long offset = ParseLong(node["offset"], path + ".offset");
            long size = ParseLong(node["size"], path + ".size");
            entries.Add(new AsarEntry(path, node, offset, size));
        }
    }

    private static void WriteArchiveAtomically(string asarPath, AsarArchive archive)
    {
        long offset = 0;
        var payloadBlocks = new List<byte[]>();
        var offsetsByHash = new Dictionary<string, List<(byte[] Data, long Offset)>>(StringComparer.Ordinal);
        foreach (AsarEntry entry in archive.Entries)
        {
            entry.Node["size"] = entry.Data.Length;
            string hashKey = Convert.ToHexString(SHA256.HashData(entry.Data));
            long entryOffset = -1;

            if (offsetsByHash.TryGetValue(hashKey, out List<(byte[] Data, long Offset)>? matches))
            {
                foreach (var match in matches)
                {
                    if (match.Data.AsSpan().SequenceEqual(entry.Data))
                    {
                        entryOffset = match.Offset;
                        break;
                    }
                }
            }
            else
            {
                matches = new List<(byte[] Data, long Offset)>();
                offsetsByHash.Add(hashKey, matches);
            }

            if (entryOffset < 0)
            {
                entryOffset = offset;
                offset = checked(offset + entry.Data.Length);
                payloadBlocks.Add(entry.Data);
                offsetsByHash[hashKey].Add((entry.Data, entryOffset));
            }

            entry.Node["offset"] = entryOffset.ToString(CultureInfo.InvariantCulture);
            UpdateIntegrity(entry.Node, entry.Data);
        }

        var options = new JsonSerializerOptions
        {
            WriteIndented = false,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        byte[] jsonBytes = Encoding.UTF8.GetBytes(archive.Root.ToJsonString(options));
        if (jsonBytes.Length == 0 || jsonBytes.Length > MaxHeaderJsonSize)
            throw new InvalidDataException("Размер заголовка после упаковки недопустим.");

        int paddedJsonLength = checked((jsonBytes.Length + 3) & ~3);
        uint payloadSize = checked((uint)(4 + paddedJsonLength));
        uint headerSize = checked(payloadSize + 4u);
        string directory = Path.GetDirectoryName(Path.GetFullPath(asarPath))
            ?? throw new IOException("Не удалось определить папку app.asar.");
        string tempPath = Path.Combine(directory, ".app.asar." + Guid.NewGuid().ToString("N") + ".tmp");

        try
        {
            using (var fs = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var bw = new BinaryWriter(fs, Encoding.UTF8, leaveOpen: true))
            {
                bw.Write(4u);
                bw.Write(headerSize);
                bw.Write(payloadSize);
                bw.Write((uint)jsonBytes.Length);
                bw.Write(jsonBytes);
                int paddingLength = paddedJsonLength - jsonBytes.Length;
                if (paddingLength > 0) bw.Write(new byte[paddingLength]);
                foreach (byte[] block in payloadBlocks) bw.Write(block);
                bw.Flush();
                fs.Flush(flushToDisk: true);
            }

            // Проверяем временный архив до замены работающего файла.
            AsarArchive check = ReadArchive(tempPath, MainEntry);
            AsarEntry checkMain = check.Entries.FirstOrDefault(e => e.Path == MainEntry)
                ?? throw new InvalidDataException("В собранном архиве отсутствует dist/main.js.");
            if (!Encoding.UTF8.GetString(checkMain.Data).Contains(PatchMarker, StringComparison.Ordinal))
                throw new InvalidDataException("Проверка временного архива не обнаружила патч.");

            File.Replace(tempPath, asarPath, null, ignoreMetadataErrors: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try { File.Delete(tempPath); } catch { }
            }
        }
    }

    private static void UpdateIntegrity(JsonObject node, byte[] data)
    {
        if (node["integrity"] is not JsonObject integrity) return;

        string hash = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        integrity["hash"] = hash;
        int blockSize = ParseInt(integrity["blockSize"]);
        var blocks = new JsonArray();

        if (blockSize > 0 && data.Length > blockSize)
        {
            for (int i = 0; i < data.Length; i += blockSize)
            {
                int length = Math.Min(blockSize, data.Length - i);
                byte[] block = new byte[length];
                Buffer.BlockCopy(data, i, block, 0, length);
                blocks.Add(JsonValue.Create(Convert.ToHexString(SHA256.HashData(block)).ToLowerInvariant()));
            }
        }
        else
        {
            blocks.Add(JsonValue.Create(hash));
        }
        integrity["blocks"] = blocks;
    }

    private static long ParseLong(JsonNode? node, string what)
    {
        if (node is JsonValue value)
        {
            if (value.TryGetValue(out long number)) return number;
            if (value.TryGetValue(out string? text) &&
                long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                return number;
        }
        throw new InvalidDataException("Не удалось прочитать " + what + " в заголовке app.asar.");
    }

    private static int ParseInt(JsonNode? node)
    {
        if (node is JsonValue value)
        {
            if (value.TryGetValue(out int number)) return number;
            if (value.TryGetValue(out string? text) &&
                int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
                return number;
        }
        return 0;
    }

    private static byte[] ReadExactly(Stream stream, long size)
    {
        if (size < 0 || size > int.MaxValue)
            throw new InvalidDataException("Недопустимый размер файла внутри app.asar.");
        byte[] buffer = new byte[(int)size];
        int read = 0;
        while (read < buffer.Length)
        {
            int count = stream.Read(buffer, read, buffer.Length - read);
            if (count <= 0) throw new EndOfStreamException("Неожиданный конец app.asar.");
            read += count;
        }
        return buffer;
    }

    private sealed class AsarArchive
    {
        public AsarArchive(JsonObject root, List<AsarEntry> entries)
        {
            Root = root;
            Entries = entries;
        }
        public JsonObject Root { get; }
        public List<AsarEntry> Entries { get; }
    }

    private sealed class AsarEntry
    {
        public AsarEntry(string path, JsonObject node, long offset, long size)
        {
            Path = path;
            Node = node;
            Offset = offset;
            Size = size;
            Data = Array.Empty<byte>();
        }
        public string Path { get; }
        public JsonObject Node { get; }
        public long Offset { get; }
        public long Size { get; }
        public byte[] Data { get; set; }
    }
}
