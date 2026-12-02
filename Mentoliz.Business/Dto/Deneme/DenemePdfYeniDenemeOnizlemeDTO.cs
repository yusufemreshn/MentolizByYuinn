namespace Mentoliz.Business.Dto.Deneme;

// pdf'ten doğrudan yeni deneme oluşturma akışında önizleme, deneme henüz veritabanında yok
public class DenemePdfYeniDenemeOnizlemeDTO
{
    // pdf'te bulunabilirse sınav adı önerisi, bulunamazsa boş kalıp öğretmen kendisi yazıyor
    public string? SinavAdiOnerisi { get; set; }

    public int DersSayisi { get; set; }

    // ders sayısı test sayısıyla eşleşen sınav türleri, tek aday varsa formda otomatik seçiliyor
    public List<int> UyusanSinavTuruIdleri { get; set; } = [];

    public List<string> Uyarilar { get; set; } = [];

    public List<DenemePdfSatiriDTO> Satirlar { get; set; } = [];
}
