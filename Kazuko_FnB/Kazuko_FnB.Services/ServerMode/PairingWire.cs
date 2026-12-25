using System;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Domain;
using Newtonsoft.Json;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>
    /// Đường nói chuyện lúc ghép máy. Hai bên trao đổi khóa ECDH, trộn với mã ghép 6 số: người nghe lén không thấy mật khẩu
    /// và không dò được mã từ gói tin; người không biết mã thì không qua được bước chứng minh.
    /// </summary>
    internal sealed class PairingWire : IDisposable
    {
        public const int Port = AppBrand.PairingPort;
        private const int MaxFrame = 8192;
        private const int TimeoutMs = 15000;
        private const int CodeRounds = 60000;
        private const int HashBytes = 32;

        private readonly TcpClient _tcp;
        private readonly NetworkStream _stream;
        private readonly ECDiffieHellmanCng _mine;
        private readonly byte[] _nonce = new byte[16];
        private byte[] _shared;   // ECDH + số ngẫu nhiên hai bên
        private byte[] _bothNonces;
        private byte[] _key;      // _shared trộn mã ghép

        public PairingWire(TcpClient tcp)
        {
            _tcp = tcp;
            _tcp.ReceiveTimeout = _tcp.SendTimeout = TimeoutMs;
            _stream = tcp.GetStream();
            _mine = new ECDiffieHellmanCng(256)
            {
                KeyDerivationFunction = ECDiffieHellmanKeyDerivationFunction.Hash,
                HashAlgorithm = CngAlgorithm.Sha256
            };
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(_nonce);
        }

        public byte[] PublicKey
        {
            get { return _mine.PublicKey.ToByteArray(); }
        }

        public byte[] Nonce
        {
            get { return _nonce; }
        }

        /// <summary>Sau khi nhận khóa công khai của bên kia.</summary>
        public void Agree(byte[] otherPublicKey, byte[] otherNonce, bool isClient)
        {
            if (otherPublicKey == null || otherNonce == null || otherNonce.Length != _nonce.Length)
                throw new InvalidDataException("pairing hello");
            _bothNonces = isClient ? _nonce.Concat(otherNonce).ToArray() : otherNonce.Concat(_nonce).ToArray();
            _mine.SecretPrepend = _bothNonces;
            using (CngKey other = CngKey.Import(otherPublicKey, CngKeyBlobFormat.EccPublicBlob))
                _shared = _mine.DeriveKeyMaterial(other);
        }

        public void UseCode(string code)
        {
            using (var slow = new Rfc2898DeriveBytes(Encoding.ASCII.GetBytes(code), _bothNonces, CodeRounds, HashAlgorithmName.SHA256))
                _key = Mac(_shared, slow.GetBytes(HashBytes));
        }

        /// <summary>Bằng chứng biết mã ghép; mỗi bên một nhãn nên không gửi trả lại bằng chứng của bên kia được.</summary>
        public byte[] Proof(string side)
        {
            return Mac(_key, Encoding.ASCII.GetBytes("proof-" + side));
        }

        public static bool SameBytes(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= a[i] ^ b[i];
            return diff == 0;
        }

        /// <summary>IV + bản mã + HMAC.</summary>
        public byte[] Seal(object value)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = Mac(_key, Encoding.ASCII.GetBytes("encrypt"));
                using (ICryptoTransform t = aes.CreateEncryptor())
                {
                    byte[] plain = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(value));
                    byte[] body = aes.IV.Concat(t.TransformFinalBlock(plain, 0, plain.Length)).ToArray();
                    return body.Concat(Mac(SealKey(), body)).ToArray();
                }
            }
        }

        public T Unseal<T>(byte[] data)
        {
            if (data == null || data.Length < HashBytes + 32)
                throw new InvalidDataException("pairing seal");
            byte[] body = data.Take(data.Length - HashBytes).ToArray();
            if (!SameBytes(Mac(SealKey(), body), data.Skip(body.Length).ToArray()))
                throw new InvalidDataException("pairing seal");
            using (Aes aes = Aes.Create())
            {
                aes.Key = Mac(_key, Encoding.ASCII.GetBytes("encrypt"));
                aes.IV = body.Take(16).ToArray();
                using (ICryptoTransform t = aes.CreateDecryptor())
                    return JsonConvert.DeserializeObject<T>(Encoding.UTF8.GetString(t.TransformFinalBlock(body, 16, body.Length - 16)));
            }
        }

        private byte[] SealKey()
        {
            return Mac(_key, Encoding.ASCII.GetBytes("seal"));
        }

        public void Send(PairingMessage message)
        {
            byte[] body = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(message));
            byte[] frame = BitConverter.GetBytes(body.Length).Concat(body).ToArray();
            _stream.Write(frame, 0, frame.Length);
        }

        public PairingMessage Receive()
        {
            int length = BitConverter.ToInt32(ReadExactly(4), 0);
            if (length <= 0 || length > MaxFrame)
                throw new InvalidDataException("pairing frame");
            PairingMessage message = JsonConvert.DeserializeObject<PairingMessage>(Encoding.UTF8.GetString(ReadExactly(length)));
            if (message == null)
                throw new InvalidDataException("pairing frame");
            return message;
        }

        private byte[] ReadExactly(int count)
        {
            var data = new byte[count];
            for (int done = 0; done < count;)
            {
                int n = _stream.Read(data, done, count - done);
                if (n == 0)
                    throw new EndOfStreamException("pairing closed");
                done += n;
            }
            return data;
        }

        private static byte[] Mac(byte[] key, byte[] data)
        {
            using (var h = new HMACSHA256(key))
                return h.ComputeHash(data);
        }

        public void Dispose()
        {
            _mine.Dispose();
            _tcp.Close();
        }
    }

    /// <summary>Một gói lúc ghép máy; mỗi bước chỉ dùng vài ô.</summary>
    internal sealed class PairingMessage
    {
        public string Error { get; set; }
        public byte[] PublicKey { get; set; }
        public byte[] Nonce { get; set; }
        public string Machine { get; set; }
        public string Version { get; set; }
        public byte[] Proof { get; set; }
        public byte[] Sealed { get; set; }
    }

    /// <summary>Phần máy chủ gửi khi mã đúng; luôn nằm trong gói đã mã hóa.</summary>
    internal sealed class PairingGrant
    {
        public int Port { get; set; }
        public string Database { get; set; }
        public string Password { get; set; }
        public string ClientId { get; set; }
        public DateTime ServerNow { get; set; }
    }

    internal static class PairingErrors
    {
        public const string WrongCode = "sai-ma";
        public const string Expired = "het-han";
        public const string Cancelled = "huy";
        public const string Version = "phien-ban";
        public const string Failed = "loi";
        public const string Full = "het-cho";
    }
}
