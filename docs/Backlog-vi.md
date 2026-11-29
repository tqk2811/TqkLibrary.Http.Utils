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

### [Cao] `TTSResponse.Download` gửi lại cùng một `HttpRequestMessage` trong vòng lặp

- Vấn đề: `httpRequestMessage` tạo một lần ngoài `while`, mỗi vòng gọi `SendAsync` lại với chính nó; lần poll thứ hai (khi file TTS chưa sẵn sàng) ném `InvalidOperationException` "request message was already sent".
- Vị trí: `src/TqkLibrary.Http.Api.Other/Others/FptAi/DataClass/TTSResponse.cs:24`
- Vì sao: crash trong luồng thường (FPT trả 404 vài giây đầu). Sửa: tạo `HttpRequestMessage` mới trong mỗi vòng; nhân tiện link `timeout` CTS với `cancellationToken`.
- Ngày ghi: 2026-11-30

### [Cao] `TwoCaptchaResponse.CheckState` dùng `Contains` ngược chiều

- Vấn đề: `"CAPCHA_NOT_READY".Contains(Request)` kiểm Request có là chuỗi con của hằng: `Request` rỗng/"CAPCHA"/"NOT" bị coi là NotReady (poll mãi), `Request == null` ném `ArgumentNullException`.
- Vị trí: `src/TqkLibrary.Http.Api.Captcha/Services/TwoCaptchaApi.cs:240`
- Vì sao: `WaitResponseJsonCompleted` (`TwoCaptchaApi.cs:61`) là `while(true)` không giới hạn, `GetResponseJson(id)` lại không nhận `cancellationToken`; gặp lỗi kiểu trên là treo. Sửa: `string.Equals(Request, "CAPCHA_NOT_READY", Ordinal)` và truyền token.
- Ngày ghi: 2026-11-30

### [Cao] `TwoNdLineIoWrapper.RentPhoneAsync` bỏ đơn đã mua khi hết giờ chờ số

- Vấn đề: sau `PurchaseOTP`, nếu quá `WaitPhoneTimeout` thì ném `TimeoutException` mà không huỷ đơn; `cancellationToken` huỷ giữa chừng cũng vậy. Thêm nữa `check.Data.StatusOrder` truy cập trước khi kiểm `check.Data` null (NRE, đơn cũng mất).
- Vị trí: `src/TqkLibrary.Http.Api.Phone/Wrapper/Implements/TwoNdLineIoWrapper.cs:73`, `src/TqkLibrary.Http.Api.Phone/Wrapper/Implements/TwoNdLineIoWrapper.cs:82`
- Vì sao: mất tiền/đơn treo, caller không có session để gọi `CancelWaitSmsAsync`. Sửa: bọc try/catch huỷ đơn khi timeout/cancel/lỗi, kiểm `check.Data?.`.
- Ngày ghi: 2026-11-30

### [Cao] `ProxyNo1ComUserApi.BuyKey`/`EditKey` luôn ném `RuntimeBinderException`

- Vấn đề: `dynamic data = new { }; data.token = ...` gán property vào kiểu ẩn danh rỗng (chỉ đọc, không có member) nên ném ngay ở dòng gán đầu tiên; hai hàm không bao giờ gửi được request. Thêm nữa `EditKey` đảo điều kiện: chỉ gán `authen` khi `userName` VÀ `passWord` đều rỗng.
- Vị trí: `src/TqkLibrary.Http.Api.Proxy/Services/ProxyNo1ComApi.cs:94`, `src/TqkLibrary.Http.Api.Proxy/Services/ProxyNo1ComApi.cs:133`, `src/TqkLibrary.Http.Api.Proxy/Services/ProxyNo1ComApi.cs:137`
- Vì sao: API mua/sửa key hỏng hoàn toàn. Sửa: dùng `Dictionary<string, object>`/`JObject`, đổi điều kiện thành `!IsNullOrWhiteSpace(userName) && !IsNullOrWhiteSpace(passWord)`.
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

### [Vừa] Wrapper SMS (ViOtp, AhaSim) luôn trả 1 SMS rỗng và `IsTimeout` luôn false

