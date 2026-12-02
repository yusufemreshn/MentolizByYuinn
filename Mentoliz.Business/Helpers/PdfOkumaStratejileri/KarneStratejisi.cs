using System.Globalization;
using System.Text.RegularExpressions;

namespace Mentoliz.Business.Helpers.PdfOkumaStratejileri;

// kişisel "sınav sonuç belgesi / karne" formatı, pdf çok sayfalı ve her sayfa bir öğrenciye ait, tablo satırı yok, etiketli alanlar var
// bu yüzden her sayfayı kendi başına bir öğrenci satırı gibi okuyoruz
public class KarneStratejisi : IPdfOkumaStratejisi
{
    private static readonly Regex AdSoyadDesen = new(@"^(?<ad>.+?)\s+DOĞRU\s+N\s*$", RegexOptions.Compiled);
    private static readonly Regex SinifDesen = new(@"^(?<sinif>\d+\s*/\s*\S+)\s*-\s*(?<ogrenciNo>\d+)\s*$", RegexOptions.Compiled);
    private static readonly Regex PuanDesen = new(@"\bP\s+(?<puan>\d+(?:\.\d+)?)\s*$", RegexOptions.Compiled);
    private static readonly Regex SiraDesen = new(@"Sıra:\s*(\d+)", RegexOptions.Compiled);
    private static readonly Regex DersAdiVeSayiBasligi = new(@"^Soru Sayısı Doğru Yanlış Boş Net(\s+Soru Sayısı Doğru Yanlış Boş Net)*$", RegexOptions.Compiled);
    private static readonly Regex DersBlokSayilari = new(@"(?<soru>\d+)\s+(?<dogru>\d+)\s+(?<yanlis>\d+)\s+(?<bos>\d+)\s+(?<net>-?\d+(?:\.\d+)?)", RegexOptions.Compiled);
    private static readonly Regex SinavAdiDesen = new(@"\d+\s*\.?\s*[Ss][İIıi][Nn][İIıi][Ff].*$", RegexOptions.Compiled);

    // ders adlarının sayfadaki fiziksel sırası okul raporlarındaki alışılagelmiş sırayla (türkçe, sosyal, din, ingilizce, matematik, fen) aynı değil
    // bu yüzden isme göre eşleştirip sistemin her yerde kullandığı kanonik sıraya çeviriyoruz, böylece pdf sütun sırası testlerle karışmaz
    private static readonly (string Kanonik, string[] Anahtarlar)[] DersKanonikSirasi =
    [
        ("TÜRKÇE", ["TÜRKÇE"]),
        ("SOSYAL", ["SOSYAL", "T.C", "İNK", "TARİH"]),
        ("DİN", ["DİN"]),
        ("İNGİLİZCE", ["İNGİLİZCE", "YABANCI"]),
        ("MATEMATİK", ["MATEMATİK"]),
        ("FEN", ["FEN"])
    ];

    public DenemePdfOkumaSonucu Dene(List<List<string>> sayfalar)
    {
        var hamSatirlar = new List<DenemePdfHamSatir>();
        string? sinavAdi = null;
        var dersSayisi = 0;

        foreach (var sayfa in sayfalar)
        {
            var hamSatir = SayfayiAyristir(sayfa, out var sayfaninDersSayisi);
            if (hamSatir is null)
            {
                continue;
            }

            hamSatirlar.Add(hamSatir);
            dersSayisi = Math.Max(dersSayisi, sayfaninDersSayisi);
            sinavAdi ??= SayfadaSinavAdiAra(sayfa);
        }

        return new DenemePdfOkumaSonucu { SinavAdi = sinavAdi, DersSayisi = dersSayisi, Satirlar = hamSatirlar };
    }

