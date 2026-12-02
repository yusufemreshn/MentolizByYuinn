using System.Globalization;
using System.Text.RegularExpressions;

namespace Mentoliz.Business.Helpers.PdfOkumaStratejileri;

// bazı kurum raporlarında (örnek: "PUAN SIRALI LİSTE") hiç sınıf/şube ve öğrenci no sütunu yok, sadece sıra ve ad soyad var
// ondalık ayracı virgül, satırın sonunda da sınıf/kurum/ilçe/il/genel olmak üzere beş sıralama sütunu birlikte duruyor
public class SinifsizNetListesiStratejisi : IPdfOkumaStratejisi
{
    private static readonly Regex SatirDesen = new(
        @"^(?<no>\d+)\s+(?<ad>[A-ZÇĞİÖŞÜ][A-ZÇĞİÖŞÜ \*]+?)\s+(?<sayilar>[-\d,\s]+)$",
        RegexOptions.Compiled);

    private static readonly Regex SayiDesen = new(@"-?\d+(?:,\d+)?", RegexOptions.Compiled);

    // toplam d/y/n (3) + puan (1) + şube/kurum/ilçe/il/genel sırası (5)
    private const int SabitKisim = 9;

    public DenemePdfOkumaSonucu Dene(List<List<string>> sayfalar)
    {
        var satirlar = sayfalar.SelectMany(s => s).ToList();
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

        return new DenemePdfOkumaSonucu
        {
            SinavAdi = SinavAdisiniBul(satirlar),
            DersSayisi = dersSayisi,
            Satirlar = hamSatirlar
        };
    }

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
            if ((sayiAdedi - SabitKisim) % 3 != 0)
            {
                continue;
            }

            var dersSayisiAdayi = (sayiAdedi - SabitKisim) / 3;
            if (dersSayisiAdayi <= 0)
            {
                continue;
            }

            sayimlar[dersSayisiAdayi] = sayimlar.GetValueOrDefault(dersSayisiAdayi) + 1;
        }

        return sayimlar.Count == 0 ? 0 : sayimlar.OrderByDescending(kv => kv.Value).First().Key;
    }

    private static DenemePdfHamSatir? SatiriAyristir(string satir, int dersSayisi)
    {
        var eslesme = SatirDesen.Match(satir.Trim());
        if (!eslesme.Success)
        {
            return null;
        }

        var sayilar = SayiDesen.Matches(eslesme.Groups["sayilar"].Value)
            .Select(m => decimal.Parse(m.Value.Replace(',', '.'), CultureInfo.InvariantCulture))
            .ToList();

        if (sayilar.Count != (dersSayisi * 3) + SabitKisim)
        {
            return null;
        }

        var dersSonuclari = new List<(int Dogru, int Yanlis)>();
        for (var i = 0; i < dersSayisi; i++)
        {
            dersSonuclari.Add(((int)sayilar[i * 3], (int)sayilar[(i * 3) + 1]));
        }

        var puanIndex = (dersSayisi * 3) + 3;
        var siraBaslangic = sayilar.Count - 5;

        return new DenemePdfHamSatir
        {
            // bu formatta öğrenci no ve sınıf bilgisi hiç gelmiyor, eşleştirme sırasında sadece ad soyada bakılacak
            OgrenciNo = null,
            AdSoyadHam = eslesme.Groups["ad"].Value.Trim(),
            SinifMetni = string.Empty,
            DersSonuclari = dersSonuclari,
            Puan = sayilar[puanIndex],
            // sırayla şube (kullanmıyoruz), kurum, ilçe, il, genel geliyor
            KurumSira = (int)sayilar[siraBaslangic + 1],
            IlceSira = (int)sayilar[siraBaslangic + 2],
            IlSira = (int)sayilar[siraBaslangic + 3],
            GenelSira = (int)sayilar[siraBaslangic + 4]
        };
    }

    private static string? SinavAdisiniBul(List<string> satirlar)
    {
        foreach (var satir in satirlar)
        {
            var temiz = satir.Trim();
            if (SatirDesen.IsMatch(temiz))
            {
                continue;
            }

            var eslesme = Regex.Match(temiz, @"\d+\s*\.?\s*[Ss][İIıi][Nn][İIıi][Ff].*$");
            if (eslesme.Success)
            {
                return eslesme.Value.Trim();
            }
        }

        return null;
    }
}
