namespace Mentoliz.Business.Dto.Deneme;

public class DenemePdfOnizlemeDTO
{
    // pdf okunurken ya da eşleştirilirken ortaya çıkan genel uyarılar, satıra özel olmayanlar
    public List<string> Uyarilar { get; set; } = [];

    public List<DenemePdfSatiriDTO> Satirlar { get; set; } = [];
}
