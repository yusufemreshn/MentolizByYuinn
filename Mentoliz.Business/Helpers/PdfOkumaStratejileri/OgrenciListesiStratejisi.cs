using System.Globalization;
using System.Text.RegularExpressions;

namespace Mentoliz.Business.Helpers.PdfOkumaStratejileri;

// bizim en eski ve en yaygın gördüğümüz kurum formatı, "ÖĞRENCİ LİSTESİ" veya "SONUÇLAR" başlıklı tek sayfalık tablo, ondalık ayracı nokta, sınıf "7 / A" şeklinde yazılıyor
public class OgrenciListesiStratejisi : IPdfOkumaStratejisi
{
    // sıra no, "öğrenci no - ad soyad", sınıf/şube, sonra sayılar şeklinde ilerliyor, sütun başlıklarıyla değil konumla ayrıştırıyoruz
    // sayılar grubuna % işaretini de ekledik çünkü bazı listelerde puanın yanında yüzdelik dilim sütunu "%5.03" şeklinde araya giriyor
    private static readonly Regex SatirDesen = new(
        @"^(?<no>\d+)\s+(?<ogrenciNo>\S+)\s*-\s*(?<ad>.+?)\s+(?<sinif>\d+\s*/\s*\S+)\s+(?<sayilar>[-\d.%\s]+)$",
        RegexOptions.Compiled);

    private static readonly Regex SayiDesen = new(@"-?\d+(?:\.\d+)?", RegexOptions.Compiled);

    // sınav adı satırı dört adet tam sayıyla (genel/il/ilçe/kurum katılım) bitiyor, bu imzayla o satırı diğerlerinden ayırt ediyoruz
    private static readonly Regex KatilimSatiriDesen = new(@"^(?<bilgi>.+?)\s+(?<genel>\d+)\s+(?<il>\d+)\s+(?<ilce>\d+)\s+(?<kurum>\d+)$", RegexOptions.Compiled);

    public DenemePdfOkumaSonucu Dene(List<List<string>> sayfalar)
    {
        var satirlar = sayfalar.SelectMany(s => s).ToList();

        var sinavAdi = SinavAdisiniBul(satirlar);
        var dersSayisi = DersSayisiniTahminEt(satirlar);

        var hamSatirlar = new List<DenemePdfHamSatir>();
        if (dersSayisi > 0)
        {
            foreach (var satirMetni in satirlar)
            {
                var hamSatir = SatiriAyristir(satirMetni, dersSayisi);
                if (hamSatir is not null)
                {
                    hamSatirlar.Add(hamSatir);
                }
            }
        }

        return new DenemePdfOkumaSonucu { SinavAdi = sinavAdi, DersSayisi = dersSayisi, Satirlar = hamSatirlar };
    }

    // her satırdaki sayı adedi dersSayisi*3+8 ya da yüzde sütunu varsa dersSayisi*3+9 formülüne uyuyor, en çok satırda hangi dersSayisi değeri tutarlı çıkıyorsa onu seçiyoruz
    private static int DersSayisiniTahminEt(List<string> satirlar)
    {
        var sayimlar = new Dictionary<int, int>();

        foreach (var satir in satirlar)
        {
            var eslesme = SatirDesen.Match(satir.Trim());
            if (!eslesme.Success)
            {
                continue;
            }

            var sayiAdedi = SayiDesen.Matches(eslesme.Groups["sayilar"].Value).Count;

            // yüzde sütunu olan olmayan iki ihtimali de birlikte deniyoruz
            foreach (var sabitKisim in StabitKisimlar)
            {
                if ((sayiAdedi - sabitKisim) % 3 != 0)
                {
                    continue;
                }

                var dersSayisiAdayi = (sayiAdedi - sabitKisim) / 3;
                if (dersSayisiAdayi <= 0)
                {
                    continue;
                }

                sayimlar[dersSayisiAdayi] = sayimlar.GetValueOrDefault(dersSayisiAdayi) + 1;
            }
        }

        return sayimlar.Count == 0 ? 0 : sayimlar.OrderByDescending(kv => kv.Value).First().Key;
    }