    private static DenemePdfHamSatir? SayfayiAyristir(List<string> sayfa, out int dersSayisi)
    {
        dersSayisi = 0;

        string? adSoyad = null;
        string? sinif = null;
        string? ogrenciNo = null;
        decimal? puan = null;
        var siralar = new List<int>();
        var dersSonuclari = new Dictionary<string, (int Dogru, int Yanlis)>();

        for (var i = 0; i < sayfa.Count; i++)
        {
            var satir = sayfa[i].Trim();

            var adEslesme = AdSoyadDesen.Match(satir);
            if (adEslesme.Success)
            {
                adSoyad = adEslesme.Groups["ad"].Value.Trim();
                continue;
            }

            var sinifEslesme = SinifDesen.Match(satir);
            if (sinifEslesme.Success)
            {
                sinif = sinifEslesme.Groups["sinif"].Value.Replace(" ", string.Empty);
                ogrenciNo = sinifEslesme.Groups["ogrenciNo"].Value;
                continue;
            }

            var puanEslesme = PuanDesen.Match(satir);
            if (puanEslesme.Success)
            {
                puan = decimal.Parse(puanEslesme.Groups["puan"].Value, CultureInfo.InvariantCulture);
                continue;
            }

            var siraEslesmeleri = SiraDesen.Matches(satir);
            if (siraEslesmeleri.Count == 5)
            {
                siralar.Clear();
                foreach (Match m in siraEslesmeleri)
                {
                    siralar.Add(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture));
                }

                continue;
            }

            // "ders adı1 ders adı2" satırından sonra "soru sayısı doğru yanlış boş net" başlığı, ondan sonra da gerçek sayılar geliyor
            if (i + 2 < sayfa.Count && DersAdiVeSayiBasligi.IsMatch(sayfa[i + 1].Trim()))
            {
                DersBlogunuIsle(satir, sayfa[i + 2].Trim(), dersSonuclari);
            }
        }

        if (adSoyad is null || dersSonuclari.Count == 0)
        {
            return null;
        }

        var kanonikDersSonuclari = new List<(int Dogru, int Yanlis)>();
        foreach (var ders in DersKanonikSirasi)
        {
            if (dersSonuclari.TryGetValue(ders.Kanonik, out var sonuc))
            {
                kanonikDersSonuclari.Add(sonuc);
            }
        }

        if (kanonikDersSonuclari.Count == 0)
        {
            return null;
        }

        dersSayisi = kanonikDersSonuclari.Count;

        // sıra satırı şube/kurum/ilçe/il/genel sırasıyla geliyor, şube bilgisi dto'da karşılık bulmadığı için kullanılmıyor
        var genelSira = siralar.Count == 5 ? siralar[4] : 0;
        var ilSira = siralar.Count == 5 ? siralar[3] : 0;
        var ilceSira = siralar.Count == 5 ? siralar[2] : 0;
        var kurumSira = siralar.Count == 5 ? siralar[1] : 0;

        return new DenemePdfHamSatir
        {
            OgrenciNo = ogrenciNo is null or "0" ? null : ogrenciNo,
            AdSoyadHam = adSoyad,
            SinifMetni = sinif ?? string.Empty,
            DersSonuclari = kanonikDersSonuclari,
            Puan = puan ?? 0,
            GenelSira = genelSira,
            IlSira = ilSira,
            IlceSira = ilceSira,
            KurumSira = kurumSira
        };
    }

    // bir satırda bir veya iki ders adı birden yan yana durabiliyor, aynı satırdaki sayı bloklarını da aynı sırayla eşleştiriyoruz
    private static void DersBlogunuIsle(string adSatiri, string sayiSatiri, Dictionary<string, (int Dogru, int Yanlis)> hedef)
    {
        var bulunanAdlar = new List<(string Kanonik, int Konum)>();
        foreach (var ders in DersKanonikSirasi)
        {
            foreach (var anahtar in ders.Anahtarlar)
            {
                var konum = adSatiri.IndexOf(anahtar, StringComparison.OrdinalIgnoreCase);
                if (konum >= 0)
                {
                    bulunanAdlar.Add((ders.Kanonik, konum));
                    break;
                }
            }
        }

        if (bulunanAdlar.Count == 0)
        {
            return;
        }

        bulunanAdlar.Sort((a, b) => a.Konum.CompareTo(b.Konum));

        var bloklar = DersBlokSayilari.Matches(sayiSatiri);
        for (var i = 0; i < bulunanAdlar.Count && i < bloklar.Count; i++)
        {
            var blok = bloklar[i];
            var dogru = int.Parse(blok.Groups["dogru"].Value, CultureInfo.InvariantCulture);
            var yanlis = int.Parse(blok.Groups["yanlis"].Value, CultureInfo.InvariantCulture);
            hedef[bulunanAdlar[i].Kanonik] = (dogru, yanlis);
        }
    }

    private static string? SayfadaSinavAdiAra(List<string> sayfa)
    {
        foreach (var satir in sayfa)
        {
            var eslesme = SinavAdiDesen.Match(satir.Trim());
            if (eslesme.Success)
            {
                return eslesme.Value.Trim();
            }
        }

        return null;
    }
}
