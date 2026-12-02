using Mentoliz.Business.Helpers;
using Mentoliz.Business.Dto.Deneme;

namespace Mentoliz.Business.Abstract;

public interface IDenemeServisi
{
    Task<List<DenemeDTO>> ListeleAsync();

    Task<DenemeDTO?> TekGetirAsync(int id);

    // düzenleme formunu doldurmak için
    Task<DenemeKaydetDTO?> DuzenlemeIcinGetirAsync(int id);

    Task<IslemSonucu<DenemeDTO>> EkleAsync(DenemeKaydetDTO dto);

    Task<IslemSonucu<DenemeDTO>> GuncelleAsync(DenemeKaydetDTO dto);

    Task<IslemSonucu> SilAsync(int id);

    Task<List<DenemeSonucDTO>> SonuclariListeleAsync(int denemeId);

    Task<DenemeSonucDTO?> SonucGetirAsync(int id);

    // id sıfırsa yeni sonuç, doluysa mevcut sonucun güncellenmesi olarak çalışıyor
    Task<IslemSonucu<DenemeSonucDTO>> SonucKaydetAsync(DenemeSonucKaydetDTO dto);

    Task<IslemSonucu> SonucSilAsync(int id);

    // toplu sonuç girişi ızgarasını doldurmak için, sınıftaki her öğrenci için var olan sonucu veya boş şablonu hazırlar
    Task<List<DenemeSonucSatiriDTO>> SonucGirisiSatirlariniHazirlaAsync(int denemeId, int sinifId);

    // önceki denemeden doldurma düğmesi için, aynı sınav türünden daha önceki en güncel denemedeki sonuçlar
    Task<List<OgrenciOncekiSonucDTO>> OncekiDenemeSonuclariniGetirAsync(int denemeId, int sinifId);

    // ana sayfa istatistiği için, bu hafta içinde sisteme kaydedilmiş deneme sayısı
    Task<int> BuHaftaGirilenSayisiniHesaplaAsync();

    // kurumdan gelen pdf raporunu okuyup sınıf/öğrenci eşleştirmesi yapılmış önizleme satırlarını hazırlar, henüz kaydetmez
    Task<DenemePdfOnizlemeDTO> PdfOnizlemeHazirlaAsync(int denemeId, Stream pdfDosyasi);

    // önizlemede onaylanan satırları kaydeder, eşleşmeyen öğrencileri otomatik oluşturur
    Task<IslemSonucu> PdfSatirlariniKaydetAsync(int denemeId, List<DenemePdfSatiriDTO> satirlar);

    // deneme henüz yokken doğrudan pdf'ten oluşturma akışı için, sınav adını ve ders sayısını da pdf'ten çıkarmaya çalışır
    Task<DenemePdfYeniDenemeOnizlemeDTO> PdfIleYeniDenemeOnizlemeHazirlaAsync(Stream pdfDosyasi);
}
