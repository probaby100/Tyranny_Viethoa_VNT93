using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace TyrannyVietHoa
{
    /// <summary>
    /// Compact binary dictionary (.tvh) for Tyranny Viet Hoa.
    /// Zero native/P-Invoke dependencies (pure managed C# LZ4 block + IEEE 802.3 CRC32).
    /// Format (TVH1):
    ///   [4B] Magic "TVH1"
    ///   [4B] uint32 flags:
    ///          0 = uncompressed raw payload starting at offset 16
    ///          2 = LZ4 block compressed payload starting at offset 16:
    ///              [4B] uint32 uncompressedLength
    ///              [..] raw LZ4 block compressed stream
    ///   [4B] uint32 payload CRC32 (IEEE 802.3 over uncompressed payload)
    ///   [4B] uint32 uncompressed payload length
    ///   [..] Uncompressed payload:
    ///        - string BuildTag
    ///        - int32 TableCount
    ///          For each table:
    ///            - string TableKey (lowercase normalized relative path, e.g. "text/game/gui.stringtable")
    ///            - int32 EntryCount
    ///              For each entry:
    ///                - int32 StringID
    ///                - byte Mask (bit0=vi100_def, bit1=vi100_fem, bit2=vi50_def, bit3=vi50_fem)
    ///                - strings present according to Mask (UTF-8 length-prefixed via BinaryReader.ReadString)
    ///        - int32 CreditsCount
    ///          For each credit:
    ///            - string EnglishText
    ///            - string Vi100Text
    ///            - string Vi50Text
    /// </summary>
    public sealed class TvhStore
    {
        public struct EntryData
        {
            public string Vi100Def;
            public string Vi100Fem;
            public string Vi50Def;
            public string Vi50Fem;
        }

        public struct CreditData
        {
            public string Vi100;
            public string Vi50;
        }

        public string BuildTag { get; private set; }
        public int TableCount { get; private set; }
        public int EntryCount { get; private set; }
        public int CreditCount { get; private set; }

        private readonly Dictionary<string, Dictionary<int, EntryData>> _tables =
            new Dictionary<string, Dictionary<int, EntryData>>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, CreditData> _credits =
            new Dictionary<string, CreditData>(StringComparer.Ordinal);

        private static readonly uint[] CrcTable = BuildCrc32Table();

        private static uint[] BuildCrc32Table()
        {
            uint[] table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                {
                    c = ((c & 1u) != 0) ? (0xEDB88320u ^ (c >> 1)) : (c >> 1);
                }
                table[i] = c;
            }
            return table;
        }

        public static uint ComputeCrc32(byte[] data)
        {
            uint crc = 0xFFFFFFFFu;
            for (int i = 0; i < data.Length; i++)
            {
                crc = CrcTable[(crc ^ data[i]) & 0xFFu] ^ (crc >> 8);
            }
            return crc ^ 0xFFFFFFFFu;
        }

        public static string NormalizeTableKey(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            string s = raw.Replace('\\', '/').Trim().ToLowerInvariant();
            // Strip leading "./" or "/" or localized prefix if any
            while (s.StartsWith("./", StringComparison.Ordinal)) s = s.Substring(2);
            while (s.StartsWith("/", StringComparison.Ordinal)) s = s.Substring(1);
            int idx = s.IndexOf("/text/", StringComparison.Ordinal);
            if (idx >= 0) s = s.Substring(idx + 1);
            if (!s.EndsWith(".stringtable", StringComparison.Ordinal))
            {
                s = s + ".stringtable";
            }
            return s;
        }

        /// <summary>
        /// Zero-dependency pure-C# managed LZ4 block decompressor (no native DLLs / no P/Invoke).
        /// </summary>
        public static byte[] Lz4BlockDecompress(byte[] src, int srcOffset, int srcLength, int uncompressedLength)
        {
            if (uncompressedLength < 0)
            {
                throw new InvalidDataException("Invalid LZ4 uncompressed length: " + uncompressedLength);
            }
            byte[] dst = new byte[uncompressedLength];
            if (uncompressedLength == 0)
            {
                return dst;
            }
            if (src == null || srcOffset < 0 || srcLength < 0 || srcOffset + srcLength > src.Length)
            {
                throw new InvalidDataException("Invalid LZ4 source buffer bounds");
            }

            int ip = srcOffset;
            int iend = srcOffset + srcLength;
            int op = 0;
            int oend = uncompressedLength;

            while (ip < iend)
            {
                int token = src[ip++];

                // 1. Literal length
                int litLen = token >> 4;
                if (litLen == 15)
                {
                    int s;
                    do
                    {
                        if (ip >= iend) throw new InvalidDataException("Truncated LZ4 literal length");
                        s = src[ip++];
                        litLen += s;
                    } while (s == 255);
                }

                if (litLen > 0)
                {
                    if (ip + litLen > iend || op + litLen > oend)
                    {
                        throw new InvalidDataException("LZ4 literal out of bounds");
                    }
                    Buffer.BlockCopy(src, ip, dst, op, litLen);
                    ip += litLen;
                    op += litLen;
                }

                // End of LZ4 block (last sequence contains literals only)
                if (ip >= iend) break;

                // 2. Match offset (little-endian uint16, 1..65535)
                if (ip + 2 > iend)
                {
                    throw new InvalidDataException("Truncated LZ4 match offset");
                }
                int offset = src[ip] | (src[ip + 1] << 8);
                ip += 2;
                if (offset <= 0 || offset > op)
                {
                    throw new InvalidDataException("Invalid LZ4 match offset: " + offset + " at op=" + op);
                }

                // 3. Match length (minmatch = 4)
                int matchLen = (token & 0x0F) + 4;
                if ((token & 0x0F) == 15)
                {
                    int s;
                    do
                    {
                        if (ip >= iend) throw new InvalidDataException("Truncated LZ4 match length");
                        s = src[ip++];
                        matchLen += s;
                    } while (s == 255);
                }

                if (op + matchLen > oend)
                {
                    throw new InvalidDataException("LZ4 match out of bounds");
                }

                int matchPos = op - offset;
                if (offset >= matchLen)
                {
                    Buffer.BlockCopy(dst, matchPos, dst, op, matchLen);
                    op += matchLen;
                }
                else
                {
                    // Overlapping match (RLE / repeating pattern): copy byte-by-byte
                    for (int k = 0; k < matchLen; k++)
                    {
                        dst[op++] = dst[matchPos++];
                    }
                }
            }

            if (op != oend)
            {
                throw new InvalidDataException("TVH LZ4 length mismatch: " + op + " != " + oend);
            }

            return dst;
        }

        public static TvhStore Load(string path)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("TVH dictionary not found", path);
            }

            byte[] fileBytes = File.ReadAllBytes(path);
            if (fileBytes.Length < 16)
            {
                throw new InvalidDataException("TVH file truncated (< 16 bytes)");
            }

            if (fileBytes[0] != (byte)'T' || fileBytes[1] != (byte)'V' || fileBytes[2] != (byte)'H' || fileBytes[3] != (byte)'1')
            {
                throw new InvalidDataException("Invalid TVH magic header");
            }

            uint flags = BitConverter.ToUInt32(fileBytes, 4);
            uint expectedCrc = BitConverter.ToUInt32(fileBytes, 8);
            uint uncompLen = BitConverter.ToUInt32(fileBytes, 12);

            byte[] payload;
            if ((flags & 2u) != 0)
            {
                // Pure-C# LZ4 block payload: [4B uint32 uncompressedLength][raw LZ4 block]
                if (fileBytes.Length < 20)
                {
                    throw new InvalidDataException("TVH LZ4 payload truncated (< 20 bytes)");
                }
                uint blockUncompLen = BitConverter.ToUInt32(fileBytes, 16);
                if (blockUncompLen != uncompLen)
                {
                    throw new InvalidDataException("TVH LZ4 header length mismatch: " + blockUncompLen + " != " + uncompLen);
                }
                payload = Lz4BlockDecompress(fileBytes, 20, fileBytes.Length - 20, (int)uncompLen);
            }
            else if (flags == 0u)
            {
                int rawLen = fileBytes.Length - 16;
                if (rawLen != (int)uncompLen)
                {
                    throw new InvalidDataException("TVH raw payload length mismatch: " + rawLen + " != " + uncompLen);
                }
                payload = new byte[rawLen];
                Buffer.BlockCopy(fileBytes, 16, payload, 0, rawLen);
            }
            else
            {
                throw new InvalidDataException("Unsupported TVH flags: 0x" + flags.ToString("X") + " (expected 0=raw or 2=LZ4)");
            }

            uint actualCrc = ComputeCrc32(payload);
            if (actualCrc != expectedCrc)
            {
                throw new InvalidDataException("TVH CRC32 mismatch: expected 0x" + expectedCrc.ToString("X8") + ", got 0x" + actualCrc.ToString("X8"));
            }

            TvhStore store = new TvhStore();
            using (MemoryStream pms = new MemoryStream(payload))
            using (BinaryReader br = new BinaryReader(pms, Encoding.UTF8))
            {
                store.BuildTag = br.ReadString();
                int tCount = br.ReadInt32();
                int totalEntries = 0;
                for (int i = 0; i < tCount; i++)
                {
                    string tKey = NormalizeTableKey(br.ReadString());
                    int eCount = br.ReadInt32();
                    Dictionary<int, EntryData> dict = new Dictionary<int, EntryData>(eCount);
                    for (int j = 0; j < eCount; j++)
                    {
                        int id = br.ReadInt32();
                        byte mask = br.ReadByte();
                        EntryData ed = new EntryData();
                        if ((mask & 1) != 0) ed.Vi100Def = br.ReadString();
                        if ((mask & 2) != 0) ed.Vi100Fem = br.ReadString();
                        if ((mask & 4) != 0) ed.Vi50Def = br.ReadString();
                        if ((mask & 8) != 0) ed.Vi50Fem = br.ReadString();
                        dict[id] = ed;
                        totalEntries++;
                    }
                    store._tables[tKey] = dict;
                }

                int cCount = br.ReadInt32();
                for (int i = 0; i < cCount; i++)
                {
                    string en = br.ReadString();
                    CreditData cd = new CreditData();
                    cd.Vi100 = br.ReadString();
                    cd.Vi50 = br.ReadString();
                    store._credits[en] = cd;
                }

                store.TableCount = tCount;
                store.EntryCount = totalEntries;
                store.CreditCount = cCount;
            }

            return store;
        }

        public bool TryGetText(string rawTableName, int stringId, bool isFemale, TranslationMode mode, out string result)
        {
            result = null;
            if (mode == TranslationMode.English || string.IsNullOrEmpty(rawTableName)) return false;

            string key = NormalizeTableKey(rawTableName);
            Dictionary<int, EntryData> table;
            if (!_tables.TryGetValue(key, out table)) return false;

            EntryData ed;
            if (!table.TryGetValue(stringId, out ed)) return false;

            if (mode == TranslationMode.Vi50)
            {
                if (isFemale && !string.IsNullOrEmpty(ed.Vi50Fem))
                {
                    result = ed.Vi50Fem;
                    return true;
                }
                if (!string.IsNullOrEmpty(ed.Vi50Def))
                {
                    result = ed.Vi50Def;
                    return true;
                }
                // Fallback to Vi100 if Vi50 omitted (identical)
                if (isFemale && !string.IsNullOrEmpty(ed.Vi100Fem))
                {
                    result = ed.Vi100Fem;
                    return true;
                }
                if (!string.IsNullOrEmpty(ed.Vi100Def))
                {
                    result = ed.Vi100Def;
                    return true;
                }
                return false;
            }
            else
            {
                if (isFemale && !string.IsNullOrEmpty(ed.Vi100Fem))
                {
                    result = ed.Vi100Fem;
                    return true;
                }
                if (!string.IsNullOrEmpty(ed.Vi100Def))
                {
                    result = ed.Vi100Def;
                    return true;
                }
                return false;
            }
        }

        public bool TryGetCredit(string englishText, TranslationMode mode, out string result)
        {
            result = null;
            if (mode == TranslationMode.English || string.IsNullOrEmpty(englishText)) return false;
            CreditData cd;
            if (!_credits.TryGetValue(englishText.Trim(), out cd)) return false;
            result = (mode == TranslationMode.Vi50 && !string.IsNullOrEmpty(cd.Vi50)) ? cd.Vi50 : cd.Vi100;
            return !string.IsNullOrEmpty(result);
        }
    }
}
