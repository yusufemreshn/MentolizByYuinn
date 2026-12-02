namespace Mentoliz.Business.Dto.Deneme;

// pdf önizleme ızgarasında bir satır, öğretmen kaydetmeden önce burada düzeltme yapabiliyor
public class DenemePdfSatiriDTO
{
    public bool AtlaMi { get; set; }

    public string? OgrenciNo { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string Soyad { get; set; } = string.Empty;

    // kurum pdf'inde yazan ham sınıf/şube metni, sadece bilgi amaçlı gösteriliyor
    public string OkunanSinifMetni { get; set; } = string.Empty;

    public int? EslesenSinifId { get; set; }

    public int? EslesenOgrenciId { get; set; }

    public bool YeniOgrenciMi { get; set; }

    // bu öğrenci için aynı denemede zaten bir sonuç varsa güncelleme yapılsın diye id'si burada taşınıyor, yoksa sıfır
    public int SonucId { get; set; }

    public List<DenemePdfDersDetayiDTO> Detaylar { get; set; } = [];

    public decimal? Puan { get; set; }

    public int? GenelSira { get; set; }

    public int? IlSira { get; set; }

    public int? IlceSira { get; set; }

    public int? KurumSira { get; set; }
}
