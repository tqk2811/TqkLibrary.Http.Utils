using System.Net;
using System.Text;
using Newtonsoft.Json.Linq;
using TqkLibrary.Http.Api.Proxy.Services;

namespace TestProject.Unit
{
    [TestClass]
    public class ProxyNo1ComUserApiTest
    {
        static async Task<(T result, JObject body)> CallAsync<T>(Func<ProxyNo1ComUserApi, Task<T>> func)
        {
            string? body = null;
            FakeHttpMessageHandler handler = new(async (req, i) =>
            {
                body = await req.Content!.ReadAsStringAsync();
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"status\":0}", Encoding.UTF8, "application/json") };
            });
            using ProxyNo1ComUserApi api = new("tok", handler);
            T result = await func(api);
            return (result, JObject.Parse(body!));
        }

        [TestMethod]
        public async Task BuyKey_SendsJsonBody()
        {
            var (_, body) = await CallAsync(api => api.BuyKey(new ProxyNo1ComLocation() { Location = "vn" }, 2, allowIp: IPAddress.Parse("1.2.3.4"), protocols: new[] { "HTTP-1" }));
            Assert.AreEqual("tok", body["token"]!.ToString());
            Assert.AreEqual("HTTP-1", body["protocol"]!.ToString());
            Assert.AreEqual("vn", body["location"]!.ToString());
            Assert.AreEqual("2", body["plan"]!.ToString());
            Assert.AreEqual("1.2.3.4", body["allowip"]!.ToString());
        }

        [TestMethod]
        public async Task EditKey_WithAuthen_SendsAuthen()
        {
            var (_, body) = await CallAsync(api => api.EditKey(new ProxyNo1ComKeyInfo() { Key = "k1" }, null, "u", "p"));
            Assert.AreEqual("tok", body["token"]!.ToString());
            Assert.AreEqual("k1", body["key"]!.ToString());
            Assert.AreEqual("u:p", body["authen"]!.ToString());
            Assert.IsNull(body["allowip"]);
        }

        [TestMethod]
        public async Task EditKey_OnlyAllowIp_NoAuthen()
        {
            var (_, body) = await CallAsync(api => api.EditKey(new ProxyNo1ComKeyInfo() { Key = "k1" }, IPAddress.Parse("1.2.3.4")));
            Assert.AreEqual("1.2.3.4", body["allowip"]!.ToString());
            Assert.IsNull(body["authen"]);
        }
    }
}
