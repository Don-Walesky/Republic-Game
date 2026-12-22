# Stakeholder review for hosted offices

The server provisions a country in OfficeWorld and advances its clock in elapsed seconds. RepublicHost.AdvanceOffices observes political unrest. ReadOffice and SubmitStoryChoice both derive available decisions from PendingStories. OnlineOffice.gd displays these decisions. This allows initiatives to appear without another human joining and keeps validation on the host.

## Behaviour covered by ConstituencyAgenda

| Participant | Initiative and response |
| --- | --- |
| Residents and constituency representative | Petition for repairs one minute after founding. Approval below 35 changes the petition to a protest. Districts rotate through chamber members. |
| Works and Finance | Estimate the contract and flag funding shortfalls. An appointed infrastructure minister reduces the quote from R12m to R10m. Vacant posts use civil servants. |
| Press and budget committee | After 15 minutes without an answer, publish the petition and offer R3m temporary repairs. |
| Opposition and assembly | Five minutes after a decision, demand records or an explanation. A written response carries a larger political cost without a working majority. A committee handles scrutiny if there are no opposition seats. |
| Residents and local press | Five minutes after the hearing, report on the contract and disclosure choice. The next petition opens 24 hours after the report decision. |

Timing and effects are initial tuning choices. The host derives each stage from country receipts at read and submission time. No offline spending occurs. The three receipt sequence assumes permanent, ordered receipts. Preserve this history if introducing receipt pruning. Only cash and approval change. Construction progress and infrastructure scores are outside this sequence.

## Remaining gaps

- OfficeWorld does not appoint a cabinet at founding. ActiveOfficialsService advice and PresidentialDeskBridge appointment and courtship actions belong to a separate local path. Hosted players need an appointment flow to choose their own ministers.
- The hearing models majority pressure. It does not simulate individual votes, party discipline or bargaining. The representative and opposition spokesperson can be the same person.
- Residents act collectively. Demographic interests, independent newsroom priorities, and personal relationships across cases need separate modelling.
- The hearing and report wait for a presidential response. These cases do not simulate an independent legislative calendar. The security, judicial, electoral and diplomatic roles were not verified end to end.
- Player correspondence is outside this review.

HostStoryTests covers timing, ownership isolation, insufficient funds, a restart, contrasting hearing outcomes, escalation and recurrence. For a client playtest, leave one office idle for 16 minutes while funding another office's petition. Check the committee offer in the first office and contractor scrutiny in the second.
