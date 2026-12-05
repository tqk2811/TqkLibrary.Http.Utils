using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TqkLibrary.Http.Api.Proxy.Services;
using TqkLibrary.Http.Api.Proxy.Wrapper;
using TqkLibrary.Http.Api.Proxy.Wrapper.Interfaces;
using TqkLibrary.Http.Api.Proxy.Wrapper.Enums;

namespace TqkLibrary.Http.Api.Proxy.Wrapper.Implements
{
    /// <summary>
    /// 
    /// </summary>
    public class AzProxyApiWrapper : IProxyApiWrapper
    {
        readonly AzProxyApi azProxyApi;
        /// <summary>
        /// 
        /// </summary>
        /// <param name="azProxyApi"></param>
        /// <exception cref="ArgumentNullException"></exception>
        public AzProxyApiWrapper(AzProxyApi azProxyApi)
        {
            this.azProxyApi = azProxyApi ?? throw new ArgumentNullException(nameof(azProxyApi));
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="apiKey"></param>
        public AzProxyApiWrapper(string apiKey)
        {
            this.azProxyApi = new AzProxyApi(apiKey);
        }
        /// <summary>
        /// 
        /// </summary>
        public AzProxyApi.AzProxyLocation? Location { get; set; }
        /// <summary>
        /// 
        /// </summary>

        public AzProxyApi.AzProxyProvider? Provider { get; set; }


        /// <summary>
        /// 
        /// </summary>
        public bool IsAllowGetNewOnUsing => true;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        public async Task<IProxyApiResponseWrapper?> GetNewProxyAsync(CancellationToken cancellationToken)
        {
            var proxy = await azProxyApi.GetNewProxy(Location, Provider, cancellationToken).ConfigureAwait(false)!;
            // The second call only reads the wait time from the error message; if it also succeeds
            // the IP from the first call has already been replaced, so use the newer one.
            var proxy2 = await azProxyApi.GetNewProxy(Location, Provider, cancellationToken).ConfigureAwait(false)!;
            if (proxy2?.IsSuccess == true) proxy = proxy2;
            DateTime nextTime = DateTime.Now.Add(proxy2?.NextTime ?? TimeSpan.FromSeconds(10));
            ProxyApiResponseWrapper proxyApiResponseWrapper = new ProxyApiResponseWrapper()
            {
                IsSuccess = proxy?.IsSuccess == true,
                NextTime = nextTime,
                ExpiredTime = nextTime.AddMinutes(20),
                Message = proxy?.Message,
            };
            if (proxy?.IsSuccess == true && !string.IsNullOrWhiteSpace(proxy!.Data?.Proxy))
            {
                ProxyInfo? proxyInfo = ProxyInfo.ParseHttpProxy(proxy!.Data?.Proxy);
                proxyApiResponseWrapper.Proxy = proxyInfo;
                proxyApiResponseWrapper.IsSuccess = proxyInfo != null;
            }
            return proxyApiResponseWrapper;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            return $"AzProxy ({azProxyApi.ApiKey})";
        }
    }
}