- Vấn đề: `GetSmsAsync` luôn `Add` một item kể cả khi `Data` null (chưa có SMS), nên `Count == 1` với `Code == null`; `IsTimeout` cứng `false` nên caller không biết phiên đã hết hạn và poll mãi. `ViOtpComWrapperSession.GetSmsAsync` còn bỏ qua `cancellationToken`, `CancelWaitSmsAsync` không làm gì (không trả số).
- Vị trí: `src/TqkLibrary.Http.Api.Phone/Wrapper/Implements/ViOtpComWrapper.cs:104`, `src/TqkLibrary.Http.Api.Phone/Wrapper/Implements/ViOtpComWrapper.cs:99`, `src/TqkLibrary.Http.Api.Phone/Wrapper/Implements/AhaSimComWrapper.cs:103`
- Vì sao: hợp đồng `IPhoneWrapperSmsResult` khác các wrapper khác (FiveSim trả list rỗng). Sửa: chỉ add khi có OTP, map trạng thái hết hạn sang `IsTimeout`, truyền token, gọi API huỷ nếu có.
- Ngày ghi: 2026-11-30

### [Vừa] Wrapper Phone có finalizer `Dispose` API được inject từ ngoài

- Vấn đề: `ViOtpComWrapper`, `FiveSimNetWrapper`, `AhaSimComWrapper`, `TwoNdLineIoWrapper` có `~Finalizer` gọi `api.Dispose()` cả khi API do caller truyền vào (constructor nhận instance), nên wrapper bị GC là API dùng chung bị dispose; finalizer chạm object managed khác cũng sai pattern.
- Vị trí: `src/TqkLibrary.Http.Api.Phone/Wrapper/Implements/ViOtpComWrapper.cs:55`, `src/TqkLibrary.Http.Api.Phone/Wrapper/Implements/FiveSimNetWrapper.cs:51`
- Vì sao: `ObjectDisposedException` ngẫu nhiên. Sửa: bỏ finalizer, cờ `ownsApi` chỉ dispose khi wrapper tự tạo.
- Ngày ghi: 2026-11-30

### [Vừa] `FiveSimNetWrapperSession.GetSmsAsync` NRE khi `Sms` null

- Vấn đề: `res.Sms.Select(...)` không kiểm null; 5sim có thể trả `sms: null` khi chưa có tin.
- Vị trí: `src/TqkLibrary.Http.Api.Phone/Wrapper/Implements/FiveSimNetWrapper.cs:94`
- Vì sao: poll SMS ném NRE. Sửa: `res.Sms ?? Enumerable.Empty<>()`.
- Ngày ghi: 2026-11-30

### [Vừa] `GoogleDriveApiNonLogin.DownloadFileAsync` không dispose `HttpResponseMessage` khi lặp

- Vấn đề: response `ResponseHeadersRead` ở các vòng trang HTML (xác nhận virus scan) không được dispose trước khi gửi lại, giữ kết nối trong pool.
- Vị trí: `src/TqkLibrary.Http.Api.CloudStorage.GoogleDrive/GoogleDriveApiNonLogin.cs:172`
- Vì sao: rò kết nối, có thể cạn connection tới drive.google.com. Sửa: dispose response trước `continue`.
- Ngày ghi: 2026-11-30

### [Vừa] `ZingproxyComApiWrapper` nhánh chỉ có SOCKS5 đọc `PortHttp.Value`

- Vấn đề: nhánh dự phòng cuối (`PortSocks5` có giá trị, `PortHttp` null) lại dùng `PortHttp.Value` và `ProxyType.Http` (copy-paste), nên ném `InvalidOperationException` (Nullable không có giá trị) đúng trong trường hợp nhánh này tồn tại để xử lý.
- Vị trí: `src/TqkLibrary.Http.Api.Proxy/Wrapper/Implements/ZingproxyComApiWrapper.cs:105`
- Vì sao: proxy chỉ có SOCKS5 khi `ProxyType = Http` làm `GetProxyAsync` ném. Sửa: `PortSocks5.Value` và `ProxyType.Socks5`.
- Ngày ghi: 2026-11-30

### [Vừa] `AzProxyResponse.IsSuccess`/`NextTime` dùng `Contains` ngược chiều

- Vấn đề: `"success".Contains(Status)` kiểm Status là chuỗi con của hằng: `Status == ""`/`"s"` bị coi là thành công, `Status == null` ném `ArgumentNullException` (JSON lỗi thiếu `status`). Cùng lỗi với `"error".Contains(Status)`.
- Vị trí: `src/TqkLibrary.Http.Api.Proxy/Services/AzProxyApi.cs:100`, `src/TqkLibrary.Http.Api.Proxy/Services/AzProxyApi.cs:110`
- Vì sao: cùng mẫu lỗi `TwoCaptchaResponse.CheckState`. Sửa: `string.Equals(Status, "success", StringComparison.OrdinalIgnoreCase)`.
- Ngày ghi: 2026-11-30

