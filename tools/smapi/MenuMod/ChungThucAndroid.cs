#nullable enable
#if ANDROID
using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Android.Security.Keystore;
using AowVN.KhoMod;
using Java.Security;
using Java.Security.Spec;
using Newtonsoft.Json.Linq;

namespace AowVN.MenuMod
{
    /// <summary>
    /// Android Key Attestation: phần cứng của máy tạo một khóa và cấp chứng thư ghi tên gói, chữ ký của app đang chạy, Google ký ở gốc.
    /// App ký bằng khóa khác không xin được chứng thư mang chữ ký của AowVN. Không cần Google Play Services.
    /// </summary>
    internal static class ChungThucAndroid
    {
        private const string Ten = "aowvn-ve", Kho = "AndroidKeyStore";

        public static Task<JObject> Lam(string de) => Task.Run(() =>
        {
            var ks = KeyStore.GetInstance(Kho)!;
            ks.Load(null);
            try
            {
                var tao = KeyPairGenerator.GetInstance("EC", Kho)!;
                using var y = new KeyGenParameterSpec.Builder(Ten, KeyStorePurpose.Sign);
                y.SetAlgorithmParameterSpec(new ECGenParameterSpec("secp256r1"));
                y.SetDigests("SHA-256");
                y.SetAttestationChallenge(Encoding.UTF8.GetBytes(de));
                tao.Initialize(y.Build());
                tao.GenerateKeyPair();
                var chuoi = ks.GetCertificateChain(Ten) ?? throw new InvalidOperationException("Máy không cấp chứng thư.");
                return new JObject { ["may"] = "android", ["de"] = de, ["chuoi"] = new JArray(chuoi.Select(c => Convert.ToBase64String(c.GetEncoded()!))) };
            }
            finally { ks.DeleteEntry(Ten); }    // chỉ cần chứng thư, không dùng khóa
        });
    }
}
#endif