    // toplam d/y/n (3) + puan (1) + sıra (4) sabit, yüzde sütunu varsa buna bir sayı daha ekleniyor
    private static readonly int[] StabitKisimlar = [8, 9];

    // "il ilçe kurum sınav adı katılımlar" başlığının hemen altındaki bilgi satırını dört katılım sayısına bakarak buluyoruz, sınav adı o satırın son sözcük öbeği oluyor
    private static string? SinavAdisiniBul(List<string> satirlar)
    {
        foreach (var satir in satirlar)
        {
            var eslesme = KatilimSatiriDesen.Match(satir.Trim());
            if (!eslesme.Success)
            {
                continue;
            }

            // satır no ile başlayan öğrenci satırlarını (aynı dört sayı deseni sondaki sıralama sütunlarında da var) burada eleyerek yanlış eşleşmeyi önlüyoruz
            if (SatirDesen.IsMatch(satir.Trim()))
            {
                continue;
            }

            var bilgi = eslesme.Groups["bilgi"].Value.Trim();

            // bilgi kısmı "il ilçe kurum sınav adı" şeklinde, sınav adı genelde kurumdan sonra geliyor ve içinde bir yıl (dört haneli sayı) barındırıyor
            var yilEslesmesi = Regex.Match(bilgi, @"\d{4}\s*$");
            if (!yilEslesmesi.Success)
            {
                continue;
            }

            // sınav adının başlangıcını, yıldan geriye doğru "sınıf" veya "deneme" gibi tipik kelimelerle yakalamaya çalışıyoruz
            var sinavAdiEslesmesi = Regex.Match(bilgi, @"(\d+\s*\.?\s*[Ss]ınıf.*\d{4}|[^\s]+\s+\d{4})\s*$");
            if (sinavAdiEslesmesi.Success)
            {
                return sinavAdiEslesmesi.Value.Trim();
            }
        }

        return null;
    }

    private static DenemePdfHamSatir? SatiriAyristir(string satir, int dersSayisi)
    {
        var eslesme = SatirDesen.Match(satir.Trim());
        if (!eslesme.Success)
        {
            return null;
        }

        var sayilar = SayiDesen.Matches(eslesme.Groups["sayilar"].Value)
            .Select(m => decimal.Parse(m.Value, CultureInfo.InvariantCulture))
            .ToList();

        // yüzde sütunu olsa da olmasa da puan hep aynı yerde, sıralamalar da hep sondaki dört sayı, aradaki yüzde değerini hiç kullanmıyoruz
        if (sayilar.Count != (dersSayisi * 3) + 8 && sayilar.Count != (dersSayisi * 3) + 9)
        {
            return null;
        }

        var dersSonuclari = new List<(int Dogru, int Yanlis)>();
        for (var i = 0; i < dersSayisi; i++)
        {
            dersSonuclari.Add(((int)sayilar[i * 3], (int)sayilar[(i * 3) + 1]));
        }

        var puanIndex = (dersSayisi * 3) + 3;
        var siraBaslangic = sayilar.Count - 4;
        var ogrenciNoMetni = eslesme.Groups["ogrenciNo"].Value.Trim();

        return new DenemePdfHamSatir
        {
            OgrenciNo = ogrenciNoMetni == "0" ? null : ogrenciNoMetni,
            AdSoyadHam = eslesme.Groups["ad"].Value.Trim(),
            SinifMetni = eslesme.Groups["sinif"].Value.Replace(" ", string.Empty),
            DersSonuclari = dersSonuclari,
            Puan = sayilar[puanIndex],
            GenelSira = (int)sayilar[siraBaslangic],
            IlSira = (int)sayilar[siraBaslangic + 1],
            IlceSira = (int)sayilar[siraBaslangic + 2],
            KurumSira = (int)sayilar[siraBaslangic + 3]
        };
    }
}
