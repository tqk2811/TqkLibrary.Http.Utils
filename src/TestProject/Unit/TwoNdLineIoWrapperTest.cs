using System.Net;
using System.Text;
using TqkLibrary.Http.Api.Phone;
using TqkLibrary.Http.Api.Phone.Wrapper.Implements;

namespace TestProject.Unit
{
    [TestClass]
    public class TwoNdLineIoWrapperTest
    {
        static HttpResponseMessage Json(string json) => new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

        [TestMethod]
        public async Task RentPhone_CheckOrderDataNull_KeepsPolling()
        {
            int checkCount = 0;
            FakeHttpMessageHandler handler = new((req, i) =>
            {
                string path = req.RequestUri!.AbsolutePath;
                if (path.EndsWith("/order")) return Task.FromResult(Json("{\"status\":1,\"id\":5}"));
                checkCount++;
                return Task.FromResult(checkCount == 1
                    ? Json("{\"status\":1,\"data\":null}")
                    : Json("{\"status\":1,\"data\":{\"id\":5,\"phone\":\"0912345678\",\"statusOrder\":0}}"));
            });
            using TwoNdLineIoApi api = new("key", handler);
            TwoNdLineIoWrapper wrapper = new(api) { Service = new TwoLineIoService() { ServiceId = 1 } };

            var session = await wrapper.RentPhoneAsync();

            Assert.AreEqual("912345678", session.PhoneNumber);
            Assert.IsTrue(session.IsSuccess);
            Assert.AreEqual(2, checkCount);
        }

        [TestMethod]
        public async Task RentPhone_CheckOrderFailedWithNullData_SessionIsNotSuccess()
        {
            FakeHttpMessageHandler handler = new((req, i) => Task.FromResult(req.RequestUri!.AbsolutePath.EndsWith("/order")
                ? Json("{\"status\":1,\"id\":5}")
                : Json("{\"status\":0,\"message\":\"err\",\"data\":null}")));
            using TwoNdLineIoApi api = new("key", handler);
            TwoNdLineIoWrapper wrapper = new(api) { Service = new TwoLineIoService() { ServiceId = 1 } };

            var session = await wrapper.RentPhoneAsync();

            Assert.IsFalse(session.IsSuccess);
            Assert.AreEqual(string.Empty, session.PhoneNumber);
        }
    }
}
