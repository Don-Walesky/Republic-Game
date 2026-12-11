#pragma once

#include "CoreMinimal.h"
#include "RepublicTypes.generated.h"

/**
 * Scenario presets for Republic Game simulation.
 */
UENUM(BlueprintType)
enum class ERepublicScenarioPreset : uint8
{
    FledglingDemocracy   UMETA(DisplayName = "Fledgling Democracy"),
    EconomicCrisis       UMETA(DisplayName = "Economic Crisis"),
    PostWarReconstruction UMETA(DisplayName = "Post-War Reconstruction"),
    CustomScenario       UMETA(DisplayName = "Custom Scenario")
};

/**
 * Political Factions in the Republic.
 */
UENUM(BlueprintType)
enum class ERepublicFaction : uint8
{
    Populist             UMETA(DisplayName = "Populists"),
    Reformist            UMETA(DisplayName = "Reformists"),
    Nationalist          UMETA(DisplayName = "Nationalists"),
    Capitalist           UMETA(DisplayName = "Capitalists"),
    Socialist            UMETA(DisplayName = "Socialists"),
    Environmentalist     UMETA(DisplayName = "Environmentalists")
};

/**
 * Macroeconomic indicator state exposed to Unreal Engine UMG UI and 3D Actors.
 */
USTRUCT(BlueprintType)
struct FRepublicMacroEconomyState
{
    GENERATED_BODY()

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Economy")
    float GDPGrowthRate;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Economy")
    float InflationRate;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Economy")
    float TreasuryBalance;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Economy")
    float PublicTrustScore;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Economy")
    float NationalStabilityIndex;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Economy")
    float UnemploymentRate;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Economy")
    float MilitaryReadinessScore;

    FRepublicMacroEconomyState()
        : GDPGrowthRate(3.2f)
        , InflationRate(2.1f)
        , TreasuryBalance(50000000.0f)
        , PublicTrustScore(68.0f)
        , NationalStabilityIndex(85.0f)
        , UnemploymentRate(4.1f)
        , MilitaryReadinessScore(92.0f)
    {}
};

/**
 * Data structure for political faction state.
 */
USTRUCT(BlueprintType)
struct FRepublicFactionData
{
    GENERATED_BODY()

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Faction")
    ERepublicFaction FactionType;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Faction")
    FString FactionName;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Faction")
    float SupportPercentage;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Faction")
    float LoyaltyScore;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Faction")
    int32 ParliamentarySeats;

    FRepublicFactionData()
        : FactionType(ERepublicFaction::Populist)
        , FactionName(TEXT("Populist Reform Party"))
        , SupportPercentage(72.0f)
        , LoyaltyScore(80.0f)
        , ParliamentarySeats(105)
    {}
};

/**
 * Simulation calendar date struct.
 */
USTRUCT(BlueprintType)
struct FRepublicCalendarDate
{
    GENERATED_BODY()

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Time")
    int32 Year;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Time")
    int32 Month;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Time")
    int32 Day;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Time")
    int32 TurnTick;

    FRepublicCalendarDate()
        : Year(2026)
        , Month(1)
        , Day(1)
        , TurnTick(1)
    {}
};
