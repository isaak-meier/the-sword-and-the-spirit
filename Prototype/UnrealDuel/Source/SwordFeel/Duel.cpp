#include "Duel.h"

#include "Camera/CameraComponent.h"
#include "Components/AudioComponent.h"
#include "Components/DirectionalLightComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/Canvas.h"
#include "Engine/DirectionalLight.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "GameFramework/PlayerController.h"
#include "HAL/FileManager.h"
#include "InputCoreTypes.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Materials/MaterialInterface.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"
#include "Sound/SoundWaveProcedural.h"
#include "UObject/ConstructorHelpers.h"

using namespace SwordFeel;

namespace
{
	constexpr int32 SoundRate = 44100;
	constexpr int32 SoundKinds = 9;

	// The rules use x right, y up, z forward in metres. Unreal uses X forward, Y right, Z up in centimetres.
	FVector ToUnreal(float X, float Y, float Z) { return FVector(Z, X, Y) * 100.0; }
	FVector Direction(const V& D) { return FVector(D.z, D.x, D.y); }

	// Reads a 16-bit WAV as mono at our sample rate. Empty if it cannot.
	TArray<float> ReadWav(const TArray<uint8>& B)
	{
		TArray<float> Result;
		auto U16 = [&B](int32 At) { return static_cast<int32>(B[At]) | (static_cast<int32>(B[At + 1]) << 8); };
		auto I32 = [&U16](int32 At) { return static_cast<int32>(static_cast<uint32>(U16(At)) | (static_cast<uint32>(U16(At + 2)) << 16)); };
		int32 Channels = 0, Rate = 0, Bits = 0, Format = 0;
		for (int32 At = 12; At + 8 <= B.Num();)
		{
			const int32 Size = I32(At + 4), Body = At + 8;
			if (Size < 0) { break; }
			if (B[At] == 'f' && B[At + 1] == 'm' && B[At + 2] == 't' && Body + 16 <= B.Num())
			{
				Format = U16(Body); Channels = U16(Body + 2); Rate = I32(Body + 4); Bits = U16(Body + 14);
			}
			if (B[At] == 'd' && B[At + 1] == 'a' && B[At + 2] == 't' && B[At + 3] == 'a')
			{
				if ((Format != 1 && Format != 65534) || Bits != 16 || Channels < 1 || Rate < 1) { break; }
				const int32 Frames = FMath::Min(Size, B.Num() - Body) / (2 * Channels);
				if (Frames < 2) { break; }
				const int32 Count = static_cast<int32>(static_cast<int64>(Frames) * SoundRate / Rate);
				for (int32 I = 0; I < Count; I++)
				{
					const int32 Frame = static_cast<int32>(static_cast<int64>(I) * Rate / SoundRate); float Sum = 0.0f;
					for (int32 C = 0; C < Channels; C++) { Sum += static_cast<float>(static_cast<int16>(U16(Body + (Frame * Channels + C) * 2))) / 32768.0f; }
					Result.Add(Sum / static_cast<float>(Channels));
				}
				break;
			}
			At = Body + Size + (Size & 1);
		}
		return Result;
	}

	FVector2D StickDeadZone(FVector2D Stick)
	{
		const double Size = Stick.Size();
		return Size < 0.15 ? FVector2D::ZeroVector : Stick / Size * FMath::Clamp((Size - 0.15) / 0.8, 0.0, 1.0);
	}
}

ADuelGameMode::ADuelGameMode()
{
	DefaultPawnClass = ADuelPawn::StaticClass();
	HUDClass = ADuelHUD::StaticClass();
}