### [Vừa] `AzProxyApiWrapper.GetNewProxyAsync` gọi `getNewProxy` hai lần liên tiếp

- Vấn đề: lần gọi hai chỉ để đọc thời gian chờ từ thông báo lỗi; nếu lần hai cũng thành công (gói cho đổi IP ngay) thì IP nhận ở lần một đã bị thay, wrapper trả proxy không còn dùng được. `proxy.IsSuccess` truy cập trước `proxy?.Message` (null-check sai thứ tự).
- Vị trí: `src/TqkLibrary.Http.Api.Proxy/Wrapper/Implements/AzProxyApiWrapper.cs:62`
- Vì sao: trả proxy chết, tốn lượt đổi IP. Sửa: dùng `getCurrentProxy` hoặc lấy proxy từ lần gọi hai khi nó thành công.
- Ngày ghi: 2026-11-30

### [Vừa] Wrapper proxy NRE khi nhà cung cấp trả lỗi không có `data`

- Vấn đề: `TinProxyApiWrapper` đọc `res.Data.NextRequest` trước khi kiểm `Code`; `TmProxyApiWrapper` dùng `result?.data.next_request` (`?.` không che `data` null); `ProxyNo1ComApiWrapper` đọc `res_status.Data.Proxy.Ip` vô điều kiện và gán `Proxy` cả khi đổi IP thất bại. Response lỗi thường có `data: null` nên ném NRE thay vì trả `IsSuccess = false` để `ProxyWrapperManaged` chờ lượt sau.
- Vị trí: `src/TqkLibrary.Http.Api.Proxy/Wrapper/Implements/TinProxyApiWrapper.cs:55`, `src/TqkLibrary.Http.Api.Proxy/Wrapper/Implements/TmProxyApiWrapper.cs:55`, `src/TqkLibrary.Http.Api.Proxy/Wrapper/Implements/ProxyNo1ComApiWrapper.cs:63`
- Vì sao: `GetProxyAsync` ném ra ngoài thay vì retry. Sửa: kiểm `Data` null, trả `IsSuccess = false` với `NextTime` mặc định.
- Ngày ghi: 2026-11-30

### [Vừa] `ObcProxyApiWrapper.GetNewProxyAsync` bỏ qua kết quả `Reset` và trạng thái đang reset

- Vấn đề: `ObcStatus` trả về từ `Reset` không được kiểm; ngay sau đó `ProxyList` lấy proxy và báo thành công dù cổng còn `Resetting == true` (modem đang quay số lại).
- Vị trí: `src/TqkLibrary.Http.Api.Proxy/Wrapper/Implements/ObcProxyApiWrapper.cs:59`
- Vì sao: người dùng nhận proxy chưa có mạng. Sửa: kiểm `Status`, poll `Status`/`Resetting` tới khi xong hoặc trả `IsSuccess = false`.
- Ngày ghi: 2026-11-30

### [Vừa] `TinsoftUserApi.ExtendKey` gọi nhầm `orderKeys.php`

- Vấn đề: `ExtendKey` dùng cùng endpoint `/orderKeys.php` với `OrderKeys` (copy-paste), chỉ khác tham số `proxy_key`. Gọi gia hạn có thể thành đặt mua key mới (trừ tiền) hoặc lỗi.
- Vị trí: `src/TqkLibrary.Http.Api.Proxy/Services/TinsoftUserApi.cs:77`
- Vì sao: rủi ro mất tiền. Đối chiếu tài liệu Tinsoft rồi sửa đường dẫn (vd `extendKey.php`).
- Ngày ghi: 2026-11-30

### [Vừa] `TinsoftProxyApiWrapper`/`TmProxyApiWrapper` không truyền `cancellationToken`

