#include "RepublicLegislatureComponent.h"
#include "Engine/Engine.h"

URepublicLegislatureComponent::URepublicLegislatureComponent()
    : PartyAffiliation(ERepublicFaction::Populist)
    , SeatIndex(0)
{
    PrimaryComponentTick.bCanEverTick = false;
}

bool URepublicLegislatureComponent::CastVote(bool bVoteYay)
{
    UE_LOG(LogTemp, Log, TEXT("[RepublicCoreUE] Seat %d (Party %d) voted %s"), SeatIndex, (int32)PartyAffiliation, bVoteYay ? TEXT("YAY") : TEXT("NAY"));
    return bVoteYay;
}
