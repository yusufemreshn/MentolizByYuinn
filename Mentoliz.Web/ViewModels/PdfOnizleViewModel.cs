using Mentoliz.Business.Dto.Deneme;
using Mentoliz.Business.Dto.Sinif;

namespace Mentoliz.Web.ViewModels;

public class PdfOnizleViewModel
{
    public DenemeDTO Deneme { get; set; } = new();

    public SinavTuruDTO SinavTuru { get; set; } = new();

    public List<SinifDTO> SinifSecenekleri { get; set; } = [];

    public DenemePdfOnizlemeDTO Onizleme { get; set; } = new();
}
