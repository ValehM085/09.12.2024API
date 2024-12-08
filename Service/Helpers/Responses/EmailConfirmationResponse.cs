namespace Service.Helpers.Responses
{
    public class EmailConfirmationResponse
    {
        public bool HasError { get; set; }
        public List<string> ErrorMessages { get; set; }
    }
}
