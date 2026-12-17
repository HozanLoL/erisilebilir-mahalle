using System;
using Newtonsoft.Json;

[JsonObject(MemberSerialization.OptIn)]
public sealed class MunicipalFinance
{
    [JsonProperty("tax_seconds")] public float TaxSeconds { get; internal set; } = Procurement.TaxInterval;
    [JsonProperty("tax_collected")] public int TaxCollected { get; internal set; }
    [JsonProperty("debt")] public int Debt { get; internal set; }
    [JsonProperty("installment")] public int Installment { get; internal set; }
    [JsonProperty("payment_seconds")] public float PaymentSeconds { get; internal set; }
    [JsonProperty("overdue")] public bool Overdue { get; internal set; }
    [JsonProperty("failed")] public bool Failed { get; internal set; }
}

[Flags]
public enum FinanceEvent
{
    None = 0, Tax = 1, Payment = 2, Overdue = 4, PaidOff = 8, Failed = 16
}

public sealed partial class Procurement
{
    public const int TaxRevenue = 9;
    public const float TaxInterval = 45f;
    public const float PaymentInterval = 45f;
    public const float GracePeriod = 20f;
    internal const int MaximumBudget = 1_000_000;

    public readonly struct LoanOffer
    {
        public readonly int Principal;
        public readonly int Installment;
        public readonly int InstallmentCount;
        public int Total => Installment * InstallmentCount;

        internal LoanOffer(int principal, int installment, int count)
        {
            Principal = principal;
            Installment = installment;
            InstallmentCount = count;
        }
    }

    public static readonly LoanOffer SmallLoan = new(45, 17, 3);
    public static readonly LoanOffer LargeLoan = new(90, 26, 4);

    public bool TakeLoan(bool larger)
    {
        var finance = State.Finance;
        var offer = larger ? LargeLoan : SmallLoan;
        if (finance.Failed || finance.Debt != 0 || State.Budget > MaximumBudget - offer.Principal)
            return false;
        State.Budget += offer.Principal;
        finance.Debt = offer.Total;
        finance.Installment = offer.Installment;
        finance.PaymentSeconds = PaymentInterval;
        return true;
    }

    public bool RepayLoan(bool full)
    {
        var finance = State.Finance;
        if (finance.Failed || finance.Debt <= 0)
            return false;
        int amount = full ? finance.Debt : Math.Min(finance.Debt, finance.Installment);
        if (State.Budget < amount)
            return false;
        State.Budget -= amount;
        finance.Debt -= amount;
        finance.Overdue = false;
        finance.PaymentSeconds = finance.Debt == 0 ? 0f : PaymentInterval;
        if (finance.Debt == 0)
            finance.Installment = 0;
        return true;
    }

    public FinanceEvent AdvanceFinances(float seconds)
    {
        var finance = State.Finance;
        if (seconds <= 0f || !float.IsFinite(seconds) || finance.Failed)
            return FinanceEvent.None;

        FinanceEvent result = FinanceEvent.None;
        bool collectsTax = HasDeliveredService;
        while (seconds > 0f)
        {
            bool hasDebt = finance.Debt > 0;
            if (!collectsTax && !hasDebt)
                break;
            float taxTime = collectsTax ? finance.TaxSeconds : float.PositiveInfinity;
            float eventTime = hasDebt ? Math.Min(taxTime, finance.PaymentSeconds) : taxTime;
            float elapsed = Math.Min(seconds, eventTime);
            if (collectsTax)
                finance.TaxSeconds -= elapsed;
            if (hasDebt)
                finance.PaymentSeconds -= elapsed;
            seconds -= elapsed;

            if (collectsTax && finance.TaxSeconds <= 0f)
            {
                finance.TaxSeconds = TaxInterval;
                int tax = Math.Min(TaxRevenue, MaximumBudget - State.Budget);
                State.Budget += tax;
                finance.TaxCollected = Math.Min(MaximumBudget, finance.TaxCollected + tax);
                result |= FinanceEvent.Tax;
            }

            if (!hasDebt || (finance.PaymentSeconds > 0f && (!finance.Overdue || elapsed < eventTime)))
                continue;
            if (RepayLoan(full: false))
                result |= finance.Debt == 0 ? FinanceEvent.PaidOff : FinanceEvent.Payment;
            else if (finance.PaymentSeconds <= 0f)
            {
                if (finance.Overdue)
                {
                    finance.Failed = true;
                    return result | FinanceEvent.Failed;
                }
                finance.Overdue = true;
                finance.PaymentSeconds = GracePeriod;
                result |= FinanceEvent.Overdue;
            }
        }
        return result;
    }
}
