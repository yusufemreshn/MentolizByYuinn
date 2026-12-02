using Mentoliz.Business.Dto.Deneme;
using Mentoliz.Business.Dto.Sinif;

namespace Mentoliz.Web.ViewModels;

public class PdfYeniDenemeOnizleViewModel
{
    public DenemeKaydetDTO Deneme { get; set; } = new();

    public List<SinavTuruDTO> SinavTuruSecenekleri { get; set; } = [];

    public List<SinifDTO> SinifSecenekleri { get; set; } = [];

    public DenemePdfYeniDenemeOnizlemeDTO Onizleme { get; set; } = new();
}