ADuelPawn::ADuelPawn()
{
	PrimaryActorTick.bCanEverTick = true;
	Eye = CreateDefaultSubobject<UCameraComponent>(TEXT("Eye"));
	SetRootComponent(Eye);

	static ConstructorHelpers::FObjectFinder<UStaticMesh> Cube(TEXT("/Engine/BasicShapes/Cube.Cube"));
	static ConstructorHelpers::FObjectFinder<UStaticMesh> Cylinder(TEXT("/Engine/BasicShapes/Cylinder.Cylinder"));
	static ConstructorHelpers::FObjectFinder<UStaticMesh> Ball(TEXT("/Engine/BasicShapes/Sphere.Sphere"));
	static ConstructorHelpers::FObjectFinder<UMaterialInterface> Base(TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial"));
	Shapes.Add(Cube.Object);
	Shapes.Add(Cylinder.Object);
	Shapes.Add(Ball.Object);
	Plain = Base.Object;
}

void ADuelPawn::BeginPlay()
{
	Super::BeginPlay();

	FeelPath = FPaths::ConvertRelativePathToFull(FPaths::ProjectDir() / TEXT("../feel.txt"));
	LoadFeel();
	Sim.Start();

	for (int32 I = 0; I < Sim::COLOURS; I++)
	{
		UMaterialInstanceDynamic* Colour = UMaterialInstanceDynamic::Create(Plain, this);
		// The rules store screen colours; Unreal materials want linear ones.
		const FLinearColor Shade(FMath::Pow(Sim::Colour(I, 0), 2.2f), FMath::Pow(Sim::Colour(I, 1), 2.2f), FMath::Pow(Sim::Colour(I, 2), 2.2f));
		Colour->SetVectorParameterValue(TEXT("Color"), Shade);
		Paint.Add(Colour);
	}
	for (int32 I = 0; I < Sim.arenaCount; I++) { Place(MakePiece(), Sim.arena[I]); }
	for (int32 I = 0; I < Sim::MAX_BONES; I++) { Pieces.Add(MakePiece()); }

	// A sun with shadows, and a soft second light so the shaded side is not black
	const FVector SunWay = Direction(Sim::Vec(0.4f, -0.8f, 0.45f)), FillWay = Direction(Sim::Vec(-0.5f, -0.4f, -0.6f));
	if (ADirectionalLight* Sun = GetWorld()->SpawnActor<ADirectionalLight>(FVector::ZeroVector, SunWay.Rotation()))
	{
		Sun->SetMobility(EComponentMobility::Movable);
		Sun->GetLightComponent()->SetIntensity(3.6f);
		Sun->GetLightComponent()->SetLightColor(FLinearColor(1.0f, 0.90f, 0.78f));
	}
	if (ADirectionalLight* Fill = GetWorld()->SpawnActor<ADirectionalLight>(FVector::ZeroVector, FillWay.Rotation()))
	{
		Fill->SetMobility(EComponentMobility::Movable);
		Fill->GetLightComponent()->SetIntensity(1.4f);
		Fill->GetLightComponent()->SetCastShadows(false);
	}
	BuildSounds();

}

void ADuelPawn::Tick(float DeltaSeconds)
{
	Super::Tick(DeltaSeconds);

	UntilFeelCheck -= DeltaSeconds;
	if (UntilFeelCheck <= 0.0f) { UntilFeelCheck = 0.25f; LoadFeel(); }
	SmoothDt = FMath::Lerp(SmoothDt, DeltaSeconds, 0.05f);

	Controls C;
	if (const APlayerController* PC = Cast<APlayerController>(GetController())) { C = ReadControls(*PC, DeltaSeconds); }
	Sim.Frame(C, DeltaSeconds);
	PlaySounds(Sim.TakeEvents());

	for (int32 I = 0; I < Pieces.Num(); I++)
	{
		const bool bOn = I < Sim.boneCount;
		Pieces[I]->SetVisibility(bOn);
		if (bOn) { Place(Pieces[I], Sim.bones[I]); }
	}
	Eye->SetWorldLocationAndRotation(ToUnreal(Sim.eyeX, Sim.eyeY, Sim.eyeZ), FRotator(-Sim.camPitch, Sim.camYaw, -Sim.eyeRoll));
	// The rules give a vertical angle, as Unity uses. Unreal wants the horizontal one.
	int32 Wide = 16, High = 9;
	if (const APlayerController* PC = Cast<APlayerController>(GetController())) { PC->GetViewportSize(Wide, High); }
	const float Shape = High > 0 ? static_cast<float>(Wide) / static_cast<float>(High) : 16.0f / 9.0f;
	Eye->SetFieldOfView(FMath::RadiansToDegrees(2.0f * FMath::Atan(FMath::Tan(FMath::DegreesToRadians(Sim.fov * 0.5f)) * Shape)));
}

// ---- Controls ----
Controls ADuelPawn::ReadControls(const APlayerController& PC, float Dt)
{
	Controls C;
	auto Down = [&PC](const FKey& Key) { return PC.IsInputKeyDown(Key); };
	auto Pressed = [&PC](const FKey& Key) { return PC.WasInputKeyJustPressed(Key); };

	C.moveX = (Down(EKeys::D) ? 1.0f : 0.0f) - (Down(EKeys::A) ? 1.0f : 0.0f);
	C.moveY = (Down(EKeys::W) ? 1.0f : 0.0f) - (Down(EKeys::S) ? 1.0f : 0.0f);
	C.light = Pressed(EKeys::LeftMouseButton) || Pressed(EKeys::Gamepad_FaceButton_Left);
	C.lightHeld = Down(EKeys::LeftMouseButton) || Down(EKeys::Gamepad_FaceButton_Left);
	C.heavy = Pressed(EKeys::E) || Pressed(EKeys::Gamepad_FaceButton_Top);
	C.thrust = Pressed(EKeys::Q) || Pressed(EKeys::Gamepad_RightShoulder);
	C.dash = Pressed(EKeys::LeftShift) || Pressed(EKeys::Gamepad_FaceButton_Right);
	C.jump = Pressed(EKeys::SpaceBar) || Pressed(EKeys::Gamepad_FaceButton_Bottom);
	C.jumpHeld = Down(EKeys::SpaceBar) || Down(EKeys::Gamepad_FaceButton_Bottom);
	C.block = Down(EKeys::RightMouseButton) || Down(EKeys::Gamepad_LeftShoulder);
	if (Pressed(EKeys::T) || Pressed(EKeys::Gamepad_DPad_Up)) { Sim.bagFights = !Sim.bagFights; }

	// Config/DefaultInput.ini turns mouse smoothing off and sets 0.07 degrees per mouse count, same as the Unity copy.
	float MouseX = 0.0f, MouseY = 0.0f;
	PC.GetInputMouseDelta(MouseX, MouseY);
	C.lookX = MouseX * Sim.mouse_sens; C.lookY = MouseY * Sim.mouse_sens; C.mouseLook = true;

	const FVector2D Move = StickDeadZone(FVector2D(PC.GetInputAnalogKeyState(EKeys::Gamepad_LeftX), PC.GetInputAnalogKeyState(EKeys::Gamepad_LeftY)));
	const FVector2D Look = StickDeadZone(FVector2D(PC.GetInputAnalogKeyState(EKeys::Gamepad_RightX), PC.GetInputAnalogKeyState(EKeys::Gamepad_RightY)));
	if (!Move.IsZero()) { C.moveX = static_cast<float>(Move.X); C.moveY = static_cast<float>(Move.Y); }
	if (!Look.IsZero())
	{
		const float Push = static_cast<float>(Look.Size()) * Sim.stick_sens * Dt;
		C.lookX += static_cast<float>(Look.X) * Push; C.lookY += static_cast<float>(Look.Y) * Push * 0.6f; C.mouseLook = false;
	}
	return C;
}

// ---- Drawing ----
UStaticMeshComponent* ADuelPawn::MakePiece()
{
	UStaticMeshComponent* Piece = NewObject<UStaticMeshComponent>(this);
	Piece->SetMobility(EComponentMobility::Movable);
	Piece->SetCollisionEnabled(ECollisionEnabled::NoCollision);
	Piece->SetStaticMesh(Shapes[0]);
	Piece->RegisterComponent();
	return Piece;
}

void ADuelPawn::Place(UStaticMeshComponent* Piece, const Bone& B)
{
	const FVector From = ToUnreal(B.a.x, B.a.y, B.a.z), To = ToUnreal(B.b.x, B.b.y, B.b.z), Up = Direction(B.up);
	const FVector Along = To - From;
	const double Length = Along.Size();
	const FVector Way = Length > 0.01 ? Along / Length : FVector::UpVector;
	FRotator Turn; FVector Size;
	if (B.shape == 1) { Turn = FRotationMatrix::MakeFromZX(Way, Up).Rotator(); Size = FVector(B.h, B.w, Length / 100.0); }
	else { Turn = FRotationMatrix::MakeFromXZ(Way, Up).Rotator(); Size = FVector(Length / 100.0, B.w, B.h); }

	if (Piece->GetStaticMesh() != Shapes[B.shape].Get()) { Piece->SetStaticMesh(Shapes[B.shape].Get()); }
	if (Piece->GetMaterial(0) != Paint[B.colour].Get())
	{
		Piece->SetMaterial(0, Paint[B.colour].Get());
		Piece->SetCastShadow(B.colour != Sim::C_TRAIL);
	}
	Piece->SetWorldTransform(FTransform(Turn, (From + To) * 0.5, Size));
}

// ---- Sound ----
void ADuelPawn::BuildSounds()
{
	for (int32 Kind = 0; Kind < SoundKinds; Kind++)
	{
		for (int32 Variation = 0; Variation < 3; Variation++)
		{
			const int32 Count = static_cast<int32>(Sim::SoundLength(Kind) * SoundRate);
			TArray<int16> Data; Data.SetNumUninitialized(Count);
			float Low = 0.0f; uint32 Seed = static_cast<uint32>(Kind * 31 + Variation * 977 + 1);
			for (int32 I = 0; I < Count; I++)
			{
				Seed = Seed * 1103515245u + 12345u;
				const float Noise = static_cast<float>((Seed >> 16) & 0x7fff) / 16383.5f - 1.0f;
				Low += (Noise - Low) * 0.12f;
				const float Value = Sim::SoundSample(Kind, static_cast<float>(I) / SoundRate, Noise, Low);
				Data[I] = static_cast<int16>(FMath::Clamp(Value, -1.0f, 1.0f) * 0.8f * 32767.0f);
			}
			Samples.Add(MoveTemp(Data));
		}
		// One always-running voice per sound: feeding it samples is quicker than starting a new one.
		USoundWaveProcedural* Wave = NewObject<USoundWaveProcedural>(this);
		Wave->SetSampleRate(SoundRate);
		Wave->NumChannels = 1;
		Wave->Duration = 10000.0f;
		Wave->bLooping = false;
		Waves.Add(Wave);
		UAudioComponent* Voice = NewObject<UAudioComponent>(this);
		Voice->bAutoDestroy = false;
		Voice->bAllowSpatialization = false;
		Voice->SetSound(Wave);
		Voice->RegisterComponent();
		Voice->Play();
		Voices.Add(Voice);
	}
	LoadSwing();
}

// sounds/swing.wav replaces the generated swing. Tiny pitch changes stop repeats sounding robotic; the overhead is deeper.
void ADuelPawn::LoadSwing()
{
	TArray<uint8> Bytes;
	const FString Path = FPaths::ConvertRelativePathToFull(FPaths::ProjectDir() / TEXT("../sounds/swing.wav"));
	if (!FFileHelper::LoadFileToArray(Bytes, *Path)) { return; }
	const TArray<float> Wave = ReadWav(Bytes);
	if (Wave.Num() < 2) { return; }
	const float Pitches[3] = { 0.97f, 1.0f, 1.03f };
	for (int32 Kind = 0; Kind < 2; Kind++)
	{
		for (int32 Variation = 0; Variation < 3; Variation++)
		{
			const float Pitch = Pitches[Variation] * (Kind == 1 ? 0.83f : 1.0f);
			const int32 Count = static_cast<int32>(static_cast<float>(Wave.Num() - 1) / Pitch);
			TArray<int16> Data; Data.SetNumUninitialized(Count);
			for (int32 I = 0; I < Count; I++)
			{
				const float At = static_cast<float>(I) * Pitch; const int32 K = static_cast<int32>(At);
				const float Value = FMath::Lerp(Wave[K], Wave[FMath::Min(K + 1, Wave.Num() - 1)], At - static_cast<float>(K));
				Data[I] = static_cast<int16>(FMath::Clamp(Value, -1.0f, 1.0f) * 32767.0f);
			}
			Samples[Kind * 3 + Variation] = MoveTemp(Data);
		}
	}
	bSwingLoaded = true;
}

void ADuelPawn::PlaySounds(int32 Events)
{
	if (Events & Sim::EV_SWING) { PlayOne(0); }
	if (Events & Sim::EV_HEAVY) { PlayOne(1); }
	if (Events & Sim::EV_HIT) { PlayOne(2); }
	if (Events & Sim::EV_BIGHIT) { PlayOne(3); }
	if (Events & Sim::EV_PARRY) { PlayOne(4); }
	if (Events & Sim::EV_BLOCK) { PlayOne(5); }
	if (Events & Sim::EV_DASH) { PlayOne(6); }
	if (Events & (Sim::EV_JUMP | Sim::EV_LAND)) { PlayOne(7); }
	if (Events & (Sim::EV_HURT | Sim::EV_BREAK)) { PlayOne(8); }
}

void ADuelPawn::PlayOne(int32 Kind)
{
	const TArray<int16>& Data = Samples[Kind * 3 + FMath::RandRange(0, 2)];
	// Generated sounds already have their 0.8 volume baked in.
	if (Kind < 2) { Voices[Kind]->SetVolumeMultiplier(FMath::Max(0.0f, bSwingLoaded ? Sim.swing_volume : Sim.swing_volume / 0.8f)); }
	Waves[Kind]->ResetAudio();
	Waves[Kind]->QueueAudio(reinterpret_cast<const uint8*>(Data.GetData()), Data.Num() * static_cast<int32>(sizeof(int16)));
	if (!Voices[Kind]->IsPlaying()) { Voices[Kind]->Play(); }
}

// ---- Live tuning ----
void ADuelPawn::LoadFeel()
{
	const FDateTime Saved = IFileManager::Get().GetTimeStamp(*FeelPath);
	if (Saved == FDateTime::MinValue()) { FeelNote = TEXT("feel.txt not found, using built-in values"); return; }
	if (Saved == FeelTime) { return; }
	FString Words;
	if (!FFileHelper::LoadFileToString(Words, *FeelPath)) { return; } // still being saved; try again in a moment
	const std::string Bad = FeelFile::Apply(Sim, std::string(TCHAR_TO_UTF8(*Words)));
	FeelTime = Saved;
	FeelNote = Bad.empty() ? FString(TEXT("feel.txt loaded")) : FString(TEXT("feel.txt: could not read ")) + UTF8_TO_TCHAR(Bad.c_str());
}

// ---- On-screen text ----
void ADuelHUD::DrawHUD()
{
	Super::DrawHUD();
	const ADuelPawn* Duelist = Cast<ADuelPawn>(GetOwningPawn());
	if (!Duelist || !Canvas) { return; }
	const Sim& S = Duelist->Sim;
	const float W = Canvas->ClipX, H = Canvas->ClipY;

	// The dot every cut aims at. Gold means a side cut would reach the bag from here.
	if (S.dotLive)
	{
		const float Size = FMath::Max(3.5f, H * 0.00475f), Edge = FMath::Max(1.5f, H * 0.002f);
		const FLinearColor Gold(1.0f, 0.62f, 0.05f);
		// Screen spots run from the middle; 1 = half the screen height.
		auto Spot = [this, W, H](float X, float Y, float Radius, float Rim, const FLinearColor& Colour)
		{
			const FVector2D At(W * 0.5f + X * H * 0.5f, H * 0.5f - Y * H * 0.5f);
			Canvas->K2_DrawPolygon(nullptr, At, FVector2D(Radius + Rim, Radius + Rim), 16, FLinearColor(0.0f, 0.0f, 0.0f, 0.6f * Colour.A));
			Canvas->K2_DrawPolygon(nullptr, At, FVector2D(Radius, Radius), 16, Colour);
		};
		auto Dots = [&Spot](float X0, float Y0, float X1, float Y1, float Radius, const FLinearColor& Colour)
		{
			const int32 N = FMath::Min(48, static_cast<int32>(FMath::Sqrt((X1 - X0) * (X1 - X0) + (Y1 - Y0) * (Y1 - Y0)) / 0.04f));
			for (int32 I = 0; I <= N; I++)
			{
				const float K = N == 0 ? 0.0f : static_cast<float>(I) / static_cast<float>(N);
				Spot(X0 + (X1 - X0) * K, Y0 + (Y1 - Y0) * K, Radius, Radius * 0.5f, Colour);
			}
		};
		// Cuts waiting their turn, faintest last
		for (int32 I = S.queued - 1; I >= 0; I--)
		{
			FLinearColor Colour = S.qBag[I] ? Gold : FLinearColor::White; Colour.A = I == 0 ? 0.7f : 0.4f;
			Dots(S.qX0[I], S.qY0[I], S.qX1[I], S.qY1[I], Size * 0.55f, Colour);
		}
		if (S.drawing)
		{
			const FLinearColor Colour = S.lineOnBag ? Gold : FLinearColor::White;
			Dots(S.drawX, S.drawY, S.dotX, S.dotY, Size * 0.6f, Colour);
			Spot(S.drawX, S.drawY, Size * 0.9f, Edge, Colour);
		}
		const bool bHot = S.drawing ? S.lineOnBag : S.aimInReach;
		Spot(S.dotX, S.dotY, Size * (S.freeze > 0.0f ? 1.8f : 1.0f), Edge, bHot ? Gold : FLinearColor::White);
	}

	Line(16.0f, 12.0f, FString::Printf(TEXT("UNREAL   %d fps%s"), FMath::RoundToInt32(1.0f / FMath::Max(0.001f, Duelist->SmoothDt)), S.dotLive ? (S.cut_angle > 1.5f ? TEXT("   GUARD: hold left click to draw a cut, let go to throw it") : TEXT("   GUARD: aim with the dot, swipe to cut at any angle")) : TEXT("")));
	Line(16.0f, 34.0f, Duelist->FeelNote);
	if (S.combo > 1) { Line(W - 150.0f, 12.0f, FString::Printf(TEXT("%d hits"), S.combo)); }
	DrawRect(FLinearColor(0.0f, 0.0f, 0.0f, 0.5f), W * 0.5f - 152.0f, H - 82.0f, 304.0f, 14.0f);
	const FLinearColor Bar = S.blocking ? FLinearColor::White : FLinearColor(0.03f, 0.7f, 0.72f);
	DrawRect(Bar, W * 0.5f - 150.0f, H - 80.0f, 300.0f * FMath::Clamp(S.guard / S.guard_max, 0.0f, 1.0f), 10.0f);
	Line(16.0f, H - 58.0f, FString(TEXT("WASD move   Space jump   Shift dash   Left click side cut (")) + (S.dotLive ? (S.cut_angle > 1.5f ? TEXT("draw it") : TEXT("cuts the way your mouse moves")) : TEXT("flick or A/D picks the side")) + TEXT(")   E overhead   Q thrust   Hold right click guard"));
	Line(16.0f, H - 34.0f, FString(TEXT("Pad: X side   Y overhead   RB thrust   LB block   B dash   A jump      T or D-pad up: sandbag swings back ")) + (S.bagFights ? TEXT("ON") : TEXT("OFF")));
}

void ADuelHUD::Line(float X, float Y, const FString& Words)
{
	DrawText(Words, FLinearColor(0.0f, 0.0f, 0.0f, 0.7f), X + 1.0f, Y + 1.0f);
	DrawText(Words, FLinearColor::White, X, Y);
}
