using System.Text;
using TqkLibrary.Http.Api.Other.Others;

namespace TestProject.Unit
{
    [TestClass]
    public class HttpChunkedHelperTest
    {
        static byte[] BuildChunked(byte[] payload, int chunkSize, string? trailers = null)
        {
            using MemoryStream ms = new();
            for (int i = 0; i < payload.Length; i += chunkSize)
            {
                int n = Math.Min(chunkSize, payload.Length - i);
                byte[] head = Encoding.ASCII.GetBytes(n.ToString("x") + "\r\n");
                ms.Write(head, 0, head.Length);
                ms.Write(payload, i, n);
                ms.Write(new byte[] { 13, 10 }, 0, 2);
            }
            byte[] end = Encoding.ASCII.GetBytes("0\r\n" + (trailers ?? string.Empty) + "\r\n");
            ms.Write(end, 0, end.Length);
            return ms.ToArray();
        }

        static async Task<byte[]> DecodeAsync(byte[] raw, int buffers)
        {
            using ByteArrayContent content = new(raw);
            using Stream stream = await content.ReadAsStreamAsync(true, buffers);
            using MemoryStream ms = new();
            await stream.CopyToAsync(ms);
            return ms.ToArray();
        }

        [TestMethod]
        public async Task Chunked_Utf8AndBinary_DecodesExactBytes()
        {
            byte[] payload = Encoding.UTF8.GetBytes("Xin chào thế giới ").Concat(Enumerable.Range(0, 256).Select(x => (byte)x)).ToArray();
            byte[] result = await DecodeAsync(BuildChunked(payload, 7, "X-Trailer: a\r\n"), 1024);
            CollectionAssert.AreEqual(payload, result);
        }

        [TestMethod]
        public async Task Chunked_ChunkLargerThanBuffer_DecodesExactBytes()
        {
            byte[] payload = Enumerable.Range(0, 5000).Select(x => (byte)(x * 31)).ToArray();
            byte[] result = await DecodeAsync(BuildChunked(payload, 3000), 16);
            CollectionAssert.AreEqual(payload, result);
        }

        [TestMethod]
        public async Task Chunked_Empty_ReturnsEmpty()
        {
            byte[] result = await DecodeAsync(BuildChunked(Array.Empty<byte>(), 1), 16);
            Assert.AreEqual(0, result.Length);
        }
    }
}
