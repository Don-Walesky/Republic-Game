#pragma once

#include "CoreMinimal.h"
#include "Subsystems/GameInstanceSubsystem.h"
#include "RepublicTypes.h"
#include "RepublicGameInstanceSubsystem.generated.h"

// Dynamic multicast delegates for Blueprint event binding
DECLARE_DYNAMIC_MULTICAST_DELEGATE_OneParam(FOnEconomyStateChanged, const FRepublicMacroEconomyState&, NewEconomyState);
DECLARE_DYNAMIC_MULTICAST_DELEGATE_TwoParams(FOnCrisisTriggered, const FString&, CrisisTitle, const FString&, CrisisDescription);
DECLARE_DYNAMIC_MULTICAST_DELEGATE_OneParam(FOnTurnAdvanced, const FRepublicCalendarDate&, NewDate);

/**
 * GameInstance Subsystem managing persistent simulation lifecycle, save games, and global economic state across Unreal Engine map transitions.
 */
UCLASS()
class REPUBLICCOREUE_API URepublicGameInstanceSubsystem : public UGameInstanceSubsystem
{
    GENERATED_BODY()

public:
    URepublicGameInstanceSubsystem();

    virtual void Initialize(FSubsystemCollectionBase& Collection) override;
    virtual void Deinitialize() override;

    /** Initializes a new Republic Game simulation instance with chosen scenario preset. */
    UFUNCTION(BlueprintCallable, Category = "Republic|Simulation")
    void InitializeRepublicGame(ERepublicScenarioPreset Preset = ERepublicScenarioPreset::FledglingDemocracy);

    /** Returns current Macroeconomic state struct. */
    UFUNCTION(BlueprintPure, Category = "Republic|Economy")
    FRepublicMacroEconomyState GetMacroEconomyState() const { return CurrentEconomyState; }

    /** Returns current simulation Calendar Date. */
    UFUNCTION(BlueprintPure, Category = "Republic|Time")
    FRepublicCalendarDate GetCurrentCalendarDate() const { return CurrentCalendarDate; }

    /** Returns all active political faction data. */
    UFUNCTION(BlueprintPure, Category = "Republic|Factions")
    TArray<FRepublicFactionData> GetActiveFactionData() const { return Factions; }

    /** Saves full simulation state to slot. */
    UFUNCTION(BlueprintCallable, Category = "Republic|Persistence")
    bool SaveGameState(FString SaveSlotName = TEXT("Republic_Save_01"));

    /** Loads simulation state from slot. */
    UFUNCTION(BlueprintCallable, Category = "Republic|Persistence")
    bool LoadGameState(FString SaveSlotName = TEXT("Republic_Save_01"));

public:
    /** Event fired whenever GDP, Inflation, or Treasury changes. */
    UPROPERTY(BlueprintAssignable, Category = "Republic|Events")
    FOnEconomyStateChanged OnEconomyStateChanged;

    /** Event fired when an emergency crisis is triggered. */
    UPROPERTY(BlueprintAssignable, Category = "Republic|Events")
    FOnCrisisTriggered OnCrisisTriggered;

    /** Event fired when simulation advances a turn tick. */
    UPROPERTY(BlueprintAssignable, Category = "Republic|Events")
    FOnTurnAdvanced OnTurnAdvanced;

private:
    UPROPERTY()
    FRepublicMacroEconomyState CurrentEconomyState;

    UPROPERTY()
    FRepublicCalendarDate CurrentCalendarDate;

    UPROPERTY()
    TArray<FRepublicFactionData> Factions;

    UPROPERTY()
    ERepublicScenarioPreset ActiveScenarioPreset;
};
