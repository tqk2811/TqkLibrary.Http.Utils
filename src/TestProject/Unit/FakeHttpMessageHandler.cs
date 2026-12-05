namespace TestProject.Unit
{
    internal class FakeHttpMessageHandler : HttpMessageHandler
    {
        readonly Func<HttpRequestMessage, int, Task<HttpResponseMessage>> _responder;
        public FakeHttpMessageHandler(Func<HttpRequestMessage, int, Task<HttpResponseMessage>> responder)
        {
            _responder = responder;
        }
        public List<HttpRequestMessage> Requests { get; } = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return _responder(request, Requests.Count);
        }
    }
}
