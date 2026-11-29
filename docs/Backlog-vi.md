# Backlog TqkLibrary.Http.Utils

### [Cao] `HttpChunkedHelper.ReadAsStreamAsync(isChunked: true)` trả về stream rỗng/sai dữ liệu

- Vấn đề: `StreamWriter` ghi vào `MemoryStream` không bao giờ được `Flush`, và `Position` không đặt lại về 0, nên stream trả về thường rỗng. Kích thước chunk tính bằng byte nhưng được đọc bằng `StreamReader` theo ký tự (sai với UTF-8 nhiều byte và dữ liệu nhị phân); `chunkSize` lớn hơn `buffers` làm `ReadBlock` ném; giá trị trả về của `ReadBlock` bị bỏ qua. Toàn bộ đọc là IO đồng bộ chạy trong `ContinueWith` (`streamTask.Result`).
- Vị trí: `src/TqkLibrary.Http.Api.Other/Others/HttpChunkedHelper.cs:18`, `src/TqkLibrary.Http.Api.Other/Others/HttpChunkedHelper.cs:23`, `src/TqkLibrary.Http.Api.Other/Others/HttpChunkedHelper.cs:32`
- Vì sao: dữ liệu sai âm thầm. `HttpClient` đã tự giải chunked ở tầng transport nên hàm này có lẽ nên bỏ; nếu giữ thì viết lại async theo byte.
- Ngày ghi: 2026-11-30

### [Vừa] API key gửi qua HTTP không mã hoá

- Vấn đề: nhiều client dùng endpoint `http://` trong khi gửi API key/token: `MultibotInApi`, `AllAccApi`, `AhaSimComApi`, `CodeTextNowApi`, `KfarmTextNowApi`, `OtpSimApi`, `SimThueApi`, `AzProxyApi`, `TinsoftProxyApi`.
- Vị trí: `src/TqkLibrary.Http.Api.Captcha/Services/MultibotInApi.cs:14`, `src/TqkLibrary.Http.Api.Other/Others/AllAccApi.cs:16`, `src/TqkLibrary.Http.Api.Phone/AhaSimComApi.cs:17`, `src/TqkLibrary.Http.Api.Phone/CodeTextNowApi.cs:17`, `src/TqkLibrary.Http.Api.Phone/KfarmTextNowApi.cs:18`, `src/TqkLibrary.Http.Api.Phone/OtpSimApi.cs:18`, `src/TqkLibrary.Http.Api.Phone/SimThueApi.cs:17`, `src/TqkLibrary.Http.Api.Proxy/Services/AzProxyApi.cs:19`, `src/TqkLibrary.Http.Api.Proxy/Services/TinsoftProxyApi.cs:17`
- Vì sao: key lộ trên mạng/qua proxy trung gian. Cần kiểm từng nhà cung cấp có hỗ trợ https không rồi chuyển.
- Ngày ghi: 2026-11-30

### [Vừa] `ImapSession.InitAsync` bỏ qua `proxyInfo` và cho phép IMAP không mã hoá

- Vấn đề: tham số `proxyInfo` không được dùng nên kết nối IMAP đi thẳng bằng IP thật dù người gọi truyền proxy. `SecureSocketOptions.Auto` rơi về plaintext khi server không có STARTTLS, rồi `AuthenticateAsync` gửi mật khẩu rõ.
- Vị trí: `src/TqkLibrary.Http.Api.Mail/Wrapper/Implements/ImapWrapper.cs:163`, `src/TqkLibrary.Http.Api.Mail/Wrapper/Implements/ImapWrapper.cs:165`
- Vì sao: gán `imapClient.ProxyClient` theo `proxyInfo` (hoặc ném `NotSupportedException`), và dùng `SslOnConnect`/`StartTls` thay cho `Auto`.
- Ngày ghi: 2026-11-30

### [Vừa] `MissingMemberHandling.Error` chỉ bật ở bản Debug

- Vấn đề: `InitJsonSettings` bật `MissingMemberHandling.Error` dưới `#if DEBUG`, nên bản Debug ném khi nhà cung cấp thêm field mới vào JSON còn bản Release thì không.
- Vị trí: `src/TqkLibrary.Http.Api/BaseApiKeyApi.cs:121`
- Vì sao: hai cấu hình chạy khác nhau, project dùng thư viện ở Debug (hoặc package build Debug) gãy ngẫu nhiên khi API đổi. Nên chuyển sang test riêng hoặc tuỳ chọn tường minh.
- Ngày ghi: 2026-11-30

### [Thấp] `BaseApiKeyApi(string apiKey, HttpClient)` không validate `apiKey`

- Vấn đề: constructor nhận `HttpMessageHandler` ném khi `apiKey` rỗng, còn bản nhận `HttpClient` thì nhận luôn null/rỗng.
- Vị trí: `src/TqkLibrary.Http.Api/BaseApiKeyApi.cs:100`
- Vì sao: hành vi không nhất quán, lỗi chỉ lộ khi gọi API.
- Ngày ghi: 2026-11-30

### [Thấp] Thiếu test cho phần lớn client API

- Vấn đề: `src/TestProject` chỉ có test cho CloudStorage, GoogleDocs, Hotmail Graph và `ZingproxyComApi`; Captcha, Phone, Proxy (khác Zingproxy), Mail tạm, `HttpChunkedHelper` không có test parse response.
- Vị trí: `src/TestProject/`
- Vì sao: các client phụ thuộc định dạng JSON bên thứ ba, test parse bằng mẫu response cố định giúp phát hiện hồi quy khi refactor.
- Ngày ghi: 2026-11-30
