using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using Mentoliz.Business.Helpers.PdfOkumaStratejileri;

namespace Mentoliz.Business.Helpers;

// dış kurumların verdiği öğrenci listesi pdf'ini satır satır metne çevirip öğrenci sonuç satırlarını ayıklıyor, veritabanına hiç dokunmuyor
// kurumlar birbirinden farklı formatlarda rapor veriyor, her format kendi stratejisinde, yeni bir format geldiğinde buraya yeni bir strateji eklemek yeterli
public static class DenemeSonucPdfOkuyucu
{
    private static readonly List<IPdfOkumaStratejisi> Stratejiler =
    [
        new OgrenciListesiStratejisi(),
        new OkulNetListesiStratejisi(),
        new SinifsizNetListesiStratejisi(),
        new KarneStratejisi()
    ];

    public static DenemePdfOkumaSonucu Oku(Stream pdfDosyasi)
    {
        var sayfalar = SayfalariMetneCevir(pdfDosyasi);

        foreach (var strateji in Stratejiler)
        {
            var sonuc = strateji.Dene(sayfalar);
            if (sonuc.Satirlar.Count > 0)
            {
                return sonuc;
            }
        }

        // hiçbir strateji tutmadı, boş dönüyoruz ki çağıran taraf zaten bildiği "okunabilir satır bulunamadı" uyarısını göstersin
        return new DenemePdfOkumaSonucu();
    }

    // pdfpig kelimeleri tek tek konumuyla veriyor, aynı satırdaki kelimeleri y koordinatına göre gruplayıp soldan sağa diziyoruz
    // sayfa sayfa döndürüyoruz çünkü karne gibi formatlarda her sayfa bir öğrenciye denk geliyor, sayfa sınırını kaybedersek o formatı okuyamayız
    private static List<List<string>> SayfalariMetneCevir(Stream pdfDosyasi)
    {
        using var belge = PdfDocument.Open(pdfDosyasi);
        var sayfalar = new List<List<string>>();

        foreach (var sayfa in belge.GetPages())
        {
            var gruplar = new List<List<Word>>();

            // aynı satırdaki kelimeler tam aynı y koordinatında olmayabiliyor, birkaç birimlik farkı tolere ediyoruz
            foreach (var kelime in sayfa.GetWords())
            {
                var grup = gruplar.FirstOrDefault(g => Math.Abs(g[0].BoundingBox.Bottom - kelime.BoundingBox.Bottom) < 3);
                if (grup is null)
                {
                    grup = [];
                    gruplar.Add(grup);
                }

                grup.Add(kelime);
            }

            var satirlar = gruplar
                .OrderByDescending(g => g[0].BoundingBox.Bottom)
                .Select(g => string.Join(" ", g.OrderBy(k => k.BoundingBox.Left).Select(k => k.Text)))
                .ToList();

            sayfalar.Add(satirlar);
        }

        return sayfalar;
    }
}

// pdf'ten okunan tüm sonuç: kaç ders olduğu, bulunabilirse sınav adı önerisi, öğrenci satırları
public class DenemePdfOkumaSonucu
{
    public string? SinavAdi { get; set; }

    public int DersSayisi { get; set; }

    public List<DenemePdfHamSatir> Satirlar { get; set; } = [];
}

// pdf'ten okunan tek bir öğrenci satırı, henüz veritabanıyla eşleştirilmemiş ham veri
public class DenemePdfHamSatir
{
    public string? OgrenciNo { get; set; }

    public string AdSoyadHam { get; set; } = string.Empty;

    public string SinifMetni { get; set; } = string.Empty;

    public List<(int Dogru, int Yanlis)> DersSonuclari { get; set; } = [];

    public decimal Puan { get; set; }

    public int GenelSira { get; set; }

    public int IlSira { get; set; }

    public int IlceSira { get; set; }

    public int KurumSira { get; set; }
}
