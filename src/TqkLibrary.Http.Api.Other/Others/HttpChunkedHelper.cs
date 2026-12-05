using System;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace TqkLibrary.Http.Api.Other.Others
{
    public static class HttpChunkedHelper
    {
        /// <summary>
        /// Read the content. When <paramref name="isChunked"/> is true, the raw body is decoded as HTTP/1.1 chunked transfer encoding
        /// (byte based: hex size line, exactly N bytes, CRLF, terminated by a zero-size chunk and optional trailers).
        /// </summary>
        public static Task<Stream> ReadAsStreamAsync(this HttpContent content, bool isChunked, int buffers = 1024 * 1024)
        {
            if (!isChunked)
            {
                return content.ReadAsStreamAsync();
            }
            if (buffers <= 0) throw new ArgumentOutOfRangeException(nameof(buffers));
            return DecodeChunkedAsync(content, buffers);
        }

        static async Task<Stream> DecodeChunkedAsync(HttpContent content, int buffers)
        {
            // No using() so that we don't dispose the content stream.
            Stream stream = await content.ReadAsStreamAsync().ConfigureAwait(false);
            ChunkReader reader = new ChunkReader(stream, buffers);
            MemoryStream outputStream = new MemoryStream();
            while (true)
            {
                string? sizeLine = await reader.ReadLineAsync().ConfigureAwait(false);
                if (sizeLine is null)
                    throw new InvalidDataException("Unexpected end of chunked stream");
                int extIndex = sizeLine.IndexOf(';');
                string sizeStr = (extIndex >= 0 ? sizeLine.Substring(0, extIndex) : sizeLine).Trim();
                if (!long.TryParse(sizeStr, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out long chunkSize) || chunkSize < 0)
                    throw new InvalidDataException($"Invalid chunk size line: '{sizeLine}'");

                if (chunkSize == 0)
                {
                    // trailers until empty line (or end of stream)
                    while (true)
                    {
                        string? trailer = await reader.ReadLineAsync().ConfigureAwait(false);
                        if (string.IsNullOrEmpty(trailer)) break;
                    }
                    break;
                }

                await reader.CopyExactAsync(outputStream, chunkSize).ConfigureAwait(false);
                string? crlf = await reader.ReadLineAsync().ConfigureAwait(false);
                if (crlf is null || crlf.Length != 0)
                    throw new InvalidDataException("Missing CRLF after chunk data");
            }
            outputStream.Position = 0;
            return outputStream;
        }

        sealed class ChunkReader
        {
            readonly Stream _stream;
            readonly byte[] _buffer;
            int _offset = 0;
            int _count = 0;
            public ChunkReader(Stream stream, int bufferSize)
            {
                _stream = stream;
                _buffer = new byte[Math.Max(bufferSize, 16)];
            }

            async Task<bool> FillAsync()
            {
                if (_count > 0) return true;
                _offset = 0;
                _count = await _stream.ReadAsync(_buffer, 0, _buffer.Length).ConfigureAwait(false);
                return _count > 0;
            }

            /// <returns>line without CRLF (ASCII), or null at end of stream</returns>
            public async Task<string?> ReadLineAsync()
            {
                StringBuilder sb = new StringBuilder();
                bool any = false;
                while (await FillAsync().ConfigureAwait(false))
                {
                    any = true;
                    byte b = _buffer[_offset++];
                    _count--;
                    if (b == 10)//LF
                    {
                        if (sb.Length > 0 && sb[sb.Length - 1] == (char)13) sb.Length--;//CR
                        return sb.ToString();
                    }
                    sb.Append((char)b);
                }
                return any ? sb.ToString() : null;
            }

            public async Task CopyExactAsync(Stream destination, long length)
            {
                while (length > 0)
                {
                    if (!await FillAsync().ConfigureAwait(false))
                        throw new InvalidDataException("Unexpected end of chunked stream");
                    int n = (int)Math.Min(length, _count);
                    destination.Write(_buffer, _offset, n);
                    _offset += n;
                    _count -= n;
                    length -= n;
                }
            }
        }
    }
}
