namespace Mnemo.Services.Options
{
    public class SignatureOptions
    {
        public string Key { get; set; }
        public int SignatureTtlMs { get; set; } = 300000;
    }
}
