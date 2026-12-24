namespace Republic.Core.Networking;

using Republic.Core.World.Models;

public sealed partial class RepublicHost
{
    private const double LoanSize = 5000000;

    private IEnumerable<OfficeAction> LendingActions(Country c)
    {
        foreach (var peer in World.Countries.Where(n => n.Id != c.Id && _countryOwners.ContainsKey(n.Id)))
        {
            var own = c.Accounts.Economy.CreditOffice;
            var other = peer.Accounts.Economy.CreditOffice;
            var open = !Embargoed(c.Id, peer.Id) && !peer.History.Career.Opposition;
            OfficeAction Action(string verb, string text, SovereignCredit loan) =>
                Offer(c, "Debt", "loan-" + verb, text, peer.Id, loan.Revision.ToString());

            if (own.Partner == null && open && own.Eligible(c, LoanSize))
                yield return Action("request", $"Ask {peer.Name} for R5m / Repay R5,050,000 after 24 active hours", own);
            if (own.Partner == peer.Id)
            {
                if (own.Proposal != null)
                    yield return Action("cancel", $"Cancel loan talks with {peer.Name}", own);
                if (own.Proposal == "Counter" && open && own.Eligible(c, LoanSize) && peer.Treasury.Balance >= LoanSize)
                    yield return Action("accept", $"Accept {peer.Name}'s R5m / Repay R5,100,000 after 24 active hours", own);
                if (own.Due > 0 && c.Treasury.Balance >= own.Due)
                    yield return Action("repay", $"Pay {peer.Name} R{own.Due:N2} in full now", own);
            }
            if (other.Partner != c.Id) continue;
            var description = $"{peer.Name} / Rating {other.Rating(peer)}";
            if (other.Proposal != null)
                yield return Action("decline", $"End loan talks with {description}", other);
            if (other.Proposal == "Request" && open && other.Eligible(peer, LoanSize) && c.Treasury.Balance >= LoanSize)
            {
                yield return Action("fund", $"Lend R5m to {description} / R5,050,000 due after 24 borrower hours", other);
                yield return Action("counter", $"Counteroffer R5m to {description} / R5,100,000 due after 24 borrower hours", other);
            }
            if (other.Escrow > 0)
                yield return Action("collect", $"Collect R{other.Escrow:N2} from {peer.Name}'s repayment account", other);
        }
    }

    private static string LendingDecision(Country c, Country peer, OfficeAction action)
    {
        var borrower = action.Verb is "loan-request" or "loan-cancel" or "loan-accept" or "loan-repay" ? c : peer;
        var lender = borrower == c ? peer : c;
        var loan = borrower.Accounts.Economy.CreditOffice;
        var previous = peer.Treasury.Balance;
        loan.Revision++;
        switch (action.Verb)
        {
            case "loan-request":
                loan.Partner = lender.Id;
                loan.Proposal = "Request";
                break;
            case "loan-counter":
                loan.Proposal = "Counter";
                break;
            case "loan-cancel": case "loan-decline":
                loan.Partner = loan.Proposal = null;
                break;
            case "loan-fund": case "loan-accept":
                lender.Treasury.Withdraw(LoanSize);
                borrower.Treasury.Deposit(LoanSize);
                borrower.Debt.BilateralPrincipal = LoanSize;
                loan.Due = loan.Proposal == "Counter" ? 5100000 : 5050000;
                loan.Maturity = SovereignCredit.Hour(borrower) + 24;
                loan.NextIssue = SovereignCredit.Hour(borrower) + 6;
                loan.Proposal = null;
                break;
            case "loan-repay":
                borrower.Treasury.Withdraw(loan.Due);
                lender.Treasury.Deposit(loan.Due);
                borrower.Debt.BilateralPrincipal = loan.Due = 0;
                loan.Partner = null;
                break;
            case "loan-collect":
                lender.Treasury.Deposit(loan.Escrow);
                loan.Escrow = 0;
                loan.Partner = null;
                break;
        }
        if (peer.Treasury.Balance != previous)
            peer.Accounts.Book(peer, $"Bilateral loan with {c.Name}", peer.Treasury.Balance - previous, 0);
        return action.Text;
    }
}
