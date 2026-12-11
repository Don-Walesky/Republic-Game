#pragma once

#include "CoreMinimal.h"
#include "Components/ActorComponent.h"
#include "RepublicTypes.h"
#include "RepublicLegislatureComponent.generated.h"

/**
 * Component managing 3D seat interactive behavior and parliamentary bill vote animations.
 */
UCLASS(ClassGroup=(Republic), meta=(BlueprintSpawnableComponent))
class REPUBLICCOREUE_API URepublicLegislatureComponent : public UActorComponent
{
    GENERATED_BODY()

public:
    URepublicLegislatureComponent();

    /** Simulates a vote cast by party member in this seat. */
    UFUNCTION(BlueprintCallable, Category = "Republic|Parliament")
    bool CastVote(bool bVoteYay);

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Parliament")
    ERepublicFaction PartyAffiliation;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Parliament")
    int32 SeatIndex;
};
