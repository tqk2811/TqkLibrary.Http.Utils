using System.Net;
using System.Text;
using Newtonsoft.Json;
using TqkLibrary.Http.Api.Proxy.Services;
using TqkLibrary.Http.Api.Proxy.Wrapper;
using TqkLibrary.Http.Api.Proxy.Wrapper.Enums;
using TqkLibrary.Http.Api.Proxy.Wrapper.Implements;

namespace TestProject.Unit
{
    [TestClass]
    public class ProxyBugFixTest
    {
        static HttpResponseMessage Json(string json) => new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

        [TestMethod]
        public void ProxyInfo_EqualIgnoringCase_HasSameHashCode()
        {
            ProxyInfo a = new() { Address = "Proxy.Example.COM", Port = 80, ProxyType = ProxyType.Http };
            ProxyInfo b = new() { Address = "proxy.example.com", Port = 80, ProxyType = ProxyType.Http };
            Assert.AreEqual(a, b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
        }

        [TestMethod]
        [DataRow("{\"status\":\"\"}")]
        [DataRow("{\"status\":\"s\"}")]
        [DataRow("{\"mess\":\"wait 10\"}")]
        public void AzProxyResponse_NonSuccessStatus_IsNotSuccess(string json)
        {
            var res = JsonConvert.DeserializeObject<AzProxyApi.AzProxyResponse>(json)!;
            Assert.IsFalse(res.IsSuccess);
            Assert.IsNull(res.NextTime);
        }

        [TestMethod]
        public async Task TinProxyWrapper_ErrorWithNullData_ReturnsFailedResult()
        {
            FakeHttpMessageHandler handler = new((req, i) => Task.FromResult(Json("{\"code\":0,\"message\":\"err\",\"data\":null}")));
            using TinProxyApi api = new("key", handler);
            TinProxyApiWrapper wrapper = new(api);

            var res = await wrapper.GetNewProxyAsync(CancellationToken.None);

            Assert.IsNotNull(res);
            Assert.IsFalse(res.IsSuccess);
        }
    }
}
