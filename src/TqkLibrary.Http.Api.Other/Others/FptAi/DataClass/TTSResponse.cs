using TqkLibrary.Http.Api;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
namespace TqkLibrary.Http.Api.Other.Others.FptAi.DataClass
{
#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
    public class TTSResponse
    {
        public int error { get; set; }
        public string async { get; set; }
        public string request_id { get; set; }
        public string message { get; set; }

        public Task<byte[]> Download(int timeout = 30000, int step = 2000, CancellationToken cancellationToken = default)
            => Download(BaseApiKeyApi.SharedHttpClientHandler, timeout, step, cancellationToken);

        internal async Task<byte[]> Download(HttpMessageHandler httpMessageHandler, int timeout, int step, CancellationToken cancellationToken)
        {
            using HttpClient httpClient = new HttpClient(httpMessageHandler, false);
            using CancellationTokenSource timeoutSource = new CancellationTokenSource(timeout);

            while (true)
            {
                await Task.Delay(step, cancellationToken).ConfigureAwait(false);
                //a HttpRequestMessage can only be sent once, create a new one for each poll
                using HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, this.async);
                using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);

                if (httpResponseMessage.IsSuccessStatusCode)
                    return await httpResponseMessage.Content.ReadAsByteArrayAsync().ConfigureAwait(false);

                if (timeoutSource.IsCancellationRequested)
                    return await httpResponseMessage.EnsureSuccessStatusCode().Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            }
        }
    }
#pragma warning restore CS1591 // Missing XML comment for publicly visible type or member
}
