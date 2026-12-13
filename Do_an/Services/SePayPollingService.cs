
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.EntityClient;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using Newtonsoft.Json;
using Do_an.Services;

namespace Do_an.Services
{
    public static class SePayPollingService
    {
        private const int POLLING_INTERVAL_SECONDS = 5;
        private const int PAGE_SIZE = 100;
        private const int MAX_PAGES = 100;
        private const string METADATA_PREFIX = "SEPAYMETA1:";

        private static readonly object _syncRoot = new object();

        private static Timer _timer;
        private static HttpClient _httpClient;

        private static string _apiBaseUrl;
        private static string _apiToken;
        private static string _connectionString;

        private static Guid _bankAccountId;

        private static bool _started;
        private static int _isRunning;

        // =========================================================
        // START / STOP
        // =========================================================

        public static void Start()
        {
            lock (_syncRoot)
            {
                if (_started)
                {
                    return;
                }

                try
                {
                    _apiBaseUrl =
                        ConfigurationManager.AppSettings["SePay.LiveApiBaseUrl"];

                    if (string.IsNullOrWhiteSpace(_apiBaseUrl))
                    {
                        _apiBaseUrl = "https://userapi.sepay.vn/v2";
                    }

                    _apiToken =
                        ConfigurationManager.AppSettings["SePay.LiveApiToken"];

                    string bankAccountId =
                        ConfigurationManager.AppSettings["SePay.LiveBankAccountId"];

                    if (string.IsNullOrWhiteSpace(_apiToken))
                    {
                        Trace.TraceError(
                            "[SePay Polling] Chua cau hinh SePay.LiveApiToken.");

                        return;
                    }

                    if (!Guid.TryParse(bankAccountId, out _bankAccountId))
                    {
                        Trace.TraceError(
                            "[SePay Polling] SePay.LiveBankAccountId khong hop le.");

                        return;
                    }

                    _connectionString = LayProviderConnectionString();

                    ServicePointManager.SecurityProtocol |=
                        SecurityProtocolType.Tls12;

                    _httpClient = new HttpClient();

                    _httpClient.Timeout = TimeSpan.FromSeconds(25);

                    _started = true;

                    _timer = new Timer(
                        OnTimer,
                        null,
                        TimeSpan.Zero,
                        TimeSpan.FromSeconds(POLLING_INTERVAL_SECONDS));

                    Trace.TraceInformation(
                        "[SePay Polling] Da khoi dong. Chu ky: 5 giay.");
                }
                catch (Exception ex)
                {
                    _started = false;

                    Trace.TraceError(
                        "[SePay Polling] Loi khoi dong: " + ex);
                }
            }
        }

        public static void Stop()
        {
            Timer timer;

            lock (_syncRoot)
            {
                _started = false;

                timer = _timer;
                _timer = null;
            }

            if (timer != null)
            {
                timer.Change(
                    Timeout.Infinite,
                    Timeout.Infinite);

                timer.Dispose();
            }

            // Cho callback dang chay ket thuc.
            int waited = 0;

            while (Interlocked.CompareExchange(
                       ref _isRunning, 0, 0) == 1
                   && waited < 10000)
            {
                Thread.Sleep(100);
                waited += 100;
            }

            lock (_syncRoot)
            {
                if (_httpClient != null)
                {
                    _httpClient.Dispose();
                    _httpClient = null;
                }
            }

            Trace.TraceInformation(
                "[SePay Polling] Da dung dich vu.");
        }

        private static async void OnTimer(object state)
        {
            if (!_started)
            {
                return;
            }

            // Khong cho hai lan polling chay chong len nhau.
            if (Interlocked.Exchange(ref _isRunning, 1) == 1)
            {
                return;
            }

            try
            {
                await PollAsync();
            }
            catch (Exception ex)
            {
                Trace.TraceError(
                    "[SePay Polling] Loi polling: " + ex);
            }
            finally
            {
                Interlocked.Exchange(ref _isRunning, 0);
            }
        }

        // =========================================================
        // POLLING
        // =========================================================

