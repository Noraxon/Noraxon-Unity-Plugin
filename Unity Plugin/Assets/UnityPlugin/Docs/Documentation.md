# Noraxon Unity Plugin — Developer Guide

## Overview

The Noraxon Unity Plugin enables real-time motion capture data streaming from Noraxon MR 4.1+ into Unity. It maps incoming IMU and EMG data to humanoid models using Unity's animation rigging system and supports both runtime visualization and testing with mock data.

## Requirements

| Component                | Version                  |
|-------------------------|--------------------------|
| Unity                   | 2022.3 or newer          |
| Noraxon MR              | 4.2+                     |
| Unity Live Capture      | 4.0.1 (via UPM)          |
| Platform                | Windows (Editor + Build) |

## Installation

1. Via Unity Package Manager (UPM):
   - Clone or download the repo.
   - Open your project and add the package via:
     ```
     Packages > Add package from disk...
     ```
     Select the package.json.

2. Samples (Optional):
   - Open Package Manager → Unity Plugin.
   - Click Import Samples → Live Streaming Demo.

## Usage

### 1. Setup Plugin in Your Scene

Add the prefab or manually set up these components:

- CompositionRoot.cs: Initializes the system and connects to UDP stream.
- MocapAnimator.cs: Applies bone rotations and root position to a humanoid rig.
- CameraFollow.cs: Smooth third-person orbit camera (optional for testing).

### 2. Configure Global Settings

Create a new GlobalConfig asset:

- Right-click in Project → Create > Noraxon > Config > NetworkConfig
- Assign UDP Port (default 4087)
- Enable mock client if Noraxon MR is unavailable.
- Assign this asset to the CompositionRoot in your scene.

### 3. Model Setup

- Use a Humanoid-rigged model.
- Attach a MocapAnimator component.
- Optionally configure:
  - Bone Offsets for fine-tuning.
  - Axis Swaps for coordinate alignment.
  - Root Position options for live position streaming.

## Live Streaming from Noraxon MR

1. Launch Noraxon MR 4.1+.
2. Navigate to:
   - Home → Database → Choose subject & recording.
   - Press the VIEW button.
   - Enable Motion Capture > Ergonomics Tools.
   - Activate UDP Streaming.
   - Enable all Segments (19) and Landmarks (120).
3. Press Start to begin UDP stream on port 4087.

In Unity:
- Enter Play Mode to begin receiving data in real time.

## Testing & Mock Client

Enable Enable Mock Client in GlobalConfig to simulate live data during development.

## Development Info

- Code Separation:
  - Runtime & Editor code are split via .asmdef files.

- Threading:
  - Uses background UDP listener thread + main-thread Unity update loop.

- Data Parser:
  - Parses byte stream into Quaternion[] and Vector3 root position.

- Custom Mapping:
  - BoneOffset lets you apply per-bone position/rotation adjustments.

- Editor Tools:
  - You can extend the EditorCompositionRoot.cs for GUI-based setup.

## Project Structure

```
UnityPlugin/
├── Core/
│   ├── Scripts/
│   │   ├── Animation/       # MocapAnimator
│   │   ├── Camera/          # CameraFollow
│   │   ├── Config/          # GlobalConfig
│   │   ├── Data/            # MocapDataProcessor
│   │   └── Networking/      # NetworkManager
├── Editor/                  # Editor scripts
├── Samples~/Live Streaming Demo/
├── package.json
```

## API Access

| Class             | Purpose                                      |
|------------------|----------------------------------------------|
| MocapAnimator     | Applies bone rotations to humanoid model     |
| NetworkManager    | Receives UDP data and dispatches parsed frames |
| MocapDataProcessor| Parses binary data to structured pose info   |
| GlobalConfig      | Holds runtime config (port, logging, mock)   |
| CameraFollow      | Optional orbit cam for runtime demo scenes   |

## Tips

- Use Unity's Profiler and Test Framework for performance and integration testing.
- If root motion behaves oddly, adjust Axis Swap and enable Y compensation.
- Call ResetCalibration() on MocapAnimator if character position is off-center.