- Vấn đề: `ChangeProxy(Location)` và `GetNewProxy(Location)` bỏ token nhận từ `GetNewProxyAsync`; huỷ `ProxyWrapperManaged.GetProxyAsync` phải chờ request xong trong khi đang giữ `_asyncLock`.
- Vị trí: `src/TqkLibrary.Http.Api.Proxy/Wrapper/Implements/TinsoftProxyApiWrapper.cs:53`, `src/TqkLibrary.Http.Api.Proxy/Wrapper/Implements/TmProxyApiWrapper.cs:51`
- Vì sao: huỷ chậm và chặn mọi caller khác. Sửa: truyền `cancellationToken`.
- Ngày ghi: 2026-11-30

### [Vừa] `DropboxApiNonLogin.DownloadFileAsync` gói nhầm response và rò response tải file

- Vấn đề: stream trả về được bọc bằng `httpResponseMessage` (response của `fetch_user_content_link`, nằm trong `using` nên bị dispose khi hàm trả về) thay vì `res` (response tải file thật); `res` không bao giờ dispose, giữ kết nối tới khi GC.
- Vị trí: `src/TqkLibrary.Http.Api.CloudStorage.Dropbox/DropboxApiNonLogin.cs:228`, `src/TqkLibrary.Http.Api.CloudStorage.Dropbox/DropboxApiNonLogin.cs:230`
- Vì sao: rò kết nối mỗi lần tải. Sửa: `new HttpResponseStreamWrapper(res, stream)`.
- Ngày ghi: 2026-11-30

### [Vừa] `OneDriveApiNonLogin.DownloadFileAsync` đệm cả file vào RAM

- Vấn đề: request tải file dùng `HttpCompletionOption.ResponseContentRead` nên toàn bộ nội dung được đọc vào bộ nhớ trước khi trả stream (trái ý đồ `HttpResponseStreamWrapper`); file lớn gây `OutOfMemoryException` hoặc vượt `MaxResponseContentBufferSize`. Response lỗi không dispose khi `EnsureSuccessStatusCode` ném.
- Vị trí: `src/TqkLibrary.Http.Api.CloudStorage.OneDrive/OneDriveApiNonLogin.cs:205`
- Vì sao: Sửa: `ResponseHeadersRead`, dispose response khi lỗi.
- Ngày ghi: 2026-11-30

### [Vừa] `OneDriveApiNonLogin.Dispose` không dispose `HttpClient`

- Vấn đề: `Dispose(bool)` rỗng nên `HttpClient` (và handler tạo trong constructor mặc định với `disposeHandler: true`) không bao giờ được giải phóng.
- Vị trí: `src/TqkLibrary.Http.Api.CloudStorage.OneDrive/OneDriveApiNonLogin.cs:82`
- Vì sao: rò socket/handler mỗi instance. Sửa: `if (isDisposing) _httpClient.Dispose();`, bỏ finalizer.
- Ngày ghi: 2026-11-30

### [Vừa] `DriveFileListOption(FileList)` làm mất query/resourcekey khi sang trang

- Vấn đề: constructor phân trang chỉ chép `NextLink`/`NextPageToken`; `Query`, `FolderId`, `Resourcekey`, `MaxResults`... mất. Khi `NextLink` rỗng mà có `NextPageToken` thì `ListPublicFolderAsync` ném vì `Query` null; khi có `NextLink` thì header `x-goog-drive-resource-keys` không gửi nên trang 2 của folder cần resourcekey bị từ chối.
- Vị trí: `src/TqkLibrary.Http.Api.CloudStorage.GoogleDrive/DriveFileListOption.cs:12`
- Vì sao: phân trang folder lớn hỏng. Sửa: nhận thêm option trước đó và chép các trường còn lại.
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

### [Thấp] Vòng poll captcha không truyền `cancellationToken` vào request

- Vấn đề: `MultibotInApi.WaitTaskCompletedAsync` gọi `GetTaskResultAsync(data)` không truyền token; vòng `while(true)` của Multibot/RockCaptcha không có giới hạn thời gian.
- Vị trí: `src/TqkLibrary.Http.Api.Captcha/Services/MultibotInApi.cs:46`, `src/TqkLibrary.Http.Api.Captcha/Services/RockCaptchaComApi.cs:109`
- Vì sao: huỷ chậm, không có timeout mặc định. Sửa: truyền token, thêm tham số timeout.
- Ngày ghi: 2026-11-30

### [Thấp] `ProxyInfo.Equals` so `Address` không phân biệt hoa thường nhưng `GetHashCode` thì có

