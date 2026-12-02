namespace Mentoliz.Business.Dto.Deneme;

public class DenemeSonucKaydetDTO
{
    public int Id { get; set; }

    public int DenemeId { get; set; }

    public int OgrenciId { get; set; }

    public string? Notlar { get; set; }

    public bool KatilmadiMi { get; set; }

    public decimal? Puan { get; set; }

    public int? GenelSira { get; set; }

    public int? IlSira { get; set; }

    public int? IlceSira { get; set; }

    public int? KurumSira { get; set; }

    public List<DenemeSonucDetayKaydetDTO> Detaylar { get; set; } = [];
}
