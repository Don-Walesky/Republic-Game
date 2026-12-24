namespace Republic.Core.World.Models;

public sealed partial class PublicSafety
{
    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var key = $"safety/{Revision}";
        NationalAccounts.ManagementOption Toggle(string id, string label, bool active, int cost) =>
            new($"{key}/{id}", $"{(active ? "Stop" : "Fund")} {label} / {(active ? "Save" : "Pay")} R{cost:N0} per active hour", 0);
        yield return Toggle("community", "community policing", CommunityPolicing, 18000);
        yield return Toggle("oversight", "independent judicial oversight", Oversight, 14000);
        yield return Toggle("rehab", "rehabilitation programmes", Rehabilitation, 10000);
        if (AcademyHours == 0 && c.Treasury.Balance >= 1000000)
            yield return new($"{key}/academy", "Recruit 500 officers / Pay R1m now / 24 funded hours of training / Add R1m quarterly funding at graduation", 1000000);
        if (InvestigationHours == 0 && c.InvestigativeBureau.IsCommissioned && c.Treasury.Balance >= 150000 && c.CorruptionIndex > 0)
            yield return new($"{key}/inquiry", "Commission a corruption inquiry / R150,000 now / Results in 24 funded hours", 150000);
        if (ComplaintDays >= 2 && !HearingHeld)
            yield return new($"{key}/hearing", "Hold a public safety hearing / Restore 2 community trust points / Service problems remain open", 0);
    }

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null || (option.Cost > 0 && !c.Treasury.TryWithdraw(option.Cost))) return null;
        switch (key.Split('/')[2])
        {
            case "community": CommunityPolicing = !CommunityPolicing; break;
            case "oversight": Oversight = !Oversight; break;
            case "rehab": Rehabilitation = !Rehabilitation; break;
            case "academy": AcademyHours = 24; break;
            case "inquiry": InvestigationHours = 24; break;
            case "hearing":
                HearingHeld = true;
                c.PoliceForce.CommunityTrustScore = Math.Min(100, c.PoliceForce.CommunityTrustScore + 2);
                Bulletin = "Residents and opposition members presented their concerns at a public hearing. The petition remains open.";
                c.History.Publish(c, c.FoundingTime.Add(TimeSpan.FromSeconds(c.History.Career.PlayedSeconds)),
                    "Public safety", "Public safety hearing held", Bulletin);
                break;
        }
        Revision++;
        return option.Text;
    }

    internal object Report(Country c)
    {
        var police = c.PoliceForce;
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Policing and public safety",
            $"Crime index {police.CrimeRateIndex:N1} of 100 / Organized crime {OrganizedCrime:N1} / Community trust {police.CommunityTrustScore:N1}%",
            $"Officers {police.OfficerCount:N0} / Local coverage {Coverage(c):P1} / Training remaining {AcademyHours} funded hours",
            $"Police and justice programmes R{HourlyCost(c):N2} per hour / Unpaid bills interrupt training and investigations",
            "Build stations, courthouses and correctional centres through Public works. Maintenance preserves capacity.");
        Group("Courts and corrections",
            $"Judicial independence {Independence:N2} of 10 / Daily court capacity {CourtCapacity(c):N0} / Pending cases {PendingCases:N0}",
            $"Last review / Reported incidents {Incidents:N0} / Referred {Referrals:N0} / Heard {Heard:N0}",
            $"Prison population {Prisoners:N0} of {Beds(c):N0} / Admissions {Admissions:N0} / Released {Released:N0} / Rehabilitated {Rehabilitated:N0}",
            c.InvestigativeBureau.IsCommissioned ? $"Bureau inquiry remaining {InvestigationHours} funded hours / {Finding}" :
                "Commission the investigative bureau to unlock corruption inquiries.");
        Group("Community impact",
            $"Estimated economic inequality {Inequality:N1} of 100 / Investment appeal {InvestmentEffect:+0.00;-0.00;0} points / Election impact {Vote:+0.00;-0.00;0} points",
            $"Tourism receipts R{Tourism(c):N2} per hour / Total R{TourismReceipts:N2}",
            $"Complaint days {ComplaintDays} / Ministerial outreach {OutreachHours} hours remaining",
            Bulletin);
        return new { groups, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
