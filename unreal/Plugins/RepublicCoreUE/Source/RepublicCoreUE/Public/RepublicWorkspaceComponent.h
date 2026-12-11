#pragma once

#include "CoreMinimal.h"
#include "Components/ActorComponent.h"
#include "RepublicWorkspaceComponent.generated.h"

UENUM(BlueprintType)
enum class ERepublicWorkspaceTool : uint8
{
    ExecutiveDesk        UMETA(DisplayName = "Executive Desk"),
    RedTelephone         UMETA(DisplayName = "Red Hot-line Telephone"),
    TerminalScreen       UMETA(DisplayName = "Intelligence Terminal"),
    CalendarBoard        UMETA(DisplayName = "Calendar Display"),
    VisitorChair         UMETA(DisplayName = "Visitor Chair")
};

/**
 * Actor Component attachable to 3D Actors in Unreal level representing Presidential Workspace tools.
 */
UCLASS(ClassGroup=(Republic), meta=(BlueprintSpawnableComponent))
class REPUBLICCOREUE_API URepublicWorkspaceComponent : public UActorComponent
{
    GENERATED_BODY()

public:
    URepublicWorkspaceComponent();

    /** Triggers interactive use of workspace tool. */
    UFUNCTION(BlueprintCallable, Category = "Republic|Workspace")
    void InteractWithTool();

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Workspace")
    ERepublicWorkspaceTool ToolType;

    UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Republic|Workspace")
    FString ToolLabelName;
};
