using TqkLibrary.Http.Api.Proxy.Wrapper;
using TqkLibrary.Http.Api.Proxy.Wrapper.Enums;
using TqkLibrary.Http.Api.Proxy.Wrapper.Interfaces;

namespace TestProject.Unit
{
    [TestClass]
    public class ProxyWrapperManagedTest
    {
        class FakeProxyApi : IProxyApiWrapper
        {
            public DateTime? ExpiredTime { get; set; }
            public int CallCount { get; private set; }
            public bool IsAllowGetNewOnUsing => true;
            public Task<IProxyApiResponseWrapper?> GetNewProxyAsync(CancellationToken cancellationToken)
            {
                CallCount++;
                return Task.FromResult<IProxyApiResponseWrapper?>(new ProxyApiResponseWrapper()
                {
                    IsSuccess = true,
                    Proxy = new ProxyInfo() { Address = "127.0.0.1", Port = 8080 + CallCount, ProxyType = ProxyType.Http },
                    NextTime = DateTime.Now.AddHours(1),
                    ExpiredTime = ExpiredTime,
                });
            }
        }

        static async Task<IProxyWrapper?> GetWithTimeoutAsync(ProxyWrapperManaged managed, int ms = 3000)
        {
            using CancellationTokenSource cts = new(ms);
            return await managed.GetProxyAsync(cts.Token);
        }

        [TestMethod]
        public async Task AllowTimeLeft_FirstProxy_NoExpiredTime_ReturnsProxy()
        {
            ProxyWrapperManaged managed = new() { AllowTimeLeft = TimeSpan.FromMinutes(1), Delay = 10 };
            FakeProxyApi api = new();
            await managed.LoadAsync(api);
            IProxyWrapper? proxy = await GetWithTimeoutAsync(managed);
            Assert.IsNotNull(proxy);
            Assert.AreEqual(1, api.CallCount);
        }

        [TestMethod]
        public async Task AllowTimeLeft_ReuseProxyWithEnoughLifeTime()
        {
            ProxyWrapperManaged managed = new() { AllowTimeLeft = TimeSpan.FromMinutes(1), Delay = 10 };
            FakeProxyApi api = new() { ExpiredTime = DateTime.Now.AddHours(2) };
            await managed.LoadAsync(api);
            Assert.IsNotNull(await GetWithTimeoutAsync(managed));
            Assert.IsNotNull(await GetWithTimeoutAsync(managed));
            Assert.AreEqual(1, api.CallCount);
        }

        [TestMethod]
        public async Task AllowTimeLeft_ProxyLifeTimeTooShort_NotReused()
        {
            ProxyWrapperManaged managed = new() { AllowTimeLeft = TimeSpan.FromMinutes(1), Delay = 10 };
            FakeProxyApi api = new() { ExpiredTime = DateTime.Now.AddSeconds(10) };
            await managed.LoadAsync(api);
            Assert.IsNotNull(await GetWithTimeoutAsync(managed));
            await Assert.ThrowsExceptionAsync<TaskCanceledException>(() => GetWithTimeoutAsync(managed, 300));
        }
    }
}