- Vấn đề: `Equals` dùng `OrdinalIgnoreCase` còn `hashCode.Add(Address)` băm phân biệt hoa thường; hai object bằng nhau có hash khác nhau, phá hợp đồng khi dùng trong `Dictionary`/`HashSet`.
- Vị trí: `src/TqkLibrary.Http.Api.Proxy/Wrapper/ProxyInfo.cs:26`, `src/TqkLibrary.Http.Api.Proxy/Wrapper/ProxyInfo.cs:37`
- Vì sao: Sửa: `hashCode.Add(Address, StringComparer.OrdinalIgnoreCase)`.
- Ngày ghi: 2026-11-30

### [Thấp] `TinsoftUserApi` format ngày theo culture hiện tại

- Vấn đề: `$"{dateTime:dd-MM-yyyy HH:mm:ss}"` dùng culture hiện tại; culture lịch khác (`th-TH`) cho năm sai.
- Vị trí: `src/TqkLibrary.Http.Api.Proxy/Services/TinsoftUserApi.cs:64`, `src/TqkLibrary.Http.Api.Proxy/Services/TinsoftUserApi.cs:79`
- Vì sao: Sửa: `dateTime.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture)`.
- Ngày ghi: 2026-11-30

### [Thấp] `Proxyv4NetApi` ghép URL ra hai dấu `/`

- Vấn đề: `EndPoint` mặc định `https://api.proxyv4.net/` cộng chuỗi `"/api/..."` thành `https://api.proxyv4.net//api/...`; phụ thuộc server chấp nhận `//`.
- Vị trí: `src/TqkLibrary.Http.Api.Proxy/Services/Proxyv4NetApi.cs:22`, `src/TqkLibrary.Http.Api.Proxy/Services/Proxyv4NetApi.cs:39`
- Vì sao: Sửa: `new UrlBuilder(EndPoint, "api", "user-info")`.
- Ngày ghi: 2026-11-30

### [Thấp] `OneDriveApiNonLogin.ListChildItemsV2` đặt tên tham số `%24top` đã mã hoá sẵn

- Vấn đề: key `"%24top"`/`"%24expand"` đưa vào `NameValueCollection` của `ParseQueryString`; khi xuất chuỗi, `%` bị mã hoá thành `%25` nên server nhận tên `%24top` chứ không phải `$top` và bỏ qua (cần xác nhận cách `UrlBuilder.WithParams` encode).
- Vị trí: `src/TqkLibrary.Http.Api.CloudStorage.OneDrive/OneDriveApiNonLogin.cs:313`
- Vì sao: Sửa: dùng key `"$top"`, `"$expand"`.
- Ngày ghi: 2026-11-30

### [Thấp] `OneDriveApiNonLogin.DecodeShortLinkAsync` ném khi redirect đầu là URL tương đối

- Vấn đề: lần redirect thứ hai có xử lý `Location` tương đối nhưng lần đầu gọi thẳng `Location.Query`, ném `InvalidOperationException` với Uri tương đối. `JsonDocument.Parse` ở các hàm list/metadata không dispose.
- Vị trí: `src/TqkLibrary.Http.Api.CloudStorage.OneDrive/OneDriveApiNonLogin.cs:104`
- Vì sao: Sửa: `new Uri(uri, location)` trước khi đọc query; `using var doc = JsonDocument.Parse(text)`.
- Ngày ghi: 2026-11-30

### [Thấp] Client CloudStorage có finalizer gọi `HttpClient.Dispose`; `DropboxApiNonLogin.GetT()` NRE

- Vấn đề: `DropboxApiNonLogin`, `GoogleDriveApiNonLogin` có finalizer dispose object managed (`HttpClient`), kể cả `HttpClient` truyền từ ngoài qua constructor `protected`. `DropboxApiNonLogin(HttpClient)` để `cookieHandler` null nên `GetT()` ném NRE.
- Vị trí: `src/TqkLibrary.Http.Api.CloudStorage.Dropbox/DropboxApiNonLogin.cs:71`, `src/TqkLibrary.Http.Api.CloudStorage.Dropbox/DropboxApiNonLogin.cs:114`, `src/TqkLibrary.Http.Api.CloudStorage.GoogleDrive/GoogleDriveApiNonLogin.cs:61`
- Vì sao: Sửa: bỏ finalizer, thêm cờ `_ownsHttpClient`; kiểm `cookieHandler` null.
- Ngày ghi: 2026-11-30
