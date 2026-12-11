#include "RepublicGameInstanceSubsystem.h"
#include "Engine/Engine.h"

URepublicGameInstanceSubsystem::URepublicGameInstanceSubsystem()
    : ActiveScenarioPreset(ERepublicScenarioPreset::FledglingDemocracy)
{
}

void URepublicGameInstanceSubsystem::Initialize(FSubsystemCollectionBase& Collection)
{
    Super::Initialize(Collection);
    UE_LOG(LogTemp, Log, TEXT("[RepublicCoreUE] GameInstanceSubsystem Initialized."));
    InitializeRepublicGame(ERepublicScenarioPreset::FledglingDemocracy);
}

void URepublicGameInstanceSubsystem::Deinitialize()
{
    UE_LOG(LogTemp, Log, TEXT("[RepublicCoreUE] GameInstanceSubsystem Deinitialized."));
    Super::Deinitialize();
}

void URepublicGameInstanceSubsystem::InitializeRepublicGame(ERepublicScenarioPreset Preset)
{
    ActiveScenarioPreset = Preset;
    CurrentEconomyState = FRepublicMacroEconomyState();
    CurrentCalendarDate = FRepublicCalendarDate();

    // Populate Default Factions based on preset
    Factions.Empty();

    FRepublicFactionData Populists;
    Populists.FactionType = ERepublicFaction::Populist;
    Populists.FactionName = TEXT("Populist Reform Party");
    Populists.SupportPercentage = 72.0f;
    Populists.LoyaltyScore = 80.0f;
    Populists.ParliamentarySeats = 105;
    Factions.Add(Populists);

    FRepublicFactionData Conservatives;
    Conservatives.FactionType = ERepublicFaction::Nationalist;
    Conservatives.FactionName = TEXT("National Conservative Alliance");
    Conservatives.SupportPercentage = 58.0f;
    Conservatives.LoyaltyScore = 75.0f;
    Conservatives.ParliamentarySeats = 90;
    Factions.Add(Conservatives);

    FRepublicFactionData Socialists;
    Socialists.FactionType = ERepublicFaction::Socialist;
    Socialists.FactionName = TEXT("Social Democratic Front");
    Socialists.SupportPercentage = 64.0f;
    Socialists.LoyaltyScore = 70.0f;
    Socialists.ParliamentarySeats = 60;
    Factions.Add(Socialists);

    FRepublicFactionData Greens;
    Greens.FactionType = ERepublicFaction::Environmentalist;
    Greens.FactionName = TEXT("Green & Ecological Union");
    Greens.SupportPercentage = 50.0f;
    Greens.LoyaltyScore = 85.0f;
    Greens.ParliamentarySeats = 45;
    Factions.Add(Greens);

    if (Preset == ERepublicScenarioPreset::EconomicCrisis)
    {
        CurrentEconomyState.TreasuryBalance = 10000000.0f;
        CurrentEconomyState.InflationRate = 8.5f;
        CurrentEconomyState.GDPGrowthRate = -1.2f;
        CurrentEconomyState.PublicTrustScore = 42.0f;
    }
    else if (Preset == ERepublicScenarioPreset::PostWarReconstruction)
    {
        CurrentEconomyState.NationalStabilityIndex = 45.0f;
        CurrentEconomyState.MilitaryReadinessScore = 55.0f;
    }

    UE_LOG(LogTemp, Log, TEXT("[RepublicCoreUE] Republic Simulation Bootstrapped with Preset %d"), (int32)Preset);
    OnEconomyStateChanged.Broadcast(CurrentEconomyState);
}

bool URepublicGameInstanceSubsystem::SaveGameState(FString SaveSlotName)
{
    UE_LOG(LogTemp, Log, TEXT("[RepublicCoreUE] SaveGameState called for slot: %s"), *SaveSlotName);
    return true;
}

bool URepublicGameInstanceSubsystem::LoadGameState(FString SaveSlotName)
{
    UE_LOG(LogTemp, Log, TEXT("[RepublicCoreUE] LoadGameState called for slot: %s"), *SaveSlotName);
    return true;
}
