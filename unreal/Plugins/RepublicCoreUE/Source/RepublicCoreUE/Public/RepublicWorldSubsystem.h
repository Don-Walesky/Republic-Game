#pragma once

#include "CoreMinimal.h"
#include "Subsystems/WorldSubsystem.h"
#include "RepublicTypes.h"
#include "RepublicWorldSubsystem.generated.h"

/**
 * World Subsystem handling turn ticks, bill voting execution, and crisis simulation within the active Unreal Engine World.
 */
UCLASS()
class REPUBLICCOREUE_API URepublicWorldSubsystem : public UWorldSubsystem
{
    GENERATED_BODY()

public:
    URepublicWorldSubsystem();

    virtual void OnWorldBeginPlay(UWorld& InWorld) override;

    /** Advances simulation turn tick. */
    UFUNCTION(BlueprintCallable, Category = "Republic|WorldTick")
    void AdvanceTurnTick();

    /** Passes a legislative bill through parliament and updates economic state. */
    UFUNCTION(BlueprintCallable, Category = "Republic|Legislature")
    bool PassLegislativeBill(FString BillName, float BudgetCost, float PublicApprovalDelta);

    /** Triggers an emergency crisis in the active world. */
    UFUNCTION(BlueprintCallable, Category = "Republic|Crises")
    void TriggerCrisis(FString CrisisTitle, FString CrisisDescription);

    /** Gets simulation tick count. */
    UFUNCTION(BlueprintPure, Category = "Republic|WorldTick")
    int32 GetCurrentTickCount() const { return TickCount; }

private:
    int32 TickCount;
};
