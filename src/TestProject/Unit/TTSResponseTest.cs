using System.Net;
using TqkLibrary.Http.Api.Other.Others.FptAi.DataClass;

namespace TestProject.Unit
{
    [TestClass]
    public class TTSResponseTest
    {
        [TestMethod]
        public async Task Download_PollsUntilReady_UsesNewRequestEachTime()
        {
            FakeHttpMessageHandler handler = new((req, i) => Task.FromResult(i < 3
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[] { 1, 2, 3 }) }));
            TTSResponse response = new() { async = "http://localhost/fake.mp3" };

            byte[] data = await response.Download(handler, 30000, 1, CancellationToken.None);

            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, data);
            Assert.AreEqual(3, handler.Requests.Count);
            Assert.AreEqual(3, handler.Requests.Distinct().Count());
        }
    }
}
