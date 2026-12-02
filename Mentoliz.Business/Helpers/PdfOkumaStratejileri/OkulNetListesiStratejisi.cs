using System.Globalization;
using System.Text.RegularExpressions;

namespace Mentoliz.Business.Helpers.PdfOkumaStratejileri;

// "OKUL NET LİSTESİ" ve sınıf bazlı "... SINIFI NET LİSTESİ" formatı, ondalık ayracı virgül, sınıf "7-A" şeklinde yazılıyor
// bu formatta genel sırası satırın hemen üstünde kendi başına ayrı bir satırda duruyor, satırın sonunda da sadece sınıf/okul/ilçe/il sırası var
public class OkulNetListesiStratejisi : IPdfOkumaStratejisi
{
    private static readonly Regex SatirDesen = new(
        @"^(?<no>\d+)\s+(?<ogrenciNo>\S+)\s+(?<ad>.+?)(?<sinif>\d+-[A-ZÇĞİÖŞÜ0-9]+)\s+(?<sayilar>[-\d,\s]+)$",
        RegexOptions.Compiled);

    private static readonly Regex SayiDesen = new(@"-?\d+(?:,\d+)?", RegexOptions.Compiled);

    // genel sırası bu satırın tek başına durduğu yerden geliyor
    private static readonly Regex TekSayiSatiriDesen = new(@"^\d+$", RegexOptions.Compiled);

    public DenemePdfOkumaSonucu Dene(List<List<string>> sayfalar)
    {
        var satirlar = sayfalar.SelectMany(s => s).ToList();
        var dersSayisi = DersSayisiniTahminEt(satirlar);

        var hamSatirlar = new List<DenemePdfHamSatir>();
        var eklenenSatirlar = new HashSet<string>();

        if (dersSayisi > 0)
        {
            for (var i = 0; i < satirlar.Count; i++)
            {
                var satirMetni = satirlar[i].Trim();
                var eslesme = SatirDesen.Match(satirMetni);
                if (!eslesme.Success)
                {
                    continue;
                }

                var oncekiSatir = i > 0 ? satirlar[i - 1].Trim() : string.Empty;
                var genelSiraMetni = TekSayiSatiriDesen.IsMatch(oncekiSatir) ? oncekiSatir : null;

                var hamSatir = SatiriAyristir(eslesme, dersSayisi, genelSiraMetni);
                if (hamSatir is not null)
                {
                    // aynı öğrenci "OKUL NET LİSTESİ" sayfasından sonra sınıf bazlı sayfalarda tekrar geçiyor, oradaki sıra numarası yeniden başladığı için satır metni farklı olabiliyor, ad ve puana göre tekilleştiriyoruz
                    var tekillikAnahtari = $"{hamSatir.AdSoyadHam}|{hamSatir.Puan}";
                    if (!eklenenSatirlar.Add(tekillikAnahtari))
                    {
                        continue;
                    }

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

    // bu formatta sabit kısım hep sekiz, toplam d/y/n (3) + puan (1) + snf/okul/ilçe/il sırası (4), genel sırası ayrı satırdan geliyor
    private const int SabitKisim = 8;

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

    private static DenemePdfHamSatir? SatiriAyristir(Match eslesme, int dersSayisi, string? genelSiraMetni)
    {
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
        var siraBaslangic = sayilar.Count - 4;
        var ogrenciNoMetni = eslesme.Groups["ogrenciNo"].Value.Trim();

        return new DenemePdfHamSatir
        {
            OgrenciNo = ogrenciNoMetni == "0" ? null : ogrenciNoMetni,
            AdSoyadHam = eslesme.Groups["ad"].Value.Trim(),
            SinifMetni = eslesme.Groups["sinif"].Value,
            DersSonuclari = dersSonuclari,
            Puan = sayilar[puanIndex],
            // sırayla snf (kullanmıyoruz), okul, ilçe, il geliyor, genel sırası ise bir üst satırdaki tek sayıdan
            KurumSira = (int)sayilar[siraBaslangic + 1],
            IlceSira = (int)sayilar[siraBaslangic + 2],
            IlSira = (int)sayilar[siraBaslangic + 3],
            GenelSira = genelSiraMetni is not null && int.TryParse(genelSiraMetni, out var genelSira) ? genelSira : 0
        };
    }

    // kurum adıyla sınav adı arasında net bir ayraç yok, bu yüzden sınav adını "sınıf" kelimesinin geçtiği yerden satırın sonuna kadar alıyoruz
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
