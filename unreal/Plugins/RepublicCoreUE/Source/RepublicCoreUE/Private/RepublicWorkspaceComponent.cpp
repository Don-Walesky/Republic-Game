#include "RepublicWorkspaceComponent.h"
#include "Engine/Engine.h"

URepublicWorkspaceComponent::URepublicWorkspaceComponent()
    : ToolType(ERepublicWorkspaceTool::ExecutiveDesk)
    , ToolLabelName(TEXT("Executive Workspace Tool"))
{
    PrimaryComponentTick.bCanEverTick = false;
}

void URepublicWorkspaceComponent::InteractWithTool()
{
    UE_LOG(LogTemp, Log, TEXT("[RepublicCoreUE] Interacted with Workspace Tool: %s (Type: %d)"), *ToolLabelName, (int32)ToolType);
    if (GEngine)
    {
        GEngine->AddOnScreenDebugMessage(-1, 4.0f, FColor::Cyan,
            FString::Printf(TEXT("Interacted with %s"), *ToolLabelName));
    }
}
