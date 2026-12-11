#include "RepublicWorldSubsystem.h"
#include "RepublicGameInstanceSubsystem.h"
#include "Engine/GameInstance.h"

URepublicWorldSubsystem::URepublicWorldSubsystem()
    : TickCount(1)
{
}

void URepublicWorldSubsystem::OnWorldBeginPlay(UWorld& InWorld)
{
    Super::OnWorldBeginPlay(InWorld);
    UE_LOG(LogTemp, Log, TEXT("[RepublicCoreUE] WorldSubsystem BeginPlay initialized in world %s"), *InWorld.GetName());
}

void URepublicWorldSubsystem::AdvanceTurnTick()
{
    TickCount++;
    UE_LOG(LogTemp, Log, TEXT("[RepublicCoreUE] Advanced to Turn Tick %d"), TickCount);

    if (UGameInstance* GI = GetWorld()->GetGameInstance())
    {
        if (URepublicGameInstanceSubsystem* Subsystem = GI->GetSubsystem<URepublicGameInstanceSubsystem>())
        {
            FRepublicCalendarDate Date = Subsystem->GetCurrentCalendarDate();
            Date.TurnTick = TickCount;
            Subsystem->OnTurnAdvanced.Broadcast(Date);
        }
    }
}

bool URepublicWorldSubsystem::PassLegislativeBill(FString BillName, float BudgetCost, float PublicApprovalDelta)
{
    UE_LOG(LogTemp, Log, TEXT("[RepublicCoreUE] Passing Legislative Bill: %s (Cost: $%.2f, Approval Delta: %.1f%%)"),
        *BillName, BudgetCost, PublicApprovalDelta);

    if (UGameInstance* GI = GetWorld()->GetGameInstance())
    {
        if (URepublicGameInstanceSubsystem* Subsystem = GI->GetSubsystem<URepublicGameInstanceSubsystem>())
        {
            FRepublicMacroEconomyState State = Subsystem->GetMacroEconomyState();
            State.TreasuryBalance -= BudgetCost;
            State.PublicTrustScore = FMath::Clamp(State.PublicTrustScore + PublicApprovalDelta, 0.0f, 100.0f);
            Subsystem->OnEconomyStateChanged.Broadcast(State);
            return true;
        }
    }
    return false;
}

void URepublicWorldSubsystem::TriggerCrisis(FString CrisisTitle, FString CrisisDescription)
{
    UE_LOG(LogTemp, Warning, TEXT("[RepublicCoreUE] CRISIS TRIGGERED: %s - %s"), *CrisisTitle, *CrisisDescription);

    if (UGameInstance* GI = GetWorld()->GetGameInstance())
    {
        if (URepublicGameInstanceSubsystem* Subsystem = GI->GetSubsystem<URepublicGameInstanceSubsystem>())
        {
            Subsystem->OnCrisisTriggered.Broadcast(CrisisTitle, CrisisDescription);
        }
    }
}
