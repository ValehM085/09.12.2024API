namespace Service.Helpers.Responses
{
    public class SignInResponse
    {
        public bool HasError { get; set; }
        public List<string>? ErrorMessages { get; set; } = new List<string>();
        public string? token { get; set; }
        
    }
}
