/* HTTPS và mã băm cho menu MOD trên Switch.
   Bộ chạy .NET của SMAPI-NX không có thư viện mã hóa nên HttpClient, SHA1, SHA256 đều ném lỗi. Tệp này gọi mbedTLS của devkitPro (switch-mbedtls 2.28);
   phần C# ở CongSwitch.cs. build_turbo.sh biên dịch và nối vào smapi_nx.nro. Trên Linux dịch được cùng mã này để kiểm (kiem.c). */
#include <stdlib.h>
#include <string.h>
#include <mbedtls/ctr_drbg.h>
#include <mbedtls/entropy.h>
#include <mbedtls/net_sockets.h>
#include <mbedtls/sha1.h>
#include <mbedtls/sha256.h>
#include <mbedtls/ssl.h>
#include <mbedtls/x509_crt.h>

static mbedtls_x509_crt goc_tin;

#ifdef __SWITCH__
/* Của bộ khởi chạy SMAPI-NX: mở dịch vụ mạng ở lần đầu, gọi lại nhiều lần không sao. Nó chỉ tự gọi khi .NET mở socket, còn ở đây mbedTLS mở thẳng. */
extern void socket_esnure_init_thread_safe(void);

/* Bộ gom rác của .NET cho bộ nhớ phình thêm một phần ba rồi mới dọn lần lớn, không để ý vùng nhớ của Switch có hạn. Chơi lâu với mod mở rộng lớn thì
   hết chỗ trước khi kịp dọn, game văng. Mốc mềm bắt nó dọn sớm khi gần đầy. Đi kèm chỗ chia lại bộ nhớ trong chuan_bi.py (chia_bo_nho). */
extern int __real_setenv(const char *ten, const char *gia_tri, int de);
int __wrap_setenv(const char *ten, const char *gia_tri, int de)
{
    if (!strcmp(ten, "MONO_GC_PARAMS") && !strcmp(gia_tri, "nursery-size=32m")) gia_tri = "nursery-size=32m,soft-heap-limit=1300m";
    return __real_setenv(ten, gia_tri, de);
}
#else
static void socket_esnure_init_thread_safe(void) { }
#endif

typedef struct { mbedtls_net_context mang; mbedtls_ssl_context ssl; mbedtls_ssl_config cau_hinh; mbedtls_ctr_drbg_context ngau; mbedtls_entropy_context nguon; } Noi;

/* Danh sách chứng chỉ gốc, dạng PEM, len tính cả byte 0 ở cuối. Gọi một lần trước khi mở kết nối. Trả số chứng chỉ không đọc được, âm là hỏng cả tệp. */
int aowvn_goc(const unsigned char *pem, int len) { mbedtls_x509_crt_init(&goc_tin); return mbedtls_x509_crt_parse(&goc_tin, pem, (size_t)len); }

void aowvn_dong(Noi *n)
{
    if (!n) return;
    mbedtls_ssl_close_notify(&n->ssl);
    mbedtls_net_free(&n->mang); mbedtls_ssl_free(&n->ssl); mbedtls_ssl_config_free(&n->cau_hinh);
    mbedtls_ctr_drbg_free(&n->ngau); mbedtls_entropy_free(&n->nguon); free(n);
}

/* co: khi hỏng vì chứng chỉ thì là cờ MBEDTLS_X509_BADCERT_*, ví dụ 1 = hết hạn, 0x200 = chưa tới ngày dùng (thường do đồng hồ máy sai) */
Noi *aowvn_mo(const char *may, const char *cong, int cho_ms, int *loi, unsigned int *co)
{
    int r; Noi *n = calloc(1, sizeof *n);
    *co = 0; *loi = -1;
    if (!n) return NULL;
    mbedtls_net_init(&n->mang); mbedtls_ssl_init(&n->ssl); mbedtls_ssl_config_init(&n->cau_hinh); mbedtls_ctr_drbg_init(&n->ngau); mbedtls_entropy_init(&n->nguon);
    if ((r = mbedtls_ctr_drbg_seed(&n->ngau, mbedtls_entropy_func, &n->nguon, NULL, 0))) goto hong;
    if ((r = mbedtls_ssl_config_defaults(&n->cau_hinh, MBEDTLS_SSL_IS_CLIENT, MBEDTLS_SSL_TRANSPORT_STREAM, MBEDTLS_SSL_PRESET_DEFAULT))) goto hong;
    mbedtls_ssl_conf_min_version(&n->cau_hinh, MBEDTLS_SSL_MAJOR_VERSION_3, MBEDTLS_SSL_MINOR_VERSION_3);
    mbedtls_ssl_conf_authmode(&n->cau_hinh, MBEDTLS_SSL_VERIFY_REQUIRED);
    mbedtls_ssl_conf_ca_chain(&n->cau_hinh, &goc_tin, NULL);
    mbedtls_ssl_conf_rng(&n->cau_hinh, mbedtls_ctr_drbg_random, &n->ngau);
    mbedtls_ssl_conf_read_timeout(&n->cau_hinh, (uint32_t)cho_ms);
    if ((r = mbedtls_ssl_setup(&n->ssl, &n->cau_hinh)) || (r = mbedtls_ssl_set_hostname(&n->ssl, may))) goto hong;
    socket_esnure_init_thread_safe();
    if ((r = mbedtls_net_connect(&n->mang, may, cong, MBEDTLS_NET_PROTO_TCP))) goto hong;
    mbedtls_ssl_set_bio(&n->ssl, &n->mang, mbedtls_net_send, NULL, mbedtls_net_recv_timeout);
    while ((r = mbedtls_ssl_handshake(&n->ssl)))
        if (r != MBEDTLS_ERR_SSL_WANT_READ && r != MBEDTLS_ERR_SSL_WANT_WRITE) { *co = mbedtls_ssl_get_verify_result(&n->ssl); goto hong; }
    *loi = 0;
    return n;
hong:
    *loi = r; aowvn_dong(n);
    return NULL;
}

