using System.Globalization;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Mentoliz.Business.Abstract;
using Mentoliz.Business.Helpers;
using Mentoliz.Business.Mapping;
using Mentoliz.DataAccess.Repositories;
using Mentoliz.Business.Dto.Deneme;
using Mentoliz.Business.Dto.Ogrenci;
using Mentoliz.Entities;
using Mentoliz.Entities.Enums;

namespace Mentoliz.Business.Concrete;

public class DenemeServisi : IDenemeServisi
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IOgrenciServisi _ogrenciServisi;
    private readonly IValidator<DenemeKaydetDTO> _denemeDogrulayici;
    private readonly IValidator<DenemeSonucKaydetDTO> _sonucDogrulayici;

    public DenemeServisi(
        IUnitOfWork unitOfWork,
        IOgrenciServisi ogrenciServisi,
        IValidator<DenemeKaydetDTO> denemeDogrulayici,
        IValidator<DenemeSonucKaydetDTO> sonucDogrulayici)
    {
        _unitOfWork = unitOfWork;
        _ogrenciServisi = ogrenciServisi;
        _denemeDogrulayici = denemeDogrulayici;
        _sonucDogrulayici = sonucDogrulayici;
    }

    public async Task<List<DenemeDTO>> ListeleAsync()
    {
        var depo = _unitOfWork.RepositoryGetir<Deneme>();

        var denemeler = await depo.Sorgu
            .Include(d => d.SinavTuru)
            .Include(d => d.Sonuclar)
            .OrderByDescending(d => d.Tarih)
            .ToListAsync();

        return denemeler.Select(d => d.Dto()).ToList();
    }

    public async Task<DenemeDTO?> TekGetirAsync(int id)
    {
        var depo = _unitOfWork.RepositoryGetir<Deneme>();

        var deneme = await depo.Sorgu
            .Include(d => d.SinavTuru)
            .Include(d => d.Sonuclar)
            .FirstOrDefaultAsync(d => d.Id == id);

        return deneme?.Dto();
    }

    public async Task<DenemeKaydetDTO?> DuzenlemeIcinGetirAsync(int id)
    {
        var depo = _unitOfWork.RepositoryGetir<Deneme>();
        var deneme = await depo.TekGetirAsync(id);

        return deneme?.KaydetDto();
    }

    public async Task<IslemSonucu<DenemeDTO>> EkleAsync(DenemeKaydetDTO dto)
    {
        var dogrulamaSonucu = await _denemeDogrulayici.ValidateAsync(dto);
        if (!dogrulamaSonucu.IsValid)
        {
            return IslemSonucu<DenemeDTO>.Basarisiz(dogrulamaSonucu.Errors.Select(h => h.ErrorMessage));
        }

        var depo = _unitOfWork.RepositoryGetir<Deneme>();
        var deneme = dto.Entity();

        await depo.EkleAsync(deneme);
        await _unitOfWork.KaydetAsync();

        return IslemSonucu<DenemeDTO>.Basar(deneme.Dto());
    }

    public async Task<IslemSonucu<DenemeDTO>> GuncelleAsync(DenemeKaydetDTO dto)
    {
        var dogrulamaSonucu = await _denemeDogrulayici.ValidateAsync(dto);
        if (!dogrulamaSonucu.IsValid)
        {
            return IslemSonucu<DenemeDTO>.Basarisiz(dogrulamaSonucu.Errors.Select(h => h.ErrorMessage));
        }

        var depo = _unitOfWork.RepositoryGetir<Deneme>();
        var mevcutDeneme = await depo.TekGetirAsync(dto.Id);
        if (mevcutDeneme is null)
        {
            return IslemSonucu<DenemeDTO>.Basarisiz("Güncellenecek deneme bulunamadı.");
        }

        dto.Uygula(mevcutDeneme);
        await _unitOfWork.KaydetAsync();

        return IslemSonucu<DenemeDTO>.Basar(mevcutDeneme.Dto());
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var depo = _unitOfWork.RepositoryGetir<Deneme>();
        var deneme = await depo.TekGetirAsync(id);
        if (deneme is null)
        {
            return IslemSonucu.Basarisiz("Silinecek deneme bulunamadı.");
        }

        depo.SilmeyeIsaretle(deneme);
        await _unitOfWork.KaydetAsync();

        return IslemSonucu.Basar();
    }

    public async Task<List<DenemeSonucDTO>> SonuclariListeleAsync(int denemeId)
    {
        var depo = _unitOfWork.RepositoryGetir<DenemeSonuc>();

        var sonuclar = await depo.Sorgu
            .Where(s => s.DenemeId == denemeId)
            .Include(s => s.Ogrenci)
            .Include(s => s.Detaylar).ThenInclude(d => d.SinavTuruTest).ThenInclude(t => t.Ders)
            .ToListAsync();

        return sonuclar.Select(s => s.Dto()).ToList();
    }

    public async Task<DenemeSonucDTO?> SonucGetirAsync(int id)
    {
        var depo = _unitOfWork.RepositoryGetir<DenemeSonuc>();

        var sonuc = await depo.Sorgu
            .Include(s => s.Ogrenci)
            .Include(s => s.Detaylar).ThenInclude(d => d.SinavTuruTest).ThenInclude(t => t.Ders)
            .FirstOrDefaultAsync(s => s.Id == id);

        return sonuc?.Dto();
    }

    public async Task<IslemSonucu<DenemeSonucDTO>> SonucKaydetAsync(DenemeSonucKaydetDTO dto)
    {
        var dogrulamaSonucu = await _sonucDogrulayici.ValidateAsync(dto);
        if (!dogrulamaSonucu.IsValid)
        {
            return IslemSonucu<DenemeSonucDTO>.Basarisiz(dogrulamaSonucu.Errors.Select(h => h.ErrorMessage));
        }

        var depo = _unitOfWork.RepositoryGetir<DenemeSonuc>();

        DenemeSonuc sonuc;
        if (dto.Id == 0)
        {
            sonuc = dto.Entity();
            foreach (var detayDto in dto.Detaylar)
            {
                sonuc.Detaylar.Add(detayDto.Entity());
            }

            await depo.EkleAsync(sonuc);
        }
        else
        {
            var mevcutSonuc = await depo.Sorgu
                .Include(s => s.Detaylar)
                .FirstOrDefaultAsync(s => s.Id == dto.Id);

            if (mevcutSonuc is null)
            {
                return IslemSonucu<DenemeSonucDTO>.Basarisiz("Güncellenecek deneme sonucu bulunamadı.");
            }

            dto.Uygula(mevcutSonuc);
            DetaylariEslestir(dto.Detaylar, mevcutSonuc);
            sonuc = mevcutSonuc;
        }

        await _unitOfWork.KaydetAsync();

        return IslemSonucu<DenemeSonucDTO>.Basar(sonuc.Dto());
    }

    public async Task<IslemSonucu> SonucSilAsync(int id)
    {
        var depo = _unitOfWork.RepositoryGetir<DenemeSonuc>();
        var sonuc = await depo.TekGetirAsync(id);
        if (sonuc is null)
        {
            return IslemSonucu.Basarisiz("Silinecek deneme sonucu bulunamadı.");
        }

        depo.SilmeyeIsaretle(sonuc);
        await _unitOfWork.KaydetAsync();

        return IslemSonucu.Basar();
    }

    public async Task<List<DenemeSonucSatiriDTO>> SonucGirisiSatirlariniHazirlaAsync(int denemeId, int sinifId)
    {
        var denemeDepo = _unitOfWork.RepositoryGetir<Deneme>();
        var deneme = await denemeDepo.Sorgu
            .Include(d => d.SinavTuru).ThenInclude(s => s.Testler)
            .FirstOrDefaultAsync(d => d.Id == denemeId);

        if (deneme is null)
        {
            return [];
        }

        var ogrenciDepo = _unitOfWork.RepositoryGetir<Ogrenci>();
        var ogrenciler = await ogrenciDepo.ListeleAsync(o => o.SinifId == sinifId && o.AktifMi);

        var sonucDepo = _unitOfWork.RepositoryGetir<DenemeSonuc>();
        var mevcutSonuclar = await sonucDepo.Sorgu
            .Where(s => s.DenemeId == denemeId)
            .Include(s => s.Detaylar)
            .ToListAsync();

        var satirlar = new List<DenemeSonucSatiriDTO>();
        foreach (var ogrenci in ogrenciler.OrderBy(o => o.Ad).ThenBy(o => o.Soyad))
        {
            var mevcutSonuc = mevcutSonuclar.FirstOrDefault(s => s.OgrenciId == ogrenci.Id);

            var sonucDto = mevcutSonuc is not null
                ? mevcutSonuc.KaydetDto()
                : new DenemeSonucKaydetDTO
                {
                    DenemeId = denemeId,
                    OgrenciId = ogrenci.Id,
                    Detaylar = deneme.SinavTuru.Testler
                        .OrderBy(t => t.Sira)
                        .Select(t => new DenemeSonucDetayKaydetDTO { SinavTuruTestId = t.Id })
                        .ToList()
                };

            satirlar.Add(new DenemeSonucSatiriDTO
            {
                OgrenciId = ogrenci.Id,
                OgrenciAdSoyad = $"{ogrenci.Ad} {ogrenci.Soyad}",
                Sonuc = sonucDto
            });
        }

        return satirlar;
    }

    public async Task<List<OgrenciOncekiSonucDTO>> OncekiDenemeSonuclariniGetirAsync(int denemeId, int sinifId)
    {
        var denemeDepo = _unitOfWork.RepositoryGetir<Deneme>();
        var deneme = await denemeDepo.TekGetirAsync(denemeId);
        if (deneme is null)
        {
            return [];
        }

        var ogrenciDepo = _unitOfWork.RepositoryGetir<Ogrenci>();
        var ogrenciIdleri = (await ogrenciDepo.ListeleAsync(o => o.SinifId == sinifId && o.AktifMi))
            .Select(o => o.Id)
            .ToHashSet();

        // sınav türü testleri denemeler arasında paylaşıldığı için sinavturutestid eşleşmesi ders eşleşmesiyle aynı işi görüyor
        var sonucDepo = _unitOfWork.RepositoryGetir<DenemeSonuc>();
        var oncekiSonuclar = await sonucDepo.Sorgu
            .Where(s => s.Deneme.SinavTuruId == deneme.SinavTuruId && s.Deneme.Tarih < deneme.Tarih && !s.KatilmadiMi && ogrenciIdleri.Contains(s.OgrenciId))
            .Include(s => s.Detaylar)
            .OrderByDescending(s => s.Deneme.Tarih)
            .ToListAsync();

        var sonuc = new List<OgrenciOncekiSonucDTO>();
        foreach (var ogrenciId in ogrenciIdleri)
        {
            // sıralama tarihe göre azalan olduğu için bir öğrenci için bulunan ilk kayıt onun en güncel önceki sonucu oluyor
            var enSonOncekiSonuc = oncekiSonuclar.FirstOrDefault(s => s.OgrenciId == ogrenciId);
            if (enSonOncekiSonuc is null)
            {
                continue;
            }

            sonuc.Add(new OgrenciOncekiSonucDTO
            {
                OgrenciId = ogrenciId,
                Detaylar = enSonOncekiSonuc.Detaylar
                    .Select(d => new DenemeSonucDetayKaydetDTO { SinavTuruTestId = d.SinavTuruTestId, Dogru = d.Dogru, Yanlis = d.Yanlis, Bos = d.Bos })
                    .ToList()
            });
        }

        return sonuc;
    }

    public async Task<int> BuHaftaGirilenSayisiniHesaplaAsync()
    {
        var depo = _unitOfWork.RepositoryGetir<Deneme>();
        var haftaBaslangici = HaftaYardimcisi.HaftaBaslangici(DateTime.Today);
        var haftaBitisi = HaftaYardimcisi.HaftaBitisi(haftaBaslangici);

        return await depo.Sorgu.CountAsync(d => d.OlusturmaTarihi >= haftaBaslangici && d.OlusturmaTarihi < haftaBitisi);
    }

    public async Task<DenemePdfOnizlemeDTO> PdfOnizlemeHazirlaAsync(int denemeId, Stream pdfDosyasi)
    {
        var denemeDepo = _unitOfWork.RepositoryGetir<Deneme>();
        var deneme = await denemeDepo.Sorgu
            .Include(d => d.SinavTuru).ThenInclude(s => s.Testler)
            .FirstOrDefaultAsync(d => d.Id == denemeId);

        if (deneme is null)
        {
            return new DenemePdfOnizlemeDTO { Uyarilar = ["Deneme bulunamadı."] };
        }

        var testSayisi = deneme.SinavTuru.Testler.Count;
        if (testSayisi == 0)
        {
            return new DenemePdfOnizlemeDTO { Uyarilar = ["Seçili sınav türünde hiç test tanımlı değil, önce sınav türüne ders ekleyin."] };
        }

        var okumaSonucu = DenemeSonucPdfOkuyucu.Oku(pdfDosyasi);

        var uyarilar = new List<string>();
        if (okumaSonucu.Satirlar.Count == 0)
        {
            uyarilar.Add("PDF içinde okunabilir öğrenci satırı bulunamadı. Dosyanın bu kurumun standart rapor formatında olduğundan emin olun.");
            return new DenemePdfOnizlemeDTO { Uyarilar = uyarilar };
        }

        if (okumaSonucu.DersSayisi != testSayisi)
        {
            uyarilar.Add($"PDF'te {okumaSonucu.DersSayisi} derslik bir sonuç listesi okundu ama seçili sınav türünde {testSayisi} test tanımlı, bu yüzden sonuçlar eşleştirilemedi. Doğru sınav türünü seçtiğinizden emin olun ya da \"PDF'ten Yeni Deneme Oluştur\" seçeneğini kullanın.");
            return new DenemePdfOnizlemeDTO { Uyarilar = uyarilar };
        }

        var satirlar = await PdfSatirlariniEslestirAsync(denemeId, okumaSonucu.Satirlar);

        return new DenemePdfOnizlemeDTO { Uyarilar = uyarilar, Satirlar = satirlar };
    }

    public async Task<DenemePdfYeniDenemeOnizlemeDTO> PdfIleYeniDenemeOnizlemeHazirlaAsync(Stream pdfDosyasi)
    {
        var okumaSonucu = DenemeSonucPdfOkuyucu.Oku(pdfDosyasi);

        var uyarilar = new List<string>();
        if (okumaSonucu.Satirlar.Count == 0)
        {
            uyarilar.Add("PDF içinde okunabilir öğrenci satırı bulunamadı. Dosyanın bu kurumun standart rapor formatında olduğundan emin olun.");
            return new DenemePdfYeniDenemeOnizlemeDTO { Uyarilar = uyarilar };
        }

        var sinavTurleri = await _unitOfWork.RepositoryGetir<SinavTuru>().Sorgu
            .Include(s => s.Testler)
            .Where(s => s.AktifMi)
            .ToListAsync();

        var uyusanSinavTurleri = sinavTurleri.Where(s => s.Testler.Count == okumaSonucu.DersSayisi).Select(s => s.Id).ToList();
        if (uyusanSinavTurleri.Count == 0)
        {
            uyarilar.Add($"PDF'te {okumaSonucu.DersSayisi} derslik bir sonuç listesi okundu ama buna uyan bir sınav türü bulunamadı, aşağıdan elle seçin.");
        }

        var satirlar = await PdfSatirlariniEslestirAsync(null, okumaSonucu.Satirlar);

        return new DenemePdfYeniDenemeOnizlemeDTO
        {
            SinavAdiOnerisi = okumaSonucu.SinavAdi,
            DersSayisi = okumaSonucu.DersSayisi,
            UyusanSinavTuruIdleri = uyusanSinavTurleri,
            Uyarilar = uyarilar,
            Satirlar = satirlar
        };
    }

    // hem var olan bir denemeye yükleme hem de pdf'ten yeni deneme oluşturma akışı aynı sınıf/öğrenci eşleştirme mantığını kullanıyor
    private async Task<List<DenemePdfSatiriDTO>> PdfSatirlariniEslestirAsync(int? denemeId, List<DenemePdfHamSatir> hamSatirlar)
    {
        var siniflar = await _unitOfWork.RepositoryGetir<Sinif>().ListeleAsync(s => s.AktifMi);
        var ogrenciDepo = _unitOfWork.RepositoryGetir<Ogrenci>();

        // isim karşılaştırmasını veritabanı yerine burada bellekte yapıyoruz çünkü sqlite'ın upper fonksiyonu ı, ö, ç, ş, ğ, ü gibi türkçe harfleri büyütmüyor, aksi halde aynı öğrenci farklı rapor formatlarından yüklenince eşleşmeyip mükerrer kayıt açılıyordu
        var aktifOgrenciler = await ogrenciDepo.ListeleAsync(o => o.AktifMi);

        var mevcutSonuclar = denemeId.HasValue
            ? await _unitOfWork.RepositoryGetir<DenemeSonuc>().Sorgu.Where(s => s.DenemeId == denemeId.Value).ToListAsync()
            : [];

        var satirlar = new List<DenemePdfSatiriDTO>();
        foreach (var ham in hamSatirlar)
        {
            var eslesenSinif = siniflar.FirstOrDefault(s => SinifAdiNormallestir(s.Ad) == SinifAdiNormallestir(ham.SinifMetni));
            var (ad, soyad) = AdSoyadAyir(ham.AdSoyadHam);

            Ogrenci? eslesenOgrenci = null;
            if (!string.IsNullOrWhiteSpace(ham.OgrenciNo))
            {
                eslesenOgrenci = await ogrenciDepo.BirIleGetirAsync(o => o.OgrenciNo == ham.OgrenciNo);
            }

            eslesenOgrenci ??= OgrenciyiAdSoyadlaBul(aktifOgrenciler, ham.AdSoyadHam, ad, soyad, eslesenSinif);

            // hangi testle eşleştiği henüz belli değil, sadece pdf'teki sütun sırası taşınıyor, eşleştirme kaydederken yapılıyor
            var detaylar = ham.DersSonuclari
                .Select((d, index) => new DenemePdfDersDetayiDTO { PdfSutunIndex = index, Dogru = d.Dogru, Yanlis = d.Yanlis })
                .ToList();

            satirlar.Add(new DenemePdfSatiriDTO
            {
                OgrenciNo = ham.OgrenciNo,
                Ad = ad,
                Soyad = soyad,
                OkunanSinifMetni = ham.SinifMetni,
                EslesenSinifId = eslesenSinif?.Id,
                EslesenOgrenciId = eslesenOgrenci?.Id,
                YeniOgrenciMi = eslesenOgrenci is null,
                SonucId = eslesenOgrenci is null ? 0 : mevcutSonuclar.FirstOrDefault(s => s.OgrenciId == eslesenOgrenci.Id)?.Id ?? 0,
                Detaylar = detaylar,
                Puan = ham.Puan,
                GenelSira = ham.GenelSira,
                IlSira = ham.IlSira,
                IlceSira = ham.IlceSira,
                KurumSira = ham.KurumSira
            });
        }

        return satirlar;
    }

    public async Task<IslemSonucu> PdfSatirlariniKaydetAsync(int denemeId, List<DenemePdfSatiriDTO> satirlar)
    {
        var denemeDepo = _unitOfWork.RepositoryGetir<Deneme>();
        var deneme = await denemeDepo.Sorgu
            .Include(d => d.SinavTuru).ThenInclude(s => s.Testler)
            .FirstOrDefaultAsync(d => d.Id == denemeId);

        if (deneme is null)
        {
            return IslemSonucu.Basarisiz("Deneme bulunamadı.");
        }

        var testler = deneme.SinavTuru.Testler.OrderBy(t => t.Sira).ToList();
        var hatalar = new List<string>();

        foreach (var satir in satirlar.Where(s => !s.AtlaMi))
        {
            var adSoyad = $"{satir.Ad} {satir.Soyad}".Trim();

            // sınıf bulunamadıysa öğrenci sınıfsız olarak oluşturulur, öğretmen sonradan öğrenci kartından atayabilir, sonuç yine de kaydedilsin diye kaydı burada engellemiyoruz
            var ogrenciId = satir.EslesenOgrenciId;
            if (!ogrenciId.HasValue)
            {
                Sinif? sinif = null;
                if (satir.EslesenSinifId.HasValue)
                {
                    var sinifDepo = _unitOfWork.RepositoryGetir<Sinif>();
                    sinif = await sinifDepo.TekGetirAsync(satir.EslesenSinifId.Value);
                }

                var yeniOgrenci = new OgrenciKaydetDTO
                {
                    Ad = satir.Ad,
                    Soyad = satir.Soyad,
                    OgrenciNo = satir.OgrenciNo,
                    SinifId = satir.EslesenSinifId,
                    // pdf raporunda cinsiyet bilgisi gelmiyor, öğretmen sonradan öğrenci kartından düzeltebilir
                    Cinsiyet = Cinsiyet.Erkek,
                    Alan = sinif?.Alan ?? Alan.Sayisal,
                    KayitTarihi = DateTime.Today,
                    AktifMi = true
                };

                var ogrenciSonucu = await _ogrenciServisi.EkleAsync(yeniOgrenci);
                if (!ogrenciSonucu.Basarili)
                {
                    hatalar.Add($"{adSoyad}: {string.Join(" ", ogrenciSonucu.HataMesajlari)}");
                    continue;
                }

                ogrenciId = ogrenciSonucu.Veri!.Id;
            }

            // pdf sütun sırasını, seçili sınav türünün testlerini sıralarına göre eşleştiriyoruz, sütun sayısı test sayısından fazlaysa fazlası atlanıyor
            var detaylar = new List<DenemeSonucDetayKaydetDTO>();
            foreach (var dersDetay in satir.Detaylar)
            {
                if (dersDetay.PdfSutunIndex >= testler.Count)
                {
                    continue;
                }

                var test = testler[dersDetay.PdfSutunIndex];
                var bos = Math.Max(0, test.SoruSayisi - dersDetay.Dogru - dersDetay.Yanlis);
                detaylar.Add(new DenemeSonucDetayKaydetDTO { SinavTuruTestId = test.Id, Dogru = dersDetay.Dogru, Yanlis = dersDetay.Yanlis, Bos = bos });
            }

            var sonucDto = new DenemeSonucKaydetDTO
            {
                Id = satir.SonucId,
                DenemeId = denemeId,
                OgrenciId = ogrenciId.Value,
                Puan = satir.Puan,
                GenelSira = satir.GenelSira,
                IlSira = satir.IlSira,
                IlceSira = satir.IlceSira,
                KurumSira = satir.KurumSira,
                Detaylar = detaylar
            };

            var kayitSonucu = await SonucKaydetAsync(sonucDto);
            if (!kayitSonucu.Basarili)
            {
                hatalar.Add($"{adSoyad}: {string.Join(" ", kayitSonucu.HataMesajlari)}");
            }
        }

        return hatalar.Count > 0 ? IslemSonucu.Basarisiz(hatalar) : IslemSonucu.Basar();
    }

    // pdf'teki isimler tamamen büyük harfle geliyor, soyadın son kelime olduğunu varsayıyoruz, öğretmen önizlemede düzeltebiliyor
    private static (string Ad, string Soyad) AdSoyadAyir(string adSoyadHam)
    {
        var parcalar = adSoyadHam.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parcalar.Length <= 1)
        {
            return (BuyukHarfdenCevir(adSoyadHam), string.Empty);
        }

        var soyad = parcalar[^1];
        var ad = string.Join(' ', parcalar[..^1]);
        return (BuyukHarfdenCevir(ad), BuyukHarfdenCevir(soyad));
    }

    // bazı kurumlar (ör. fenomen) listede soyadı başa yazıyor, bu durumda ilk kelime soyad oluyor, geri kalanı ad
    private static (string Ad, string Soyad) AdSoyadAyirTersSiraya(string adSoyadHam)
    {
        var parcalar = adSoyadHam.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parcalar.Length <= 1)
        {
            return (BuyukHarfdenCevir(adSoyadHam), string.Empty);
        }

        var soyad = parcalar[0];
        var ad = string.Join(' ', parcalar[1..]);
        return (BuyukHarfdenCevir(ad), BuyukHarfdenCevir(soyad));
    }

    // önce pdf'in kendi sırasıyla dener, bulamazsa soyadı başa yazan kurumlara karşı ters sırayı da dener, isim karşılaştırmasını kültüre duyarlı yapıyor ki sqlite'ın upper fonksiyonunun türkçe harfleri atlaması mükerrer öğrenci açmasın
    private static Ogrenci? OgrenciyiAdSoyadlaBul(List<Ogrenci> ogrenciler, string adSoyadHam, string ad, string soyad, Sinif? eslesenSinif)
    {
        var adaylar = eslesenSinif is null ? ogrenciler : ogrenciler.Where(o => o.SinifId == eslesenSinif.Id).ToList();

        var eslesen = adaylar.FirstOrDefault(o => AdSoyadEslesiyorMu(o, ad, soyad));
        if (eslesen is not null)
        {
            return eslesen;
        }

        var (tersAd, tersSoyad) = AdSoyadAyirTersSiraya(adSoyadHam);
        return adaylar.FirstOrDefault(o => AdSoyadEslesiyorMu(o, tersAd, tersSoyad));
    }

    private static bool AdSoyadEslesiyorMu(Ogrenci ogrenci, string ad, string soyad)
    {
        var kultur = CultureInfo.GetCultureInfo("tr-TR");
        return ogrenci.Ad.ToUpper(kultur) == ad.ToUpper(kultur) && ogrenci.Soyad.ToUpper(kultur) == soyad.ToUpper(kultur);
    }

    // türkçe harfler için ToTitleCase yanlış sonuç verdiğinden tr-TR kültürüyle elle çeviriyoruz
    private static string BuyukHarfdenCevir(string metin)
    {
        var kultur = CultureInfo.GetCultureInfo("tr-TR");
        var kelimeler = metin.ToLower(kultur).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', kelimeler.Select(k => char.ToUpper(k[0], kultur) + k[1..]));
    }

    // "8 / A" ile sistemdeki "8/A", "8-A" gibi farklı yazımları eşleştirebilmek için sadece harf ve rakamları karşılaştırıyoruz
    private static string SinifAdiNormallestir(string sinifAdi) =>
        new string(sinifAdi.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    // formdan gelen test detaylarını mevcut kayıtlarla karşılaştırıp ekleme, güncelleme ve silme uyguluyor
    private void DetaylariEslestir(List<DenemeSonucDetayKaydetDTO> gelenDetaylar, DenemeSonuc mevcutSonuc)
    {
        var detayDepo = _unitOfWork.RepositoryGetir<DenemeSonucDetay>();

        var gelenIdler = gelenDetaylar.Where(d => d.Id != 0).Select(d => d.Id).ToHashSet();
        foreach (var kaldirilanDetay in mevcutSonuc.Detaylar.Where(d => !gelenIdler.Contains(d.Id)).ToList())
        {
            detayDepo.SilmeyeIsaretle(kaldirilanDetay);
        }

        foreach (var detayDto in gelenDetaylar)
        {
            if (detayDto.Id == 0)
            {
                mevcutSonuc.Detaylar.Add(detayDto.Entity());
                continue;
            }

            var mevcutDetay = mevcutSonuc.Detaylar.FirstOrDefault(d => d.Id == detayDto.Id);
            if (mevcutDetay is not null)
            {
                detayDto.Uygula(mevcutDetay);
            }
        }
    }
}