        private static async Task PollAsync()
        {
            if (!_started || _httpClient == null)
            {
                return;
            }

            using (SqlConnection connection =
                   new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Lay hoac tao checkpoint.
                SePayPollingState state =
                    LayHoacTaoTrangThai(connection);

                // Lay tat ca giao dich moi tu SePay.
                List<SePayApiTransaction> transactions =
                    await LayGiaoDichMoiAsync(state);

                if (transactions == null || transactions.Count == 0)
                {
                    return;
                }

                Trace.TraceInformation(
                    "[SePay Polling] Nhan duoc "
                    + transactions.Count
                    + " giao dich.");

                // Xu ly tung giao dich theo thu tu API tra ve.
                foreach (SePayApiTransaction item in transactions)
                {
                    if (!_started)
                    {
                        return;
                    }

                    XuLyGiaoDich(connection, item);
                }

                // Chi cap nhat checkpoint sau khi xu ly het danh sach.
                SePayApiTransaction lastTransaction =
                    transactions[transactions.Count - 1];

                if (lastTransaction.Id == Guid.Empty)
                {
                    throw new InvalidOperationException(
                        "Giao dich cuoi khong co TransactionId hop le.");
                }

                CapNhatCheckpoint(
                    connection,
                    lastTransaction.Id);
            }
        }

        // =========================================================
        // SEPAY API
        // =========================================================

        private static async Task<List<SePayApiTransaction>>
            LayGiaoDichMoiAsync(SePayPollingState state)
        {
            List<SePayApiTransaction> result =
                new List<SePayApiTransaction>();

            for (int page = 1; page <= MAX_PAGES; page++)
            {
                List<string> query = new List<string>();

                query.Add(
                    "bank_account_id="
                    + Uri.EscapeDataString(_bankAccountId.ToString()));

                query.Add("per_page=" + PAGE_SIZE);

                query.Add("page=" + page);

                query.Add("transaction_date_sort=asc");

                query.Add("timestamp_format=iso8601");

                if (state.LastTransactionId.HasValue)
                {
                    query.Add(
                        "since_id="
                        + Uri.EscapeDataString(
                            state.LastTransactionId.Value.ToString()));
                }
                else
                {
                    query.Add(
                        "transaction_date_from="
                        + Uri.EscapeDataString(
                            DinhDangNgayApi(state.BaselineAt)));
                }

                string url =
                    _apiBaseUrl.TrimEnd('/')
                    + "/transactions?"
                    + string.Join("&", query);

                using (HttpRequestMessage request =
                       new HttpRequestMessage(
                           HttpMethod.Get,
                           url))
                {
                    request.Headers.Authorization =
                        new AuthenticationHeaderValue(
                            "Bearer",
                            _apiToken);

                    request.Headers.Accept.Add(
                        new MediaTypeWithQualityHeaderValue(
                            "application/json"));

                    using (HttpResponseMessage response =
                           await _httpClient.SendAsync(request))
                    {
                        string json =
                            await response.Content.ReadAsStringAsync();

                        if (!response.IsSuccessStatusCode)
                        {
                            throw new Exception(
                                "SePay API tra loi HTTP "
                                + (int)response.StatusCode
                                + ": "
                                + json);
                        }

                        SePayApiResponse apiResponse =
                            JsonConvert.DeserializeObject<SePayApiResponse>(
                                json);

                        if (apiResponse == null)
                        {
                            throw new Exception(
                                "Khong doc duoc du lieu JSON tu SePay.");
                        }

                        if (!string.Equals(
                                apiResponse.Status,
                                "success",
                                StringComparison.OrdinalIgnoreCase))
                        {
                            throw new Exception(
                                "SePay API khong tra ve status success: "
                                + json);
                        }

                        if (apiResponse.Data != null)
                        {
                            result.AddRange(apiResponse.Data);
                        }

                        bool hasMore =
                            apiResponse.Meta != null
                            && apiResponse.Meta.Pagination != null
                            && apiResponse.Meta.Pagination.HasMore;

                        if (!hasMore)
                        {
                            return result;
                        }
                    }
                }

                // Tranh vuot gioi han tan suat goi API.
                await Task.Delay(450);
            }

            throw new Exception(
                "Da vuot qua gioi han phan trang SePay.");
        }

        private static string DinhDangNgayApi(DateTime date)
        {
            DateTime unspecified =
                DateTime.SpecifyKind(
                    date,
                    DateTimeKind.Unspecified);

            // Du lieu ngay trong database dang duoc xem la gio Viet Nam.
            DateTimeOffset vietnamTime =
                new DateTimeOffset(
                    unspecified,
                    TimeSpan.FromHours(7));

            return vietnamTime.ToString(
                "yyyy-MM-dd'T'HH:mm:sszzz",
                CultureInfo.InvariantCulture);
        }

        // =========================================================
        // CHECKPOINT
        // =========================================================

