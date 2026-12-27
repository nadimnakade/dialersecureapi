namespace DialerApi.Api.Legacy;

public sealed class SpinWheelConfig
{
    public int id { get; set; }
    public double amount { get; set; }
    public double chance { get; set; }
    public string? fillStyle { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedOn { get; set; }
    public DateTime UpdatedOn { get; set; }
    public string? description { get; set; }
    public string? IconName { get; set; }
    public string? textFontSize { get; set; }
    public string? textColor { get; set; }
    public string? textFontWeight { get; set; }
}

public static class LoanEligibility
{
    public sealed class Header
    {
        public string? EH_NAME { get; set; }
        public decimal EH_NET_SALARY { get; set; }
        public decimal EH_OBLIGATION { get; set; }
        public decimal EH_NET_GROSS { get; set; }
        public int EH_COMPANY_NAME_KEY { get; set; }
        public decimal EH_ROI { get; set; }
        public int EH_TENURE { get; set; }
        public string? EH_CATEGORY { get; set; }
        public Detail? lstDtl { get; set; }
    }

    public sealed class Detail
    {
        public int ED_EG_KEY { get; set; }
        public decimal ED_AMT { get; set; }
        public int ED_LOAN_TYPE { get; set; }
    }
}

public sealed class Eligibility
{
    public string? Bank { get; set; }
    public string? Category { get; set; }
    public string? Amt { get; set; }
    public string? Slab { get; set; }
}