/* Trả số byte đọc được, 0 là hết, âm là mã lỗi mbedTLS. Máy kia cắt ngang (không báo hết) là lỗi. */
int aowvn_doc(Noi *n, unsigned char *b, int len)
{
    int r;
    do r = mbedtls_ssl_read(&n->ssl, b, (size_t)len); while (r == MBEDTLS_ERR_SSL_WANT_READ || r == MBEDTLS_ERR_SSL_WANT_WRITE);
    return r == MBEDTLS_ERR_SSL_PEER_CLOSE_NOTIFY ? 0 : r;
}

int aowvn_ghi(Noi *n, const unsigned char *b, int len)
{
    int r, da = 0;
    while (da < len)
    {
        r = mbedtls_ssl_write(&n->ssl, b + da, (size_t)(len - da));
        if (r > 0) da += r;
        else if (r != MBEDTLS_ERR_SSL_WANT_READ && r != MBEDTLS_ERR_SSL_WANT_WRITE) return r;
    }
    return 0;
}

int aowvn_sha1(const unsigned char *d, int len, unsigned char *ra) { return mbedtls_sha1_ret(d, (size_t)len, ra); }
void *aowvn_sha256_moi(void)
{
    mbedtls_sha256_context *c = malloc(sizeof *c);
    if (c) { mbedtls_sha256_init(c); mbedtls_sha256_starts_ret(c, 0); }
    return c;
}
int aowvn_sha256_them(void *c, const unsigned char *d, int len) { return mbedtls_sha256_update_ret(c, d, (size_t)len); }
/* ra = NULL: chỉ giải phóng */
int aowvn_sha256_xong(void *c, unsigned char *ra)
{
    int r = ra ? mbedtls_sha256_finish_ret(c, ra) : 0;
    mbedtls_sha256_free(c); free(c);
    return r;
}

#ifdef __SWITCH__
/* DllImport("aowvn_mang") của C# tìm tới đây */
typedef struct { const char *ten; void *ham; } Ham;
static const Ham bang[] = {
    { "aowvn_goc", aowvn_goc }, { "aowvn_mo", aowvn_mo }, { "aowvn_doc", aowvn_doc }, { "aowvn_ghi", aowvn_ghi }, { "aowvn_dong", aowvn_dong }, { "aowvn_sha1", aowvn_sha1 },
    { "aowvn_sha256_moi", aowvn_sha256_moi }, { "aowvn_sha256_them", aowvn_sha256_them }, { "aowvn_sha256_xong", aowvn_sha256_xong } };
extern void *mono_dl_fallback_register(void *(*mo)(const char *, int, char **, void *), void *(*tim)(void *, const char *, char **, void *), void *(*dong)(void *, void *), void *);
static void *mo_tv(const char *ten, int co, char **loi, void *u) { (void)co; (void)loi; (void)u; return ten && !strcmp(ten, "aowvn_mang") ? (void *)bang : NULL; }
static void *tim_ham(void *h, const char *ten, char **loi, void *u)
{
    (void)loi; (void)u;
    if (h == (void *)bang)
        for (size_t i = 0; i < sizeof bang / sizeof *bang; i++) if (!strcmp(ten, bang[i].ten)) return bang[i].ham;
    return NULL;
}
static void *dong_tv(void *h, void *u) { (void)h; (void)u; return NULL; }
void aowvn_mang_dang_ky(void) { mono_dl_fallback_register(mo_tv, tim_ham, dong_tv, NULL); }
#endif
