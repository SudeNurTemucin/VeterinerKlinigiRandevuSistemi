using System.Security.Cryptography;
using System.Text;

namespace VeterinerKlinigiRandevuSistemi.Guvenlik;

//Kişisel MCP erişim anahtarı  üretme ve özetleme.
//Anahtarın kendisi veritabanında saklanmaz, sadece özetlenmiş hali saklanır.
public static class McpAnahtarYardimcisi
{
    public const string Saglayici = "MCP";              
    public const string OzetAdi = "AnahtarOzeti";       
    public const string TarihAdi = "OlusturmaZamani";
    private const string OnEk = "vk_";                   
    public static string YeniAnahtarUret() =>
        OnEk + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

    public static string OzetAl(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
}