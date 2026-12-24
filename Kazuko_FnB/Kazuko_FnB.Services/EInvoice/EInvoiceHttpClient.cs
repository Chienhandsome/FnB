using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    public sealed class EInvoiceHttpResponse
    {
        public EInvoiceCallKind Kind { get; set; }
        public int Status { get; set; }
        public string Body { get; set; }
        public byte[] Bytes { get; set; }
        public string Error { get; set; }
    }

    /// <summary>
    /// Gọi HTTP dùng chung cho các lớp nhà cung cấp REST (nha-cung-cap.md §1): TLS 1.2, chờ tối đa 90 giây,
    /// phân loại lỗi: không kết nối được (chắc chắn chưa gửi) → Failed; hết giờ, đứt giữa chừng, 5xx → Unknown.
    /// Không ghi header xác thực ra đâu cả.
    /// </summary>
    public static class EInvoiceHttpClient
    {
        public const int TimeoutMs = 90000;

        static EInvoiceHttpClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        public static EInvoiceHttpResponse Send(string method, string url, IDictionary<string, string> headers, string body, string contentType)
        {
            HttpWebRequest req;
            try
            {
                req = (HttpWebRequest)WebRequest.Create(url);
            }
            catch (Exception ex) when (ex is UriFormatException || ex is NotSupportedException || ex is ArgumentException)
            {
                return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Failed, Error = "Địa chỉ kết nối không hợp lệ." };
            }
            req.Method = method;
            req.Timeout = TimeoutMs;
            req.ReadWriteTimeout = TimeoutMs;
            req.Accept = "application/json, */*";
            if (headers != null)
            {
                foreach (KeyValuePair<string, string> h in headers)
                    req.Headers[h.Key] = h.Value;
            }
            try
            {
                if (body != null)
                {
                    byte[] data = Encoding.UTF8.GetBytes(body);
                    req.ContentType = contentType ?? "application/json; charset=utf-8";
                    req.ContentLength = data.Length;
                    using (Stream s = req.GetRequestStream())
                        s.Write(data, 0, data.Length);
                }
                using (var resp = (HttpWebResponse)req.GetResponse())
                    return Read(resp, EInvoiceCallKind.Success);
            }
            catch (WebException ex)
            {
                var resp = ex.Response as HttpWebResponse;
                if (resp != null)
                {
                    using (resp)
                    {
                        int code = (int)resp.StatusCode;
                        return Read(resp, code >= 500 ? EInvoiceCallKind.Unknown : EInvoiceCallKind.Failed);
                    }
                }
                bool notSent = ex.Status == WebExceptionStatus.NameResolutionFailure
                    || ex.Status == WebExceptionStatus.ConnectFailure
                    || ex.Status == WebExceptionStatus.ProxyNameResolutionFailure
                    || ex.Status == WebExceptionStatus.TrustFailure
                    || ex.Status == WebExceptionStatus.SecureChannelFailure;
                return new EInvoiceHttpResponse
                {
                    Kind = notSent ? EInvoiceCallKind.Failed : EInvoiceCallKind.Unknown,
                    Error = notSent ? "Không kết nối được tới nhà cung cấp (" + ex.Status + ")."
                                    : "Không nhận được trả lời của nhà cung cấp (" + ex.Status + ")."
                };
            }
            catch (IOException ex)
            {
                return new EInvoiceHttpResponse { Kind = EInvoiceCallKind.Unknown, Error = "Đứt kết nối: " + UserError.Text(ex) };
            }
        }

        private static EInvoiceHttpResponse Read(HttpWebResponse resp, EInvoiceCallKind kind)
        {
            byte[] bytes;
            using (Stream s = resp.GetResponseStream())
            using (var ms = new MemoryStream())
            {
                if (s != null)
                    s.CopyTo(ms);
                bytes = ms.ToArray();
            }
            return new EInvoiceHttpResponse
            {
                Kind = kind,
                Status = (int)resp.StatusCode,
                Bytes = bytes,
                Body = Encoding.UTF8.GetString(bytes)
            };
        }
    }
}
