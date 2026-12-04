namespace HaliSaha.Business.Interfaces;

public interface IGeminiAiService
{
    Task<string> AnalizUretAsync(string sistemBaglami, string kullaniciIcerigi);
    bool YapilandirilmisMi { get; }
}
