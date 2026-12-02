namespace Mentoliz.Business.Helpers.PdfOkumaStratejileri;

// her kurum kendi formatında rapor veriyor, bu yüzden pdf okumayı tek bir regex'e bağlamak yerine her formatı kendi stratejisine ayırdık
public interface IPdfOkumaStratejisi
{
    // sayfalar sayfa sayfa geliyor çünkü karne gibi bazı formatlarda her sayfa bir öğrenciye denk geliyor, sayfa sınırını bilmeden o formatı okuyamayız
    // format bu stratejiye uymuyorsa Satirlar boş dönsün, okuyucu o zaman sıradaki stratejiyi dener
    DenemePdfOkumaSonucu Dene(List<List<string>> sayfalar);
}
