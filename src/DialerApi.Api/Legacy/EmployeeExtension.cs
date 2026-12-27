#nullable disable
#pragma warning disable CA2200, CS0168, CS0219, CS0252, CS8981
namespace DialerApi.Api.Legacy
{
    public class EmployeeExtension
    {
        public int EmpCode { get; set; }
        public string DidNumber { get; set; }
        public string Extension { get; set; }
        public string Status { get; set; }
        public string BaseUrl { get; set; }
        public string Click2CallPath { get; set; }
        public string TokenId { get; set; }
        public string ExtensionPassword { get; set; }
        public string SipServer { get; set; }
        public int SipPort { get; set; }
        public string SipPassword { get; set; }
        public string SipRealm { get; set; }
    }
}


