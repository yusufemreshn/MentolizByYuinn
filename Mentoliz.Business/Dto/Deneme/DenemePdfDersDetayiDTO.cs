namespace Mentoliz.Business.Dto.Deneme;

// pdf'teki bir ders sütununun okunan doğru yanlış sayısı, hangi testle eşleştiği henüz belli değil, sütun sırasıyla taşınıyor
public class DenemePdfDersDetayiDTO
{
    public int PdfSutunIndex { get; set; }

    public int Dogru { get; set; }

    public int Yanlis { get; set; }
}