        private static SePayPollingState LayHoacTaoTrangThai(
            SqlConnection connection)
        {
            using (SqlTransaction transaction =
                   connection.BeginTransaction(
                       IsolationLevel.Serializable))
            {
                try
                {
                    SePayPollingState state = null;

                    using (SqlCommand command = new SqlCommand(
                        @"SELECT LastTransactionId, BaselineAt
                          FROM dbo.SePayPollingState
                               WITH (UPDLOCK, HOLDLOCK)
                          WHERE BankAccountId = @bankId",
                        connection,
                        transaction))
                    {
                        command.Parameters.Add(
                            "@bankId",
                            SqlDbType.UniqueIdentifier).Value =
                            _bankAccountId;

                        using (SqlDataReader reader =
                               command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                state = new SePayPollingState
                                {
                                    LastTransactionId =
                                        reader.IsDBNull(0)
                                            ? (Guid?)null
                                            : reader.GetGuid(0),

                                    BaselineAt = reader.GetDateTime(1)
                                };
                            }
                        }
                    }

                    if (state == null)
                    {
                        using (SqlCommand command = new SqlCommand(
                            @"INSERT INTO dbo.SePayPollingState
                              (
                                  BankAccountId,
                                  LastTransactionId,
                                  BaselineAt,
                                  UpdatedAt
                              )
                              SELECT
                                  @bankId,
                                  NULL,
                                  COALESCE
                                  (
                                      (
                                          SELECT DATEADD
                                          (
                                              MINUTE,
                                              -5,
                                              MIN(NgayTao)
                                          )
                                          FROM dbo.ThanhToan
                                          WHERE PhuongThuc = 'ChuyenKhoan'
                                            AND TrangThai = 'ChuaThanhToan'
                                      ),
                                      DATEADD
                                      (
                                          SECOND,
                                          -30,
                                          DATEADD(HOUR, 7, SYSUTCDATETIME())
                                      )
                                  ),
                                  DATEADD(HOUR, 7, SYSUTCDATETIME())",
                            connection,
                            transaction))
                        {
                            command.Parameters.Add(
                                "@bankId",
                                SqlDbType.UniqueIdentifier).Value =
                                _bankAccountId;

                            command.ExecuteNonQuery();
                        }

                        using (SqlCommand command = new SqlCommand(
                            @"SELECT LastTransactionId, BaselineAt
                              FROM dbo.SePayPollingState
                              WHERE BankAccountId = @bankId",
                            connection,
                            transaction))
                        {
                            command.Parameters.Add(
                                "@bankId",
                                SqlDbType.UniqueIdentifier).Value =
                                _bankAccountId;

                            using (SqlDataReader reader =
                                   command.ExecuteReader())
                            {
                                if (!reader.Read())
                                {
                                    throw new Exception(
                                        "Khong tao duoc SePayPollingState.");
                                }

                                state = new SePayPollingState
                                {
                                    LastTransactionId =
                                        reader.IsDBNull(0)
                                            ? (Guid?)null
                                            : reader.GetGuid(0),

                                    BaselineAt = reader.GetDateTime(1)
                                };
                            }
                        }
                    }

                    transaction.Commit();

                    return state;
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        private static void CapNhatCheckpoint(
            SqlConnection connection,
            Guid lastTransactionId)
        {
            using (SqlCommand command = new SqlCommand(
                @"UPDATE dbo.SePayPollingState
                  SET LastTransactionId = @lastId,
                      UpdatedAt = DATEADD(HOUR, 7, SYSUTCDATETIME())
                  WHERE BankAccountId = @bankId",
                connection))
            {
                command.Parameters.Add(
                    "@lastId",
                    SqlDbType.UniqueIdentifier).Value =
                    lastTransactionId;

                command.Parameters.Add(
                    "@bankId",
                    SqlDbType.UniqueIdentifier).Value =
                    _bankAccountId;

                int rows = command.ExecuteNonQuery();

                if (rows != 1)
                {
                    throw new Exception(
                        "Khong cap nhat duoc checkpoint SePay.");
                }
            }
        }

        // =========================================================
        // XU LY GIAO DICH
        // =========================================================

        private static void XuLyGiaoDich(
    SqlConnection connection,
    SePayApiTransaction item)
        {
            if (item == null || item.Id == Guid.Empty)
            {
                throw new Exception(
                    "Giao dich SePay khong co ID hop le.");
            }

            string transferType =
                (item.TransferType ?? "").Trim().ToLowerInvariant();

            if (transferType != "in" && transferType != "out")
            {
                throw new Exception(
                    "TransferType khong hop le: " + transferType);
            }

            using (SqlTransaction transaction =
                   connection.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    if (DaTonTaiGiaoDich(connection, transaction, item.Id))
                    {
                        transaction.Commit();
                        return;
                    }

                    PaymentInfo payment = null;

                    string paymentCode =
                        string.IsNullOrWhiteSpace(item.Code)
                            ? null
                            : item.Code.Trim();

                    string processingStatus = "KhongKhop";
                    string processingMessage = "";

                    if (item.BankAccountId != _bankAccountId)
                    {
                        processingStatus = "TuChoi";
                        processingMessage =
                            "Giao dich khong thuoc tai khoan SePay da cau hinh.";
                    }
                    else if (transferType != "in")
                    {
                        processingStatus = "TuChoi";
                        processingMessage =
                            "Giao dich khong phai tien chuyen vao.";
                    }
                    else if (item.AmountIn <= 0)
                    {
                        processingStatus = "TuChoi";
                        processingMessage =
                            "So tien chuyen vao khong hop le.";
                    }
                    else if (string.IsNullOrWhiteSpace(paymentCode))
                    {
                        processingStatus = "KhongKhop";
                        processingMessage =
                            "Giao dich khong co ma thanh toan.";
                    }
                    else
                    {
                        payment = TimThanhToan(
                            connection,
                            transaction,
                            paymentCode);

                        if (payment == null)
                        {
                            processingStatus = "KhongKhop";
                            processingMessage =
                                "Khong tim thay thanh toan co MaThamChieu = " +
                                paymentCode;
                        }
                        else if (
                            string.Equals(
                                payment.TrangThai,
                                TrangThaiThanhToan.DaThanhToan,
                                StringComparison.OrdinalIgnoreCase)
                            ||
                            string.Equals(
                                payment.TrangThai,
                                TrangThaiThanhToan.ChoHoanTien,
                                StringComparison.OrdinalIgnoreCase)
                            ||
                            string.Equals(
                                payment.TrangThai,
                                TrangThaiThanhToan.DaHoanTien,
                                StringComparison.OrdinalIgnoreCase))
                        {
                            processingStatus = "DaThanhToanTruoc";
                            processingMessage =
                                "Khoan thanh toan da duoc ghi nhan truoc do; " +
                                "khong cong nhan them lan nua.";
                        }
                        else if (!string.Equals(
                            payment.TrangThai,
                            TrangThaiThanhToan.ChuaThanhToan,
                            StringComparison.OrdinalIgnoreCase))
                        {
                            processingStatus = "TuChoi";
                            processingMessage =
                                "Trang thai thanh toan khong hop le: " +
                                payment.TrangThai;
                        }
                        else if (item.AmountIn != payment.SoTien)
                        {
                            processingStatus = "TuChoi";
                            processingMessage =
                                "So tien nhan duoc khong khop so tien can thanh toan.";
                        }
                        else if (string.IsNullOrWhiteSpace(payment.MaThamChieu))
                        {
                            processingStatus = "KhongKhop";
                            processingMessage =
                                "Thanh toan khong co MaThamChieu.";
                        }
                        else
                        {
                            PaymentMetadata metadata =
                                DocMetadata(payment.GhiChu);

                            if (metadata == null)
                            {
                                processingStatus = "KhongKhop";
                                processingMessage =
                                    "Khong doc duoc metadata SePay trong GhiChu.";
                            }
                            else if (!KiemTraMetadata(
                                item,
                                payment,
                                paymentCode,
                                metadata,
                                out processingMessage))
                            {
                                processingStatus = "TuChoi";
                            }
                            else if (string.Equals(
                                payment.TrangThaiDonHang,
                                TrangThaiDonHang.DaHuy,
                                StringComparison.OrdinalIgnoreCase))
                            {
                                // Tiền đã vào tài khoản nhưng đơn đã hủy.
                                // Ghi nhận tiền đã nhận và chuyển sang chờ hoàn tiền.
                                CapNhatThanhToanChoHoanTien(
                                    connection,
                                    transaction,
                                    payment,
                                    item.AmountIn,
                                    paymentCode);

                                processingStatus = "ChoHoanTien";

                                processingMessage =
                                    "Tien da duoc SePay ghi nhan sau khi don da huy; " +
                                    "can hoan tien cho khach.";
                            }
                            else
                            {
                                CapNhatThanhToan(
                                    connection,
                                    transaction,
                                    payment,
                                    item.AmountIn,
                                    paymentCode);

                                processingStatus = "DaXacNhan";

                                processingMessage =
                                    "Da xac nhan thanh toan tu SePay API.";
                            }
                        }
                    }

                    GhiLogGiaoDich(
                        connection,
                        transaction,
                        item,
                        payment,
                        paymentCode,
                        processingStatus,
                        processingMessage);

                    transaction.Commit();

                    Trace.TraceInformation(
                        "[SePay Polling] Transaction " +
                        item.Id +
                        " - " +
                        processingStatus +
                        " - " +
                        processingMessage);
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        // =========================================================
        // TIM THANH TOAN
        // =========================================================

        private static PaymentInfo TimThanhToan(
            SqlConnection connection,
            SqlTransaction transaction,
            string paymentCode)
        {
            using (SqlCommand command = new SqlCommand(
                @"SELECT TOP (1)
                    tt.MaThanhToan,
                    tt.MaDonHang,
                    tt.SoTien,
                    tt.TrangThai,
                    tt.GhiChu,
                    dh.TrangThai,
                    tt.MaThamChieu
                  FROM dbo.ThanhToan AS tt
                       WITH (UPDLOCK, HOLDLOCK)
                  INNER JOIN dbo.DonHang AS dh
                       WITH (UPDLOCK, HOLDLOCK)
                    ON dh.MaDonHang = tt.MaDonHang
                  WHERE tt.PhuongThuc = 'ChuyenKhoan'
                    AND tt.MaThamChieu = @code
                  ORDER BY tt.MaThanhToan DESC",
                connection,
                transaction))
            {
                command.Parameters.Add(
                    "@code",
                    SqlDbType.NVarChar,
                    100).Value = paymentCode;

                using (SqlDataReader reader =
                       command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new PaymentInfo
                    {
                        MaThanhToan =
                            reader.GetInt32(0),

                        MaDonHang =
                            reader.GetInt32(1),

                        SoTien =
                            reader.GetDecimal(2),

                        TrangThai =
                            reader.IsDBNull(3)
                                ? null
                                : reader.GetString(3),

                        GhiChu =
                            reader.IsDBNull(4)
                                ? null
                                : reader.GetString(4),

                        TrangThaiDonHang =
                            reader.IsDBNull(5)
                                ? null
                                : reader.GetString(5),

                        // QUAN TRONG: phai gan cot thu 7.
                        MaThamChieu =
                            reader.IsDBNull(6)
                                ? null
                                : reader.GetString(6)
                    };
                }
            }
        }

        // =========================================================
        // KIEM TRA METADATA
        // =========================================================

        private static bool KiemTraMetadata(
            SePayApiTransaction item,
            PaymentInfo payment,
            string paymentCode,
            PaymentMetadata metadata,
            out string message)
        {
            message = "";

            if (!string.Equals(
                    payment.MaThamChieu,
                    paymentCode,
                    StringComparison.OrdinalIgnoreCase))
            {
                message =
                    "MaThamChieu khong khop ma giao dich.";

                return false;
            }

            if (!string.IsNullOrWhiteSpace(metadata.OrderCode)
                && !string.Equals(
                    metadata.OrderCode.Trim(),
                    paymentCode,
                    StringComparison.OrdinalIgnoreCase))
            {
                message =
                    "OrderCode trong metadata khong khop.";

                return false;
            }

            if (string.IsNullOrWhiteSpace(metadata.VaNumber))
            {
                message =
                    "Metadata khong co so tai khoan ao VA.";

                return false;
            }

            if (string.IsNullOrWhiteSpace(item.Va)
                || !CungGiaTri(item.Va, metadata.VaNumber))
            {
                message =
                    "So tai khoan ao VA khong khop.";

                return false;
            }

            if (string.IsNullOrWhiteSpace(metadata.AccountNumber)
                || string.IsNullOrWhiteSpace(item.AccountNumber)
                || !CungGiaTri(
                    item.AccountNumber,
                    metadata.AccountNumber))
            {
                message =
                    "Tai khoan ngan hang nhan tien khong khop.";

                return false;
            }

            if (metadata.Amount <= 0
                || metadata.Amount != payment.SoTien)
            {
                message =
                    "So tien trong metadata khong khop so tien thanh toan.";

                return false;
            }

            if (item.AmountIn != payment.SoTien)
            {
                message =
                    "So tien giao dich khong khop so tien thanh toan.";

                return false;
            }

            return true;
        }

        private static bool CungGiaTri(
            string first,
            string second)
        {
            return string.Equals(
                (first ?? "").Trim(),
                (second ?? "").Trim(),
                StringComparison.OrdinalIgnoreCase);
        }

        private static PaymentMetadata DocMetadata(string ghiChu)
        {
            if (string.IsNullOrWhiteSpace(ghiChu))
            {
                return null;
            }

            int prefixIndex = ghiChu.IndexOf(
                METADATA_PREFIX,
                StringComparison.Ordinal);

            if (prefixIndex < 0)
            {
                return null;
            }

            string encoded = ghiChu.Substring(
                prefixIndex + METADATA_PREFIX.Length);

            // Bo phan ghi chu them phia sau metadata.
            int separatorIndex = encoded.IndexOf(
                " | ",
                StringComparison.Ordinal);

            if (separatorIndex >= 0)
            {
                encoded = encoded.Substring(
                    0,
                    separatorIndex);
            }

            encoded = encoded.Trim();

            try
            {
                byte[] bytes =
                    Convert.FromBase64String(encoded);

                string json =
                    Encoding.UTF8.GetString(bytes);

                return JsonConvert.DeserializeObject<PaymentMetadata>(
                    json);
            }
            catch (Exception ex)
            {
                Trace.TraceError(
                    "[SePay Polling] Loi doc metadata: " + ex.Message);

                return null;
            }
        }
        private static void CapNhatThanhToanChoHoanTien(
    SqlConnection connection,
    SqlTransaction transaction,
    PaymentInfo payment,
    long amount,
    string paymentCode)
        {
            if (payment == null)
            {
                throw new ArgumentNullException("payment");
            }

            using (SqlCommand command = new SqlCommand(
                @"UPDATE dbo.ThanhToan
          SET TrangThai = @choHoanTien,
              NgayThanhToan = COALESCE(NgayThanhToan, DATEADD(HOUR, 7, SYSUTCDATETIME())),
              GhiChu = LEFT(
                  CASE
                      WHEN ISNULL(GhiChu, N'') = N''
                          THEN N'ChoHoanTien'
                      ELSE GhiChu + N' | ChoHoanTien'
                  END,
                  1000)
          WHERE MaThanhToan = @paymentId
            AND TrangThai = @chuaThanhToan
            AND MaThamChieu = @code
            AND SoTien = @amount",
                connection,
                transaction))
            {
                command.Parameters.Add(
                    "@choHoanTien",
                    SqlDbType.VarChar,
                    20
                ).Value = TrangThaiThanhToan.ChoHoanTien;

                command.Parameters.Add(
                    "@paymentId",
                    SqlDbType.Int
                ).Value = payment.MaThanhToan;

                command.Parameters.Add(
                    "@chuaThanhToan",
                    SqlDbType.VarChar,
                    20
                ).Value = TrangThaiThanhToan.ChuaThanhToan;

                command.Parameters.Add(
                    "@code",
                    SqlDbType.NVarChar,
                    100
                ).Value = paymentCode;

                command.Parameters.Add(
                    "@amount",
                    SqlDbType.Decimal
                ).Value = Convert.ToDecimal(amount);

                int rows = command.ExecuteNonQuery();

                if (rows != 1)
                {
                    throw new Exception(
                        "Khong the ghi nhan giao dich vao khoan cho hoan tien.");
                }
            }
        }
        // =========================================================
        // CAP NHAT THANH TOAN
        // =========================================================

        private static void CapNhatThanhToan(
            SqlConnection connection,
            SqlTransaction transaction,
            PaymentInfo payment,
            long amount,
            string paymentCode)
        {
            if (payment == null)
            {
                throw new ArgumentNullException("payment");
            }

            if (string.IsNullOrWhiteSpace(payment.MaThamChieu))
            {
                throw new Exception(
                    "MaThamChieu cua thanh toan dang bi null.");
            }

            using (SqlCommand command = new SqlCommand(
                @"UPDATE dbo.ThanhToan
                  SET TrangThai = 'DaThanhToan',
                      NgayThanhToan = DATEADD(HOUR, 7, SYSUTCDATETIME()),
                      GhiChu =
                          CASE
                              WHEN ISNULL(GhiChu, N'') = N''
                                  THEN N'SePay API Polling'
                              ELSE GhiChu + N' | SePay API Polling'
                          END
                  WHERE MaThanhToan = @paymentId
                    AND TrangThai = 'ChuaThanhToan'
                    AND MaThamChieu = @code
                    AND SoTien = @amount",
                connection,
                transaction))
            {
                command.Parameters.Add(
                    "@paymentId",
                    SqlDbType.Int).Value =
                    payment.MaThanhToan;

                command.Parameters.Add(
                    "@code",
                    SqlDbType.NVarChar,
                    100).Value =
                    paymentCode;

                command.Parameters.Add(
                    "@amount",
                    SqlDbType.Decimal).Value =
                    Convert.ToDecimal(amount);

                int rows = command.ExecuteNonQuery();

                if (rows != 1)
                {
                    throw new Exception(
                        "Cap nhat ThanhToan that bai. "
                        + "Khong co dong nao duoc cap nhat.");
                }
            }
        }

        // =========================================================
        // KIEM TRA GIAO DICH DA GHI LOG
        // =========================================================

        private static bool DaTonTaiGiaoDich(
            SqlConnection connection,
            SqlTransaction transaction,
            Guid transactionId)
        {
            using (SqlCommand command = new SqlCommand(
                @"SELECT TOP (1) 1
                  FROM dbo.SePayApiTransactionLog
                       WITH (UPDLOCK, HOLDLOCK)
                  WHERE TransactionId = @id",
                connection,
                transaction))
            {
                command.Parameters.Add(
                    "@id",
                    SqlDbType.UniqueIdentifier).Value =
                    transactionId;

                object result = command.ExecuteScalar();

                return result != null && result != DBNull.Value;
            }
        }

        // =========================================================
        // GHI LOG GIAO DICH
        // =========================================================

        private static void GhiLogGiaoDich(
            SqlConnection connection,
            SqlTransaction transaction,
            SePayApiTransaction item,
            PaymentInfo payment,
            string paymentCode,
            string processingStatus,
            string processingMessage)
        {
            string transferType =
                (item.TransferType ?? "").Trim().ToLowerInvariant();

            using (SqlCommand command = new SqlCommand(
                @"INSERT INTO dbo.SePayApiTransactionLog
                (
                    TransactionId,
                    BankAccountId,
                    MaThanhToan,
                    MaDonHang,
                    PaymentCode,
                    AccountNumber,
                    VirtualAccount,
                    VaId,
                    TransferType,
                    AmountIn,
                    AmountOut,
                    TransactionContent,
                    ReferenceNumber,
                    BankBrandName,
                    TransactionDate,
                    ProcessingStatus,
                    ProcessingMessage,
                    RawPayload,
                    NgayNhan,
                    NgayXuLy
                )
                VALUES
                (
                    @transactionId,
                    @bankAccountId,
                    @paymentId,
                    @orderId,
                    @paymentCode,
                    @accountNumber,
                    @virtualAccount,
                    @vaId,
                    @transferType,
                    @amountIn,
                    @amountOut,
                    @content,
                    @referenceNumber,
                    @bankBrandName,
                    @transactionDate,
                    @status,
                    @message,
                    @rawPayload,
                    DATEADD(HOUR, 7, SYSUTCDATETIME()),
                    DATEADD(HOUR, 7, SYSUTCDATETIME())
                )",
                connection,
                transaction))
            {
                command.Parameters.Add(
                    "@transactionId",
                    SqlDbType.UniqueIdentifier).Value =
                    item.Id;

                command.Parameters.Add(
                    "@bankAccountId",
                    SqlDbType.UniqueIdentifier).Value =
                    item.BankAccountId;

                command.Parameters.Add(
                    "@paymentId",
                    SqlDbType.Int).Value =
                    payment == null
                        ? (object)DBNull.Value
                        : payment.MaThanhToan;

                command.Parameters.Add(
                    "@orderId",
                    SqlDbType.Int).Value =
                    payment == null
                        ? (object)DBNull.Value
                        : payment.MaDonHang;

                command.Parameters.Add(
                    "@paymentCode",
                    SqlDbType.NVarChar,
                    100).Value =
                    string.IsNullOrWhiteSpace(paymentCode)
                        ? (object)DBNull.Value
                        : paymentCode;

                command.Parameters.Add(
                    "@accountNumber",
                    SqlDbType.NVarChar,
                    50).Value =
                    (object)item.AccountNumber ?? DBNull.Value;

                command.Parameters.Add(
                    "@virtualAccount",
                    SqlDbType.NVarChar,
                    100).Value =
                    (object)item.Va ?? DBNull.Value;

                command.Parameters.Add(
                    "@vaId",
                    SqlDbType.UniqueIdentifier).Value =
                    item.VaId.HasValue
                        ? (object)item.VaId.Value
                        : DBNull.Value;

                command.Parameters.Add(
                    "@transferType",
                    SqlDbType.VarChar,
                    10).Value =
                    transferType;

                command.Parameters.Add(
                    "@amountIn",
                    SqlDbType.BigInt).Value =
                    item.AmountIn;

                command.Parameters.Add(
                    "@amountOut",
                    SqlDbType.BigInt).Value =
                    item.AmountOut;

                command.Parameters.Add(
                    "@content",
                    SqlDbType.NVarChar,
                    1000).Value =
                    (object)item.TransactionContent ?? DBNull.Value;

                command.Parameters.Add(
                    "@referenceNumber",
                    SqlDbType.NVarChar,
                    100).Value =
                    (object)item.ReferenceNumber ?? DBNull.Value;

                command.Parameters.Add(
                    "@bankBrandName",
                    SqlDbType.NVarChar,
                    100).Value =
                    (object)item.BankBrandName ?? DBNull.Value;

                command.Parameters.Add(
                    "@transactionDate",
                    SqlDbType.DateTime2).Value =
                    item.TransactionDate.HasValue
                        ? (object)item.TransactionDate.Value.ToOffset(TimeSpan.FromHours(7)).DateTime
                        : DBNull.Value;

                command.Parameters.Add(
                    "@status",
                    SqlDbType.VarChar,
                    30).Value =
                    processingStatus;

                command.Parameters.Add(
                    "@message",
                    SqlDbType.NVarChar,
                    1000).Value =
                    processingMessage ?? "";

                command.Parameters.Add(
                    "@rawPayload",
                    SqlDbType.NVarChar,
                    -1).Value =
                    JsonConvert.SerializeObject(item);

                command.ExecuteNonQuery();
            }
        }

        // =========================================================
        // CONNECTION STRING
        // =========================================================

        private static string LayProviderConnectionString()
        {
            ConnectionStringSettings settings =
                ConfigurationManager.ConnectionStrings[
                    "SPORTIXEntities"];

            if (settings == null
                || string.IsNullOrWhiteSpace(settings.ConnectionString))
            {
                throw new Exception(
                    "Khong tim thay connection string SPORTIXEntities.");
            }

            string connectionString =
                settings.ConnectionString;

            if (connectionString.IndexOf(
                    "metadata=",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                EntityConnectionStringBuilder builder =
                    new EntityConnectionStringBuilder(
                        connectionString);

                return builder.ProviderConnectionString;
            }

            return connectionString;
        }

        // =========================================================
        // MODEL NOI BO
        // =========================================================

        private class SePayPollingState
        {
            public Guid? LastTransactionId { get; set; }

            public DateTime BaselineAt { get; set; }
        }

        private class PaymentInfo
        {
            public int MaThanhToan { get; set; }

            public int MaDonHang { get; set; }

            public decimal SoTien { get; set; }

            public string TrangThai { get; set; }

            public string GhiChu { get; set; }

            public string TrangThaiDonHang { get; set; }

            public string MaThamChieu { get; set; }
        }

        private class PaymentMetadata
        {
            public string OrderCode { get; set; }

            public string VaNumber { get; set; }

            public decimal Amount { get; set; }

            public string AccountNumber { get; set; }

            public string BankName { get; set; }

            public string AccountHolderName { get; set; }

            public string QrCodeUrl { get; set; }

            public string Status { get; set; }
        }

        private class SePayApiResponse
        {
            [JsonProperty("status")]
            public string Status { get; set; }

            [JsonProperty("data")]
            public List<SePayApiTransaction> Data { get; set; }

            [JsonProperty("meta")]
            public SePayApiMeta Meta { get; set; }
        }

        private class SePayApiMeta
        {
            [JsonProperty("pagination")]
            public SePayApiPagination Pagination { get; set; }
        }

        private class SePayApiPagination
        {
            [JsonProperty("has_more")]
            public bool HasMore { get; set; }
        }

        private class SePayApiTransaction
        {
            [JsonProperty("id")]
            public Guid Id { get; set; }

            [JsonProperty("bank_account_id")]
            public Guid BankAccountId { get; set; }

            [JsonProperty("transaction_date")]
            public DateTimeOffset? TransactionDate { get; set; }

            [JsonProperty("account_number")]
            public string AccountNumber { get; set; }

            [JsonProperty("va")]
            public string Va { get; set; }

            [JsonProperty("va_id")]
            public Guid? VaId { get; set; }

            [JsonProperty("transfer_type")]
            public string TransferType { get; set; }

            [JsonProperty("amount_in")]
            public long AmountIn { get; set; }

            [JsonProperty("amount_out")]
            public long AmountOut { get; set; }

            [JsonProperty("code")]
            public string Code { get; set; }

            [JsonProperty("transaction_content")]
            public string TransactionContent { get; set; }

            [JsonProperty("reference_number")]
            public string ReferenceNumber { get; set; }

            [JsonProperty("bank_brand_name")]
            public string BankBrandName { get; set; }
        }
    }
}
