namespace Republic.Core.Networking;

using Republic.Core.Intelligence.Models;
using Republic.Core.World.Models;

public sealed partial class RepublicHost
{
    private static bool Facing(Country a, Country b) =>
        a.Frontier.Contest is { } contest && (contest.Defender == b.Id || contest.Challenger == b.Id);

    private IEnumerable<string> FrontierReport(Country c)
    {
        var f = c.Frontier;
        var tick = _currentClock.Tick;
        if (f.Contest is { } conflict)
        {
            var rival = World.Countries.FirstOrDefault(n => n != c && Facing(c, n));
            var remaining = conflict.Deadline > tick ? (conflict.Deadline - tick + 59) / 60 : 0;
            yield return $"Border alert with {rival?.Name}   /   Battle in {remaining} min. " +
                (conflict.Mediation ? "Mediation requested. " : "") +
                (conflict.Reinforced ? "Defenses reinforced." : "Trade suspended.");
        }
        if (tick < f.TruceUntil) yield return $"Ceasefire for {(f.TruceUntil - tick + 59) / 60} min.";
        if (f.LastOutcome.Length > 0) yield return f.LastOutcome;
        if (c.History.Career.Opposition) yield break;
        if (tick < f.ScreenUntil) yield return $"Counterintelligence active for {(f.ScreenUntil - tick + 59) / 60} min.";
        if (tick < f.ReconUntil && f.ReconTarget != null &&
            c.AcquiredIntelligence.LastOrDefault(d => d.Id == "frontier-" + f.ReconTarget) is { } report)
            yield return $"{report.ReportSummary}   /   Valid for {(f.ReconUntil - tick + 59) / 60} min.";
    }

    private IEnumerable<OfficeAction> FrontierActions(Country c, bool challenged)
    {
        var tick = _currentClock.Tick;
        var f = c.Frontier;
        if (f.ScreenUntil <= tick)
            yield return Offer(c, "Intelligence", "screen", "Counterintelligence sweep   /   R1m   /   block new reconnaissance for 30 min");
        foreach (var peer in World.Countries.Where(n => n != c && _countryOwners.ContainsKey(n.Id)))
        {
            if (f.ReconUntil <= tick && !AreAllied(c.Id, peer.Id))
                yield return Offer(c, "Intelligence", "recon", $"Survey {peer.Name}   /   R2m   /   30 min force estimate. A screen exposes the mission.", peer.Id);
            if (f.Contest is { } battle && Facing(c, peer))
            {
                if (battle.Challenger == c.Id)
                    yield return Offer(c, "Frontier", "stand-down", battle.Mediation ?
                        "Accept mediation and restore one approval point" : "Withdraw before battle", peer.Id, battle.Id);
                else
                {
                    if (!battle.Reinforced) yield return Offer(c, "Frontier", "fortify", "Reinforce the border   /   R2m   /   +20% defense", peer.Id, battle.Id);
                    if (!battle.Mediation) yield return Offer(c, "Frontier", "mediate", "Request a negotiated ceasefire", peer.Id, battle.Id);
                }
            }
            else if (!challenged && f.Contest == null && peer.Frontier.Contest == null &&
                f.TruceUntil <= tick && peer.Frontier.TruceUntil <= tick && !peer.History.Career.Opposition &&
                Relation(c.Id, peer.Id) == "Sanctioned" && c.ArmedForces.CompositeReadiness >= 60)
                yield return Offer(c, "Frontier", "challenge",
                    $"Challenge {peer.Name}   /   R6m, -2 approval. Battle in 10 min unless withdrawn. One challenge per term.",
                    peer.Id, peer.History.Career.Elections.ToString());
        }
    }

