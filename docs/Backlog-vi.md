# Backlog TqkLibrary.Http.Utils

### [Cao] `HttpChunkedHelper.ReadAsStreamAsync(isChunked: true)` trả về stream rỗng/sai dữ liệu

- Vấn đề: `StreamWriter` ghi vào `MemoryStream` không bao giờ được `Flush`, và `Position` không đặt lại về 0, nên stream trả về thường rỗng. Kích thước chunk tính bằng byte nhưng được đọc bằng `StreamReader` theo ký tự (sai với UTF-8 nhiều byte và dữ liệu nhị phân); `chunkSize` lớn hơn `buffers` làm `ReadBlock` ném; giá trị trả về của `ReadBlock` bị bỏ qua. Toàn bộ đọc là IO đồng bộ chạy trong `ContinueWith` (`streamTask.Result`).
- Vị trí: `src/TqkLibrary.Http.Api.Other/Others/HttpChunkedHelper.cs:18`, `src/TqkLibrary.Http.Api.Other/Others/HttpChunkedHelper.cs:23`, `src/TqkLibrary.Http.Api.Other/Others/HttpChunkedHelper.cs:32`
- Vì sao: dữ liệu sai âm thầm. `HttpClient` đã tự giải chunked ở tầng transport nên hàm này có lẽ nên bỏ; nếu giữ thì viết lại async theo byte.
- Ngày ghi: 2026-11-30

### [Cao] `ProxyWrapperManaged.GetProxyAsync` lặp vô hạn khi đặt `AllowTimeLeft` khác 0

- Vấn đề: điều kiện chọn api để lấy proxy mới có `currTime + AllowTimeLeft < x.Value.ExpiredTime`; `ExpiredTime` là `null` cho tới khi lấy được proxy đầu tiên (và vẫn `null` nếu nhà cung cấp không trả hạn), so sánh với `null` luôn `false`, nên không api nào được chọn; nhánh re-use cũng không có `CurrentProxy` ⇒ vòng `while(true)` chờ `Delay` mãi tới khi huỷ.
- Vị trí: `src/TqkLibrary.Http.Api.Proxy/Wrapper/ProxyWrapperManaged.cs:112`
- Vì sao: treo trong cấu hình bình thường; điều kiện thời gian còn lại đúng ra áp cho proxy hiện tại (nhánh re-use), còn lấy proxy mới thì không cần, hoặc coi `ExpiredTime == null` là đạt.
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

### [Vừa] `ProxyWrapperManaged` re-use proxy đã hết hạn và đếm tham chiếu sai

- Vấn đề: nhánh re-use chỉ kiểm `UsedCount` và `CurrentProxy`, bỏ qua `ExpiredTime`/`AllowTimeLeft`, nên trả proxy đã hết hạn. `ProxyApiItemData.Reset` đặt `UsingCount = 0` trong khi các `ProxyWrapper` cũ vẫn sống, khi chúng Dispose thì `UsingCount` âm; `ProxyWrapper.Dispose` gọi hai lần cũng trừ hai lần. `ProxyWrapper.ProxyInfo` đọc `CurrentProxy` trực tiếp nên đổi proxy dưới chân người đang dùng khi `IsAllowGetNewOnUsing`.
- Vị trí: `src/TqkLibrary.Http.Api.Proxy/Wrapper/ProxyWrapperManaged.cs:135`, `src/TqkLibrary.Http.Api.Proxy/Wrapper/ProxyApiItemData.cs:24`, `src/TqkLibrary.Http.Api.Proxy/Wrapper/ProxyWrapper.cs:21`, `src/TqkLibrary.Http.Api.Proxy/Wrapper/ProxyWrapper.cs:32`
- Vì sao: `UsingCount` âm làm điều kiện `UsingCount == 0` sai, proxy bị đổi khi vẫn có người dùng. Sửa: wrapper chụp proxy lúc tạo, cờ disposed chống trừ hai lần, đếm theo thế hệ proxy thay vì reset về 0, nhánh re-use kiểm hạn.
- Ngày ghi: 2026-11-30

### [Vừa] `ImapSession.GetMailsAsync` lấy 20 thư CŨ NHẤT, bỏ sót thư mới

- Vấn đề: `SearchAsync` trả UID tăng dần, `uids.Take(MaxMailTake)` lấy những thư đầu tiên (cũ nhất); hộp thư quá 20 thư thì thư mã OTP mới về không bao giờ được đọc.
- Vị trí: `src/TqkLibrary.Http.Api.Mail/Wrapper/Implements/ImapWrapper.cs:154`
- Vì sao: wrapper dùng để chờ mã xác minh sẽ báo không có thư. Dùng `uids.Reverse().Take(...)` hoặc `TakeLast`.
- Ngày ghi: 2026-11-30

### [Vừa] `IMapMail.FromAddress` trả tên hiển thị và ném khi `From` rỗng

- Vấn đề: `mimeMessage.From?.First()?.Name` lấy `Name` (tên hiển thị, thường rỗng) thay vì địa chỉ email, và `First()` ném `InvalidOperationException` khi danh sách `From` rỗng (`From` không bao giờ null). `ReceivedTime` lấy `Date.DateTime` bỏ mất offset múi giờ.
- Vị trí: `src/TqkLibrary.Http.Api.Mail/Wrapper/Implements/ImapWrapper.cs:180`, `src/TqkLibrary.Http.Api.Mail/Wrapper/Implements/ImapWrapper.cs:184`
- Vì sao: lọc thư theo người gửi sai/crash. Dùng `From.Mailboxes.FirstOrDefault()?.Address` và `Date.UtcDateTime` (hoặc `LocalDateTime`).
- Ngày ghi: 2026-11-30

### [Vừa] `HttpclientAuthenticationProvider` không giữ refresh token mới do Microsoft xoay vòng

- Vấn đề: `AuthenticationResponse` không có trường `refresh_token`, `_RefreshTokenAsync` luôn gửi refresh token ban đầu; token mới Microsoft trả về bị bỏ, nên khi token gốc hết hạn/bị thu hồi thì không lấy được access token nữa. Ngoài ra không `ConfigureAwait(false)` và finalizer gọi `HttpClient.Dispose` (đối tượng managed) trên finalizer thread.
- Vị trí: `src/TqkLibrary.Http.Api.Mail.OutlookGraphApi/HttpclientAuthenticationProvider.cs:85`, `src/TqkLibrary.Http.Api.Mail.OutlookGraphApi/Classes/AuthenticationResponse.cs:6`
- Vì sao: tài khoản Graph dùng lâu sẽ chết. Thêm `RefreshToken` vào response, cập nhật và báo ra (event/callback) để người gọi lưu; bỏ finalizer.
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

### [Thấp] `ViOtpComApi` format ngày theo culture hiện tại

- Vấn đề: `fromDate?.ToString("yyyy-MM-dd")` không truyền `CultureInfo.InvariantCulture`; culture có lịch khác (vd `th-TH` Phật lịch) cho năm sai.
- Vị trí: `src/TqkLibrary.Http.Api.Phone/ViOtpComApi.cs:147`
- Vì sao: thêm `CultureInfo.InvariantCulture`.
- Ngày ghi: 2026-11-30
