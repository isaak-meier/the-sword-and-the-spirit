// Unreal side of the test: reads the controls, runs the rules, draws what they say.
// Press Play in any level. Everything is built from code, so there is no level to set up.
#pragma once

#include "CoreMinimal.h"
#include "GameFramework/GameModeBase.h"
#include "GameFramework/HUD.h"
#include "GameFramework/Pawn.h"
#include "SwordCore.h"
#include "Duel.generated.h"

class APlayerController;
class UAudioComponent;
class UCameraComponent;
class UMaterialInstanceDynamic;
class UMaterialInterface;
class USoundWaveProcedural;
class UStaticMesh;
class UStaticMeshComponent;

UCLASS()
class ADuelGameMode : public AGameModeBase
{
	GENERATED_BODY()

public:
	ADuelGameMode();
};

UCLASS()
class ADuelPawn : public APawn
{
	GENERATED_BODY()

public:
	ADuelPawn();
	virtual void BeginPlay() override;
	virtual void Tick(float DeltaSeconds) override;

	SwordFeel::Sim Sim;
	FString FeelNote;
	float SmoothDt = 0.016f;

private:
	SwordFeel::Controls ReadControls(const APlayerController& PC, float Dt);
	UStaticMeshComponent* MakePiece();
	void Place(UStaticMeshComponent* Piece, const SwordFeel::Bone& B);
	void BuildSounds();
	void LoadSwing();
	void PlaySounds(int32 Events);
	void PlayOne(int32 Kind);
	void LoadFeel();

	UPROPERTY() TObjectPtr<UCameraComponent> Eye;
	UPROPERTY() TArray<TObjectPtr<UStaticMesh>> Shapes;
	UPROPERTY() TObjectPtr<UMaterialInterface> Plain;
	UPROPERTY() TArray<TObjectPtr<UMaterialInstanceDynamic>> Paint;
	UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> Pieces;
	UPROPERTY() TArray<TObjectPtr<USoundWaveProcedural>> Waves;
	UPROPERTY() TArray<TObjectPtr<UAudioComponent>> Voices;

	TArray<TArray<int16>> Samples; // kind * 3 + variation
	bool bSwingLoaded = false;
	FString FeelPath;
	FDateTime FeelTime;
	float UntilFeelCheck = 0.0f;
};

UCLASS()
class ADuelHUD : public AHUD
{
	GENERATED_BODY()

public:
	virtual void DrawHUD() override;

private:
	void Line(float X, float Y, const FString& Words);
};