    private string? FrontierDecision(Country c, Country peer, string verb)
    {
        var now = _currentClock.Tick;
        if (verb == "recon")
        {
            if (!c.Treasury.TryWithdraw(2_000_000)) return null;
            c.Frontier.ReconUntil = now + 1800;
            c.Frontier.ReconTarget = null;
            if (peer.Frontier.ScreenUntil > now)
            {
                NotifyPartner(peer, $"Counterintelligence detected a survey by {c.Name}", 0);
                c.ApprovalRating = Math.Max(0, c.ApprovalRating - 1);
                return $"Mission detected by {peer.Name}. No report recovered.";
            }
            c.Frontier.ReconTarget = peer.Id;
            var estimate = Math.Round(peer.ArmedForces.TotalCombatStrength / 1000) * 1000;
            var report = $"{peer.Name} estimated strength {estimate:N0}. +10% combat effectiveness against this country.";
            c.StoreAcquiredIntelligence(new IntelligenceDossierReport
            {
                Id = "frontier-" + peer.Id, TargetCountryId = peer.Id, TargetCountryName = peer.Name,
                InitiatorCountryId = c.Id, OperationType = IntelligenceOperationType.MilitaryReconnaissance,
                Title = "Frontier survey", AcquiredDay = (_currentClock.SimulationTime ?? c.FoundingTime).DayNumber,
                ReportSummary = report
            });
            return report;
        }
        var battle = c.Frontier.Contest;
        string message;
        if (verb == "challenge")
        {
            if (!c.Treasury.TryWithdraw(6_000_000)) return null;
            c.ApprovalRating = Math.Max(0, c.ApprovalRating - 2);
            battle = new(Guid.NewGuid().ToString("N"), c.Id, peer.Id, now + 600);
            message = $"{c.Name} opened a border dispute with {peer.Name}. Ten minutes to respond.";
        }
        else if (battle == null || battle.Id != peer.Frontier.Contest?.Id) return null;
        else if (verb == "stand-down")
        {
            if (battle.Mediation) c.ApprovalRating = Math.Min(100, c.ApprovalRating + 1);
            message = $"{c.Name} and {peer.Name} reached a ceasefire without combat.";
            EndContest(c, peer, message);
            NotifyPartner(peer, message, 0);
            return message;
        }
        else if (verb == "fortify")
        {
            if (!c.Treasury.TryWithdraw(2_000_000)) return null;
            battle = battle with { Reinforced = true };
            message = $"{c.Name} reinforced the border.";
        }
        else
        {
            battle = battle with { Mediation = true };
            message = $"{c.Name} requested mediation.";
        }
        c.Frontier.Contest = peer.Frontier.Contest = battle;
        NotifyPartner(peer, message, 0);
        return message;
    }

    private void EndContest(Country a, Country b, string text)
    {
        foreach (var c in new[] { a, b })
        {
            c.Frontier.Contest = null;
            c.Frontier.LastOutcome = text;
            c.Frontier.TruceUntil = _currentClock.Tick + 3600;
        }
    }

    private bool ResolveContests(ulong tick)
    {
        foreach (var challenger in World.Countries.Where(c => c.Frontier.Contest is { } b &&
            b.Challenger == c.Id && b.Deadline <= tick).ToArray())
        {
            var battle = challenger.Frontier.Contest!;
            var defender = World.Countries.Single(n => n.Id == battle.Defender);
            if (!CommitOffice(challenger, defender, (a, other) =>
            {
                var b = other!;
                double Power(Country side, Country rival) => side.ArmedForces.TotalCombatStrength *
                    (side.Frontier.ReconTarget == rival.Id && side.Frontier.ReconUntil > battle.Deadline ? 1.1 : 1);
                var won = Power(a,b) > Power(b,a) * (battle.Reinforced ? 1.2 : 1.05);
                var winner = won ? a : b;
                var loser = won ? b : a;
                var text = $"{winner.Name} prevailed against {loser.Name} at the border. Readiness fell 6 points for the winner and 12 for the loser.";
                foreach (var side in new[] { winner, loser })
                {
                    var before = side.ApprovalRating;
                    side.ApprovalRating = Math.Clamp(before + (side == winner ? 2 : -4), 0, 100);
                    foreach (var branch in side.ArmedForces.Branches)
                        branch.ReadinessScore = Math.Max(0, branch.ReadinessScore - (side == winner ? 6 : 12));
                    NotifyPartner(side, text, 0, side.ApprovalRating - before);
                }
                EndContest(a,b,text);
                return true;
            })) return false;
        }
        return true;
    }
}
